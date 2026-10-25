using Chunker.Application.DTOs.Cards;

namespace Chunker.Application.Services;

/// <summary>Casos de uso de tarjetas y repaso espaciado (PRD §5.4).</summary>
public interface ICardService
{
    Task<List<CardDto>> GetByNoteAsync(Guid noteId, CancellationToken ct = default);
    Task<CardDto> CreateAsync(Guid noteId, CreateCardDto dto, CancellationToken ct = default);
    Task<CardDto> UpdateAsync(Guid id, UpdateCardDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);

    /// <summary>Cola del día, mezclada entre materias (base del interleaving, PRD §5.8).</summary>
    Task<List<DueCardDto>> GetDueAsync(CancellationToken ct = default);

    /// <summary>
    /// Cola del día acotada a las materias dadas (scoped-review). Sigue barajada
    /// entre ellas. Null o vacío = todas, igual que <see cref="GetDueAsync(CancellationToken)"/>.
    /// </summary>
    Task<List<DueCardDto>> GetDueAsync(IReadOnlyCollection<Guid>? subjectIds, CancellationToken ct = default);

    /// <summary>Cola acotada por materias Y/O temas (intersección). Null o vacío = sin ese filtro.</summary>
    Task<List<DueCardDto>> GetDueAsync(
        IReadOnlyCollection<Guid>? subjectIds, IReadOnlyCollection<Guid>? topicIds, CancellationToken ct = default);

    /// <summary>
    /// Cola global con pausa y regreso (B1): sin filtros excluye las materias en pausa y aplica la cuota
    /// del regreso; <paramref name="continueReturn"/> entrega la tanda siguiente de las materias en regreso.
    /// </summary>
    Task<List<DueCardDto>> GetDueAsync(
        IReadOnlyCollection<Guid>? subjectIds, IReadOnlyCollection<Guid>? topicIds, bool continueReturn, CancellationToken ct = default);

    Task<int> CountDueAsync(CancellationToken ct = default);

    /// <summary>Conteo de repasos pendientes de las materias dadas (null o vacío = todas).</summary>
    Task<int> CountDueAsync(IReadOnlyCollection<Guid>? subjectIds, CancellationToken ct = default);

    /// <summary>Autoevaluación: aplica SM-2, registra el log y devuelve la agenda nueva.</summary>
    Task<CardDto> ReviewAsync(Guid id, ReviewRequestDto dto, CancellationToken ct = default);

    /// <summary>
    /// Marca "revisar" (A2e, spec ai-tutor-review): pone o quita <c>ReviewRequestedAt</c> SIN tocar
    /// <c>UpdatedAt</c> (marcar no es editar). Editar la tarjeta cierra la marca por derivación (D6).
    /// </summary>
    Task<CardDto> SetReviewRequestAsync(Guid id, bool requested, CancellationToken ct = default);

    /// <summary>
    /// Estado por tarjeta de una nota para elegirlas en una práctica (spec practice-card-selection):
    /// pregunta, aprobada/en práctica, fallas desde la edición, marcada y reportada. SIN la respuesta.
    /// </summary>
    Task<List<PracticeCardStateDto>> GetPracticeStateByNoteAsync(Guid noteId, CancellationToken ct = default);

    /// <summary>
    /// Fase 6.1: crea una nota contenedora en el tema y cuelga de ella todas las
    /// tarjetas del lote (todas nacen agendadas para hoy, entran a la cola).
    /// </summary>
    Task<CardBatchResultDto> CreateLoteAsync(Guid topicId, CreateCardBatchDto dto, CancellationToken ct = default);
}
