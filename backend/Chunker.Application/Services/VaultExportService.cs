using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Chunker.Application.Common.Exceptions;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

/// <summary>Resultado de intentar exportar una nota al vault.</summary>
public enum VaultExportOutcome
{
    /// <summary>Se escribió el archivo (primer envío o contenido cambiado).</summary>
    Written,

    /// <summary>El hash coincide con el último envío: no se tocó el vault.</summary>
    Unchanged,

    /// <summary>La compuerta está cerrada: hay tarjetas sin aprobar.</summary>
    NotExportable,
}

/// <summary>
/// Estado de exportación de una nota, visible en la UI. Es INFORMATIVO: exportar no es un logro ni
/// suma a rachas ni estadísticas (regla de la Fase 1).
/// </summary>
public enum VaultExportStatus
{
    /// <summary>No hay fila de envío: la nota nunca se ha depositado en el vault.</summary>
    NeverExported,

    /// <summary>Hay envío y su hash coincide con el contenido actual.</summary>
    UpToDate,

    /// <summary>Hay envío, pero la nota cambió después: conviene reexportar.</summary>
    Changed,
}

/// <summary>Caso de uso: exportar una nota al vault de forma idempotente (Fase 1 del puente al vault).</summary>
public interface IVaultExportService
{
    /// <param name="ahora">
    /// Se recibe como PARÁMETRO (no se lee del reloj dentro) para que el resultado sea determinista,
    /// igual que <see cref="CalendarSynchronizer"/>.
    /// </param>
    Task<VaultExportOutcome> ExportAsync(Guid noteId, DateTime ahora, CancellationToken ct = default);
}

/// <summary>
/// Servicio de exportación al vault (puente al vault, Fase 1): compuerta de verificación,
/// hash de exportación e idempotencia.
///
/// CONCEPTO: la lógica de decisión vive en Application como funciones PURAS (sin BD ni disco),
/// igual que <see cref="Sm2Scheduler"/> y <see cref="VaultSourceWriter"/>. POR QUÉ: lo que
/// decide si se exporta, si cambió algo o en qué estado está una nota es regla de negocio;
/// como función pura se prueba de forma determinista sin levantar nada.
///
/// Las dependencias (notas, filas de rastreo, escritor de archivos) entran por interfaz: así el
/// envío completo se prueba contra dobles en memoria, igual que <see cref="CalendarSynchronizer"/>
/// contra <see cref="ICalendarProvider"/>. Es una vía única: deja el archivo y no lee del vault.
/// </summary>
public class VaultExportService : IVaultExportService
{
    private readonly INoteRepository _notas;
    private readonly IVaultExportRepository _exportaciones;
    private readonly IVaultWriter _vault;
    private readonly IUnitOfWork _unitOfWork;

