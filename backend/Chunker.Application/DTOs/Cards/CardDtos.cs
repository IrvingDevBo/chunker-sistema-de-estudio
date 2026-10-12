namespace Chunker.Application.DTOs.Cards;

/// <summary>Tarjeta con su estado de repaso (para la Biblioteca).</summary>
public record CardDto(
    Guid Id,
    Guid NoteId,
    string Pregunta,
    string Respuesta,
    string Marker,
    int Intervalo,
    double EaseFactor,
    int Repeticiones,
    DateTime ProximoRepaso,
    string? UltimoResultado,
    string? Metafora = null);

public record CreateCardDto(string Pregunta, string Respuesta, string? Metafora = null);

public record UpdateCardDto(string Pregunta, string Respuesta, string? Metafora = null);

/// <summary>
/// Tarjeta en la COLA de repaso: además del Q/A lleva contexto (materia,
/// tema, nota) para que al repasar sepas de qué chunk viene la pieza.
///
/// Fase 5.4: <c>IlusionCompetencia</c> es una SEÑAL CALCULADA (no persistida):
/// true cuando la tarjeta lleva varias calificaciones seguidas "fácil" sin
/// ningún fallo — posible ilusión de competencia (ficha 6), o pregunta
/// demasiado sencilla. La UI lo usa para una sugerencia suave.
/// </summary>
public record DueCardDto(
    Guid CardId,
    string Pregunta,
    string Respuesta,
    string NotaTitulo,
    string TemaNombre,
    string MateriaNombre,
    string? MateriaColor,
    bool IlusionCompetencia = false,
    // Fase 7.5: la metáfora se muestra SOLO tras revelar la respuesta, y colapsada
    // (verla antes sería una pista gratis que arruina el recuerdo activo).
    string? Metafora = null);

/// <summary>Autoevaluación: "otraVez" | "dificil" | "bien" | "facil".</summary>
public record ReviewRequestDto(string Calificacion);

// ------------------------------- Fase 6.1 -------------------------------

/// <summary>
/// Una tarjeta dentro de un lote pegado ("banco de preguntas"). Fase 7.5:
/// <paramref name="Metafora"/> es el TERCER segmento opcional del formato
/// pegado (pregunta --- respuesta --- metáfora ===).
/// </summary>
public record CardLoteItemDto(string Pregunta, string Respuesta, string? Metafora = null);

/// <summary>
/// Carga masiva de tarjetas (Fase 6.1). Crea UNA nota contenedora en el tema
/// (con <paramref name="TituloNota"/> o un título por defecto) y cuelga de ella
/// todas las tarjetas. El parseo del texto pegado ocurre en el frontend; aquí
/// llega ya estructurado.
/// </summary>
public record CreateCardLoteDto(string? TituloNota, List<CardLoteItemDto> Tarjetas);

/// <summary>Resultado del lote: la nota contenedora creada y cuántas tarjetas entraron.</summary>
public record CardLoteResultDto(Guid NoteId, string NotaTitulo, int Creadas);
