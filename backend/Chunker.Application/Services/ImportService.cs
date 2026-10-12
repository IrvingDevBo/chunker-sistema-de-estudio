using Chunker.Application.DTOs.Import;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

public interface IImportService
{
    Task<ImportSummaryDto> ImportAsync(ImportRequestDto request, CancellationToken ct = default);
}

/// <summary>
/// RECONCILIACIÓN del round-trip (PRD §5.9): decide qué hacer con cada .md
/// que vuelve de Obsidian. Reglas:
///  - La nota se reconoce por el GUID del frontmatter; si el contenido
///    difiere del guardado (ContentHash), GANA EL .MD (política MVP del PRD,
///    con confirmación previa en la UI).
///  - Cada tarjeta se reconoce por su ^marker → se actualiza Q/A
///    CONSERVANDO la agenda de repaso (ese es el punto del round-trip).
///  - Tarjeta sin ^marker (o marker desconocido) → se CREA y entra a la
///    cola de hoy.
///  - .md sin id o con id inexistente → se reporta, no se toca nada.
/// Todo queda en ImportLog (bitácora auditable por archivo).
/// </summary>
public class ImportService : IImportService
{
    private readonly INoteRepository _notes;
    private readonly IRepository<Card> _cards;
    private readonly IRepository<ImportLog> _importLogs;
    private readonly INoteService _noteService;
    private readonly ICardService _cardService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<ImportRequestDto> _validator;

    public ImportService(
        INoteRepository notes,
        IRepository<Card> cards,
        IRepository<ImportLog> importLogs,
        INoteService noteService,
        ICardService cardService,
        IUnitOfWork unitOfWork,
        IValidator<ImportRequestDto> validator)
    {
        _notes = notes;
        _cards = cards;
        _importLogs = importLogs;
        _noteService = noteService;
        _cardService = cardService;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<ImportSummaryDto> ImportAsync(ImportRequestDto request, CancellationToken ct = default)
    {
        await _validator.ValidateAndThrowAsync(request, ct);

        var resultados = new List<ImportFileResultDto>();
        int notasActualizadas = 0, tarjetasAgregadas = 0, tarjetasActualizadas = 0;

        foreach (var archivo in request.Archivos)
        {
            var resultado = await ImportarArchivoAsync(archivo, ct);
            resultados.Add(resultado);

            if (resultado.Estado == "actualizada") notasActualizadas++;
            tarjetasAgregadas += resultado.TarjetasAgregadas;
            tarjetasActualizadas += resultado.TarjetasActualizadas;

            // Bitácora por archivo (PRD §7: ImportLog).
            await _importLogs.AddAsync(new ImportLog
            {
                Id = Guid.NewGuid(),
                ArchivoNombre = archivo.Nombre,
                Fecha = DateTime.UtcNow,
                NotasActualizadas = resultado.Estado == "actualizada" ? 1 : 0,
                TarjetasAgregadas = resultado.TarjetasAgregadas,
                TarjetasActualizadas = resultado.TarjetasActualizadas,
                Conflictos = 0 // detección real de conflictos bilaterales = v2 (requiere timestamps de sincronización)
            }, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);

        return new ImportSummaryDto(notasActualizadas, tarjetasAgregadas, tarjetasActualizadas, 0, resultados);
    }

    private async Task<ImportFileResultDto> ImportarArchivoAsync(ImportFileDto archivo, CancellationToken ct)
    {
        ParsedNote parsed;
        try
        {
            parsed = MarkdownParser.Parse(archivo.Contenido);
        }
        catch (Exception ex)
        {
            return new ImportFileResultDto(archivo.Nombre, "error", $"No se pudo parsear: {ex.Message}", 0, 0);
        }

        if (parsed.Id is null)
            return new ImportFileResultDto(archivo.Nombre, "sin-id",
                "El frontmatter no tiene 'id': crea la nota en la app y vuelve a exportarla.", 0, 0);

        var note = await _notes.GetWithDetailsAsync(parsed.Id.Value, ct);
        if (note is null)
            return new ImportFileResultDto(archivo.Nombre, "no-encontrada",
                $"No existe una nota con id {parsed.Id}.", 0, 0);

        // ---------- Nota: ¿cambió el contenido? ----------
        bool notaCambio = false;
        if (!string.IsNullOrWhiteSpace(parsed.Titulo) || !string.IsNullOrWhiteSpace(parsed.Cuerpo))
        {
            var dto = new DTOs.Notes.UpdateNoteDto(
                string.IsNullOrWhiteSpace(parsed.Titulo) ? note.Titulo : parsed.Titulo!,
                string.IsNullOrWhiteSpace(parsed.Cuerpo) ? note.Cuerpo : parsed.Cuerpo,
                parsed.Metafora ?? note.Metafora,
                note.Dificultad);

            // Comparar contra lo guardado: si nada cambió, no se toca (el
            // ContentHash se recalcularía igual — evitamos updates vacíos).
            if (dto.Titulo != note.Titulo || dto.Cuerpo != note.Cuerpo || dto.Metafora != note.Metafora)
            {
                await _noteService.UpdateAsync(note.Id, dto, ct); // recalcula ContentHash
                notaCambio = true;
            }
        }

        if (parsed.Tags.Count > 0)
        {
            var tagsActuales = note.Tags.Select(t => t.Nombre).OrderBy(t => t).ToList();
            var tagsNuevos = parsed.Tags.OrderBy(t => t).ToList();
            if (!tagsActuales.SequenceEqual(tagsNuevos))
            {
                await _noteService.SetTagsAsync(note.Id, new DTOs.Notes.SetTagsDto(parsed.Tags), ct);
                notaCambio = true;
            }
        }

        // ---------- Tarjetas: reconciliar por ^marker ----------
        int agregadas = 0, actualizadas = 0;
        var cardsPorMarker = note.Cards.ToDictionary(c => c.Marker, c => c);

        foreach (var pc in parsed.Cards)
        {
            if (pc.Marker is not null && cardsPorMarker.TryGetValue(pc.Marker, out var existente))
            {
                // Misma tarjeta: actualizar contenido SIN tocar su agenda.
                if (existente.Pregunta != pc.Pregunta || existente.Respuesta != pc.Respuesta)
                {
                    // ⚠️ Fase 7.5: la METÁFORA se conserva explícitamente. No viaja
                    // al .md (decisión: no romper el contrato del plugin), así que
                    // el .md reimportado no la trae; si no la reenviáramos aquí,
                    // reimportar la BORRARÍA. Es la misma lección del bug #11:
                    // al añadir un campo, revisar el ciclo COMPLETO que lo escribe.
                    await _cardService.UpdateAsync(existente.Id,
                        new DTOs.Cards.UpdateCardDto(pc.Pregunta, pc.Respuesta, existente.Metafora), ct);
                    actualizadas++;
                }
            }
            else
            {
                // Nueva (sin marker o marker desconocido): se crea y entra hoy.
                await _cardService.CreateAsync(note.Id,
                    new DTOs.Cards.CreateCardDto(pc.Pregunta, pc.Respuesta), ct);
                agregadas++;
            }
        }

        var estado = notaCambio ? "actualizada" : "sin-cambios";
        return new ImportFileResultDto(archivo.Nombre, estado, null, agregadas, actualizadas);
    }
}
