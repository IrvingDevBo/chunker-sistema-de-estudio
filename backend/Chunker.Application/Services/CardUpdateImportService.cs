using System.Text.RegularExpressions;
using Chunker.Application.DTOs.Import;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

public interface ICardUpdateImportService
{
    /// <summary>Vista previa: NO escribe nada. Cuenta actualizaciones, creaciones, sin-cambios y errores.</summary>
    Task<CardUpdatePreviewDto> PreviewAsync(CardUpdateRequestDto request, CancellationToken ct = default);

    /// <summary>
    /// Aplica el lote. Recalcula el plan: si hay cualquier error, NO escribe nada y devuelve la vista
    /// previa con los errores. Si no, aplica TODO en un solo <c>SaveChangesAsync</c> (todo o nada).
    /// </summary>
    Task<CardUpdatePreviewDto> ApplyAsync(CardUpdateRequestDto request, CancellationToken ct = default);
}

/// <summary>
/// Importador "Actualizar preguntas" (spec card-update-import, design D4). Un solo plan sirve para la
/// vista previa y para el guardado. Reglas que tienen que ser verdad del SERVIDOR (no de la UI):
/// la búsqueda del marcador es GLOBAL (una ronda cruza notas), un marcador desconocido es error (nunca
/// un duplicado en silencio), y el guardado es todo-o-nada. El contexto connection (A2f) crea una nota
/// nueva en el tema "Conexiones y escenarios" con el título y las fuentes del texto.
/// </summary>
public class CardUpdateImportService : ICardUpdateImportService
{
    private readonly ICardRepository _cards;
    private readonly INoteRepository _notes;
    private readonly ITopicService _topics;
    private readonly IUnitOfWork _unitOfWork;

    public CardUpdateImportService(
        ICardRepository cards,
        INoteRepository notes,
        ITopicService topics,
        IUnitOfWork unitOfWork)
    {
        _cards = cards;
        _notes = notes;
        _topics = topics;
        _unitOfWork = unitOfWork;
    }

    private static readonly Regex HeaderSeparator = new(@"^===\s*$", RegexOptions.Multiline);
    private static readonly Regex TitleLine = new(@"^#\s+(.+)$");
    private static readonly Regex SourcesHeading = new(@"^##\s+Fuentes\s*$", RegexOptions.IgnoreCase);

    /// <summary>Plan interno: lo que el apply va a hacer, reusado por la vista previa.</summary>
    private sealed class Plan
    {
        public List<(Card Card, string Q, string A, string? M)> Updates { get; } = new();
        public List<(Guid NoteId, string Q, string A, string? M)> Creates { get; } = new();
        public int Unchanged { get; set; }
        public List<string> Errors { get; } = new();

        /// <summary>Nota a crear (contexto connection): título + fuentes (Recurso) en la materia dada.</summary>
        public (string Title, string? Resource, Guid SubjectId)? NewNote { get; set; }

        public CardUpdatePreviewDto ToDto() => new(Updates.Count, Creates.Count, Unchanged, Errors);
    }

    public async Task<CardUpdatePreviewDto> PreviewAsync(CardUpdateRequestDto request, CancellationToken ct = default) =>
        (await BuildPlanAsync(request, ct)).ToDto();