    public VaultExportService(
        INoteRepository notas,
        IVaultExportRepository exportaciones,
        IVaultWriter vault,
        IUnitOfWork unitOfWork)
    {
        _notas = notas;
        _exportaciones = exportaciones;
        _vault = vault;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Orquestación del envío: compuerta → generar → hash → comparar → escribir/omitir → upsert de la fila.
    ///
    /// CONCEPTO: idempotencia por comparación de huellas. Si el hash actual coincide con el del último
    /// envío, no se escribe nada: repetir la exportación es inofensivo. Si cambió, se reescribe con el
    /// MISMO origin_id y se actualiza la fila.
    /// </summary>
    public async Task<VaultExportOutcome> ExportAsync(Guid noteId, DateTime ahora, CancellationToken ct = default)
    {
        var nota = await _notas.GetWithDetailsAsync(noteId, ct)
            ?? throw new NotFoundException("Nota", noteId);

        if (!CanExport(nota))
            return VaultExportOutcome.NotExportable;

        var sourceKind = SourceKindOf(nota);
        var hash = ComputeExportHash(nota);
        var fileName = VaultSourceWriter.FileName(nota);

        // CONCEPTO: la fila se busca por la NOTA (SourceId), no por su clase. POR QUÉ: origin_id = chunker-<NoteId>
        // es la identidad del artefacto; si la clase formara parte de la búsqueda, al cambiar de clase no
        // encontraríamos la fila anterior, no sabríamos qué archivo limpiar y quedarían dos archivos con el mismo origin_id.
        var fila = await _exportaciones.FindAsync(nota.Id, ct);

        // Mismo hash = mismo contenido emitido desde el último envío: no se reescribe. El hash incluye la clase
        // (ExportoCanonico.Reference), así que un cambio de clase siempre cae en la rama de reescritura.
        if (fila is not null && fila.ExportHash == hash)
            return VaultExportOutcome.Unchanged;

        // CONCEPTO: orden "escribir nuevo, luego limpiar viejo". POR QUÉ: si el paso de escritura
        // fallara, el archivo anterior seguiría ahí (el vault nunca se queda sin nada). Borrar
        // primero dejaría un hueco si la escritura fallaba después.
        await _vault.WriteAtomicAsync(fileName, VaultSourceWriter.Generate(nota), ct);

        // Si cambió el nombre (por título o por clase, p. ej. "(source)" → "(reference)"), quitamos el archivo
        // anterior para dejar un solo archivo por origin_id. Es best-effort: el vault pudo haberlo movido ya.
        if (fila is not null && fila.FileName != fileName)
            await _vault.TryDeleteAsync(fila.FileName, ct);

        if (fila is null)
        {
            await _exportaciones.AddAsync(new VaultExport
            {
                Id = Guid.NewGuid(),
                SourceKind = sourceKind,
                SourceId = nota.Id,
                // origin_id = "chunker-<guid>": identidad estable, no cambia entre reenvíos.
                OriginId = $"chunker-{nota.Id}",
                ExportHash = hash,
                FileName = fileName,
                ExportedAt = ahora,
            }, ct);
        }
        else
        {
            // CONCEPTO: se actualiza la MISMA fila y se cambia también su clase. POR QUÉ: el índice único
            // (SourceKind, SourceId) sigue válido porque la nota conserva una sola fila; crear otra
            // dejaría dos filas para la misma nota. Así no hace falta migración.
            fila.SourceKind = sourceKind;
            fila.ExportHash = hash;
            fila.FileName = fileName;
            fila.ExportedAt = ahora;
            _exportaciones.Update(fila);
        }

        await _unitOfWork.SaveChangesAsync(ct);
        return VaultExportOutcome.Written;
    }

    /// <summary>
    /// Compuerta de verificación: una nota es exportable solo si TODAS sus tarjetas están
    /// aprobadas (<see cref="Card.ApprovedAt"/> con fecha).
    ///
    /// POR QUÉ: el Second Brain recibe material verificado de memoria; una tarjeta en
    /// práctica aún no cuajó y no debe salir del sistema. Sin tarjetas la regla es vacuamente
    /// verdadera (<c>All</c> sobre una colección vacía es <c>true</c>), y eso es lo que se quiere:
    /// una nota sin preguntas (p. ej. de referencia) no queda bloqueada.
    /// </summary>
    public static bool CanExport(Note note) => note.Cards.All(c => c.ApprovedAt != null);

    /// <summary>
    /// Clase de artefacto (<c>source_kind</c> del contrato) de una nota: <c>reference</c> si está marcada
    /// como referencia; si no, <c>recalled-chunk</c>. Valores congelados por el contrato.
    /// POR QUÉ es un método público: el envío guarda la clase en la fila y la lista de notas compara esa
    /// clase con la actual para mostrar el estado; ambos deben usar EXACTAMENTE la misma regla, o podrían
    /// mostrar un estado falso.
    /// </summary>
    public static string SourceKindOf(Note note) => note.IsReference ? "reference" : "recalled-chunk";

    /// <summary>
    /// Estado de exportación de una nota comparando su hash ACTUAL con el del último envío.
    ///
    /// CONCEPTO: estado DERIVADO (función pura de dos entradas). POR QUÉ no se guarda: un campo
    /// "estado" persistido podría quedar desfasado si alguien edita la nota sin pasar por el envío;
    /// calcularlo de la huella actual siempre refleja lo que de verdad cambió.
    /// </summary>
    /// <param name="note">La nota con su contenido actual.</param>
    /// <param name="ultimoEnvio">Fila de rastreo del último envío, o null si nunca se exportó.</param>
    public static VaultExportStatus GetStatus(Note note, VaultExport? ultimoEnvio)
    {
        if (ultimoEnvio is null)
            return VaultExportStatus.NeverExported;

        return ComputeExportHash(note) == ultimoEnvio.ExportHash
            ? VaultExportStatus.UpToDate
            : VaultExportStatus.Changed;
    }

    /// <summary>
    /// Hash SHA-256 (hex minúscula) de TODO lo que el artefacto emite para la nota.
    ///
    /// CONCEPTO: hash de CONTENIDO canónico. Un hash es una huella: dos entradas iguales dan la
    /// misma huella y cualquier cambio relevante la altera. Aquí la entrada no es el archivo tal
    /// cual, sino una representación canónica (ver <see cref="ExportoCanonico"/>): solo lo que el
    /// artefacto emite, con las colecciones ORDENADAS. POR QUÉ así: la reexportación compara
    /// huellas para decidir si reescribe. Si el hash dependiera del orden en que EF devuelve tags,
    /// tarjetas o enlaces, reescribiríamos archivos idénticos; si ignorara algo que sí se emite,
    /// dejaríamos el vault desactualizado.
    ///
    /// POR QUÉ NO es <c>Note.ContentHash</c>: ese cubre solo Title+Body+Metaphor y no ve tarjetas,
    /// tags, course_url ni enlaces. Son huellas con alcances distintos a propósito.
    /// </summary>
    public static string ComputeExportHash(Note note)
    {
        var canonico = ExportoCanonico.Desde(note);

        // CONCEPTO: serialización canónica. Las propiedades de un record se serializan siempre en
        // el orden en que están declaradas, así que el JSON es el mismo para la misma entrada.
        var json = JsonSerializer.Serialize(canonico);

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>
    /// Forma canónica de lo emitido. Solo incluye los campos que el artefacto realmente escribe
    /// (mismo criterio que <see cref="VaultSourceWriter"/>): para una nota de referencia no entran
    /// metáfora, tarjetas ni enlaces, porque no se emiten.
    /// </summary>
    private sealed record ExportoCanonico(
        bool Reference,
        string Title,
        string Body,
        string? Metaphor,
        string Date,
        string? Subject,
        string? Topic,
        string? CourseUrl,
        IReadOnlyList<string> Tags,
        IReadOnlyList<string> Links,
        IReadOnlyList<TarjetaCanonica> Cards)
    {
        public static ExportoCanonico Desde(Note note)
        {
            var subject = note.Topic?.Subject;
            var esReferencia = note.IsReference;

            // Tags ordenados con orden ordinal (no cultural) para que el resultado no dependa de la
            // configuración regional de la máquina.
            var tags = note.Tags.Select(t => t.Name).OrderBy(t => t, StringComparer.Ordinal).ToList();

            // Enlaces y tarjetas ordenados por Guid: mismo orden siempre, sin importar cómo los cargó EF.
            var links = esReferencia
                ? new List<string>()
                : note.OutgoingLinks.Select(l => l.ToNoteId).OrderBy(id => id).Select(id => id.ToString()).ToList();

            var cards = esReferencia
                ? new List<TarjetaCanonica>()
                : note.Cards.OrderBy(c => c.Id)
                    .Select(c => new TarjetaCanonica(c.Id.ToString(), c.Question, c.Answer))
                    .ToList();

            return new ExportoCanonico(
                Reference: esReferencia,
                Title: note.Title,
                Body: note.Body,
                // La metáfora solo se emite si tiene texto (igual que el generador): un espacio en
                // blanco no debe cambiar la huella.
                Metaphor: esReferencia || string.IsNullOrWhiteSpace(note.Metaphor) ? null : note.Metaphor,
                // Fecha como la escribe el frontmatter (yyyy-MM-dd): la hora no se emite, no debe
                // alterar la huella.
                Date: note.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Subject: subject?.Name,
                Topic: note.Topic?.Name,
                CourseUrl: string.IsNullOrWhiteSpace(subject?.CourseUrl) ? null : subject!.CourseUrl,
                Tags: tags,
                Links: links,
                Cards: cards);
        }
    }

    /// <summary>Tarjeta tal como viaja en el artefacto: id completo, pregunta y respuesta.</summary>
    private sealed record TarjetaCanonica(string Id, string Question, string Answer);
}
