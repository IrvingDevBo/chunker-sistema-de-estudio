using System.Text.Json.Serialization;

namespace Chunker.Application.DTOs.Bridge;

// FRONTERA CONGELADA: cada propiedad de este archivo fija con
// [property: JsonPropertyName] la clave camelCase del CONTRATO-PUENTE. Los
// identificadores C# estan en ingles; el JSON que consume el planificador
// externo NO cambia ni un byte. Si una clave debe cambiar, es una decision a
// negociar con el otro proyecto, no un detalle de implementacion.

/// <summary>
/// Respuesta completa del puente (Fase 10). Las dos mitades son opcionales:
/// el planificador puede pedir solo una.
///
/// CONTRATO: este DTO es lo que consume un sistema EXTERNO. Cambiar un nombre
/// de campo rompe al otro lado, así que el <see cref="Version"/> viaja dentro
/// para que el planificador pueda detectar un cambio incompatible.
/// </summary>
public record BridgeDto(
    [property: JsonPropertyName("generadoEn")] DateTimeOffset GeneratedAt,
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("evidencia")] EvidenceDto? Evidence,
    [property: JsonPropertyName("sugerencias")] SuggestionsDto? Suggestions);

/// <summary>
/// Lo que REALMENTE pasó un día (fecha local). El planificador lo usa para
/// pre-marcar su registro diario — nunca para crearlo: si Irving dice que algo
/// no cuenta como cumplido, gana Irving.
/// </summary>
public record EvidenceDto(
    [property: JsonPropertyName("fecha")] DateOnly Date,
    [property: JsonPropertyName("pomodorosCompletados")] int CompletedPomodoros,
    [property: JsonPropertyName("pomodorosAbandonados")] int AbandonedPomodoros,
    [property: JsonPropertyName("minutosFocoReal")] int ActualFocusMinutes,
    [property: JsonPropertyName("minutosNotasReal")] int ActualNotesMinutes,
    [property: JsonPropertyName("tarjetasRepasadas")] int ReviewedCards,
    [property: JsonPropertyName("porCalificacion")] Dictionary<string, int> ByGrade,
    [property: JsonPropertyName("pendientesResueltos")] int ResolvedActionItems,
    [property: JsonPropertyName("pendientesAbiertos")] int OpenActionItems,
    [property: JsonPropertyName("rondasCerradas")] int ClosedRounds,
    [property: JsonPropertyName("porMateria")] List<EvidenceSubjectDto> BySubject);

/// <summary>
/// Desglose de un día por materia. <paramref name="AchievedBlocks"/> y
/// <paramref name="Goal"/> solo se llenan en materias de tipo Trabajo
/// (Fase 8); en Estudio van null porque allí no se declara objetivo.
/// </summary>
public record EvidenceSubjectDto(
    [property: JsonPropertyName("materiaId")] Guid SubjectId,
    [property: JsonPropertyName("materia")] string Subject,
    [property: JsonPropertyName("tipoMateria")] string SubjectType,
    [property: JsonPropertyName("bloques")] int Blocks,
    [property: JsonPropertyName("minutosFocoReal")] int ActualFocusMinutes,
    [property: JsonPropertyName("bloquesLogrados")] int? AchievedBlocks,
    [property: JsonPropertyName("objetivo")] string? Goal);

/// <summary>
/// Lo que convendría hacer un día. <paramref name="TotalMinutes"/> suma solo
/// los ítems NO descartables: es el número que el planificador contrasta contra
/// las horas reales del día para avisar si está sobrecargado.
/// </summary>
public record SuggestionsDto(
    [property: JsonPropertyName("fecha")] DateOnly Date,
    [property: JsonPropertyName("minutosTotales")] int TotalMinutes,
    [property: JsonPropertyName("velocidadRepaso")] ReviewSpeedDto ReviewSpeed,
    [property: JsonPropertyName("items")] List<SuggestionItemDto> Items);

/// <summary>
/// De dónde salió el tiempo por tarjeta. Se declara para que nada quede en fe
/// ciega: si el número parece raro, se sabe si viene del historial real o del
/// respaldo genérico. <paramref name="Source"/> ∈ "derivado" | "respaldo".
/// </summary>
public record ReviewSpeedDto(
    [property: JsonPropertyName("segundosPorTarjeta")] int SecondsPerCard,
    [property: JsonPropertyName("muestras")] int Samples,
    [property: JsonPropertyName("origen")] string Source);

/// <summary>
/// Un candidato para el día. <paramref name="Reason"/> es texto en español ya
/// redactado: el planificador lo MUESTRA tal cual, nunca lo interpreta. Eso es
/// lo que permite que Chunker cambie su algoritmo por dentro (p. ej. el día que
/// FSRS sustituya a SM-2) sin romper nada del otro lado.
/// </summary>
public record SuggestionItemDto(
    [property: JsonPropertyName("tipo")] string Type,
    [property: JsonPropertyName("titulo")] string Title,
    [property: JsonPropertyName("materiaId")] Guid? SubjectId,
    [property: JsonPropertyName("materia")] string? Subject,
    [property: JsonPropertyName("tipoMateria")] string? SubjectType,
    [property: JsonPropertyName("temaId")] Guid? TopicId,
    [property: JsonPropertyName("tema")] string? Topic,
    [property: JsonPropertyName("minutosEstimados")] int? EstimatedMinutes,
    [property: JsonPropertyName("urgencia")] string Urgency,
    [property: JsonPropertyName("descartable")] bool Dismissible,
    [property: JsonPropertyName("tecnica")] string Technique,
    [property: JsonPropertyName("motivo")] string Reason);