    public async Task<CardUpdatePreviewDto> ApplyAsync(CardUpdateRequestDto request, CancellationToken ct = default)
    {
        var plan = await BuildPlanAsync(request, ct);
        if (plan.Errors.Count > 0)
            return plan.ToDto(); // todo o nada: con errores no se escribe

        var ahora = DateTime.UtcNow;

        // Contexto connection: la nota nueva nace primero (en el tema de conexiones) y hereda las creaciones.
        Guid? notaNueva = null;
        if (plan.NewNote is { } nn)
        {
            var topicId = await _topics.GetOrCreateConnectionsTopicAsync(nn.SubjectId, ct);
            var nota = new Note
            {
                Id = Guid.NewGuid(),
                TopicId = topicId,
                Title = nn.Title,
                Body = string.Empty,
                Resource = nn.Resource,
                CreatedAt = ahora,
            };
            await _notes.AddAsync(nota, ct);
            notaNueva = nota.Id;
        }

        foreach (var (card, q, a, m) in plan.Updates)
        {
            // Editar el contenido NO toca la agenda ni la aprobación (conserva ApprovedAt y su repaso).
            card.Question = q;
            card.Answer = a;
            card.Metaphor = m;
            card.UpdatedAt = ahora; // editar cierra la marca "revisar" y reinicia el conteo de fallas
            _cards.Update(card);
        }

        foreach (var (noteId, q, a, m) in plan.Creates)
        {
            var card = new Card
            {
                Id = Guid.NewGuid(),
                NoteId = notaNueva ?? noteId, // en connection todas van a la nota nueva
                Question = q,
                Answer = a,
                Metaphor = m,
                CreatedAt = ahora,
                // Toda tarjeta nueva nace EN PRÁCTICA (ApprovedAt nulo), como cualquier tarjeta nueva.
            };
            card.Schedule = Sm2Scheduler.CreateInitial(card.Id);
            await _cards.AddAsync(card, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);
        return plan.ToDto();
    }

    private async Task<Plan> BuildPlanAsync(CardUpdateRequestDto request, CancellationToken ct)
    {
        var plan = new Plan();

        // El texto de las tarjetas y la nota de destino dependen del contexto. En connection, además, se
        // separa la cabecera (# título + ## Fuentes) del bloque de tarjetas.
        var (cardsText, destino) = await ResolverContextoAsync(request, plan, ct);

        var parsed = CardUpdateParser.Parse(cardsText);
        plan.Errors.AddRange(parsed.Errors);

        var todas = await _cards.ListAllWithNoteAndScheduleTrackedAsync(ct);
        var porMarcador = todas.GroupBy(c => c.Marker).ToDictionary(g => g.Key, g => g.ToList());

        // Un mismo ^marcador repetido en el texto es error (spec): detectarlo antes de procesar.
        var repetidos = parsed.Cards
            .Where(c => c.Marker is not null)
            .GroupBy(c => c.Marker!)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToHashSet();
        foreach (var marca in repetidos)
            plan.Errors.Add($"El marcador ^{marca} aparece más de una vez en el texto.");

        foreach (var tarjeta in parsed.Cards)
        {
            if (tarjeta.Marker is not null)
            {
                if (repetidos.Contains(tarjeta.Marker)) continue; // ya reportado
                var card = Resolver(tarjeta.Marker, porMarcador, plan, tarjeta.Index);
                if (card is null) continue;

                if (SinCambios(card, tarjeta))
                    plan.Unchanged++;
                else
                    plan.Updates.Add((card, tarjeta.Question, tarjeta.Answer, tarjeta.Metaphor));
            }
            else if (tarjeta.NewFromMarker is not null)
            {
                var original = Resolver(tarjeta.NewFromMarker, porMarcador, plan, tarjeta.Index);
                if (original is null) continue;
                plan.Creates.Add((original.NoteId, tarjeta.Question, tarjeta.Answer, tarjeta.Metaphor));
            }
            else
            {
                if (destino is null)
                {
                    plan.Errors.Add($"Tarjeta {tarjeta.Index}: no tiene marcador y no hay nota de destino " +
                                    "(solo se pueden crear tarjetas sin marcador al importar desde una nota).");
                    continue;
                }
                plan.Creates.Add((destino.Value, tarjeta.Question, tarjeta.Answer, tarjeta.Metaphor));
            }
        }

        return plan;
    }

    /// <summary>
    /// Devuelve (texto de las tarjetas, nota de destino para las tarjetas sin metadatos). En note es la
    /// nota del contexto; en selection no hay destino; en connection se parsea la cabecera, se valida y
    /// la nota de destino es la nueva (su id se resuelve en el apply, para no escribir en la vista previa).
    /// </summary>
    private async Task<(string CardsText, Guid? Destino)> ResolverContextoAsync(
        CardUpdateRequestDto request, Plan plan, CancellationToken ct)
    {
        var ctx = request.Context;
        switch (ctx.Kind)
        {
            case "note":
                if (ctx.NoteId is not { } noteId) return (request.Text, null);
                if (!await _notes.ExistsAsync(noteId, ct))
                {
                    plan.Errors.Add("La nota de destino no existe.");
                    return (request.Text, null);
                }
                return (request.Text, noteId);

            case "connection":
                return ResolverConexion(request, plan);

            default: // selection (práctica / repaso / panel): sin nota de destino
                return (request.Text, null);
        }
    }

    /// <summary>
    /// Parte el texto de conexión en cabecera (# título + ## Fuentes, hasta la primera línea <c>===</c>) y
    /// tarjetas. Valida que haya título y, en búsqueda profunda, fuentes. Deja la nota a crear en el plan;
    /// su tema se resuelve en el apply. Las tarjetas sin metadatos irán a esa nota nueva.
    /// </summary>
    private (string CardsText, Guid? Destino) ResolverConexion(CardUpdateRequestDto request, Plan plan)
    {
        if (request.Context.SubjectId is not { } subjectId)
        {
            plan.Errors.Add("Falta la materia para la sesión de conexión.");
            return (string.Empty, null);
        }

        var norm = (request.Text ?? string.Empty).Replace("\r\n", "\n");
        var sep = HeaderSeparator.Match(norm);
        var header = sep.Success ? norm[..sep.Index] : norm;
        var cardsText = sep.Success ? norm[(sep.Index + sep.Length)..] : string.Empty;

        var headerLines = header.Split('\n');
        var title = headerLines
            .Select(l => TitleLine.Match(l.Trim()))
            .FirstOrDefault(m => m.Success)?.Groups[1].Value.Trim();

        // Fuentes: el texto bajo "## Fuentes" dentro de la cabecera, hasta su final.
        string? sources = null;
        var idxFuentes = Array.FindIndex(headerLines, l => SourcesHeading.IsMatch(l.Trim()));
        if (idxFuentes >= 0)
        {
            var cuerpo = string.Join('\n', headerLines.Skip(idxFuentes + 1)).Trim();
            sources = cuerpo.Length > 0 ? cuerpo : null;
        }

        if (string.IsNullOrWhiteSpace(title))
            plan.Errors.Add("La sesión de conexión necesita una línea \"# título\".");
        if (request.Context.Deep && sources is null)
            plan.Errors.Add("La búsqueda profunda necesita una sección \"## Fuentes\" con las fuentes citadas.");

        // La nota nueva se arma solo si el título existe (si no, el error ya bloquea el apply).
        if (!string.IsNullOrWhiteSpace(title))
            plan.NewNote = (title!, sources, subjectId);

        // Las tarjetas sin marcador van a la nota nueva: destino no nulo (el id real lo pone el apply).
        return (cardsText, Guid.Empty);
    }

    private static Card? Resolver(
        string marcador, Dictionary<string, List<Card>> porMarcador, Plan plan, int indice)
    {
        if (!porMarcador.TryGetValue(marcador, out var lista) || lista.Count == 0)
        {
            plan.Errors.Add($"Tarjeta {indice}: el marcador ^{marcador} no existe en ninguna tarjeta.");
            return null;
        }
        if (lista.Count > 1)
        {
            plan.Errors.Add($"Tarjeta {indice}: el marcador ^{marcador} es ambiguo (coincide con más de una tarjeta).");
            return null;
        }
        return lista[0];
    }

    private static bool SinCambios(Card card, ParsedCardUpdate t) =>
        card.Question == t.Question
        && card.Answer == t.Answer
        && (card.Metaphor ?? string.Empty) == (t.Metaphor ?? string.Empty);
}
