namespace Chunker.Application.DTOs.Puente;

/// <summary>
/// Respuesta completa del puente (Fase 10). Las dos mitades son opcionales:
/// el planificador puede pedir solo una.
///
/// CONTRATO: este DTO es lo que consume un sistema EXTERNO. Cambiar un nombre
/// de campo rompe al otro lado, así que el <see cref="Version"/> viaja dentro
/// para que el planificador pueda detectar un cambio incompatible.
/// </summary>
public record PuenteDto(
    DateTimeOffset GeneradoEn,
    string Version,
    EvidenciaDto? Evidencia,
    SugerenciasDto? Sugerencias);

/// <summary>
/// Lo que REALMENTE pasó un día (fecha local). El planificador lo usa para
/// pre-marcar su registro diario — nunca para crearlo: si Irving dice que algo
/// no cuenta como cumplido, gana Irving.
/// </summary>
public record EvidenciaDto(
    DateOnly Fecha,
    int PomodorosCompletados,
    int PomodorosAbandonados,
    int MinutosFocoReal,
    int MinutosNotasReal,
    int TarjetasRepasadas,
    Dictionary<string, int> PorCalificacion,
    int PendientesResueltos,
    int PendientesAbiertos,
    int RondasCerradas,
    List<EvidenciaMateriaDto> PorMateria);

/// <summary>
/// Desglose de un día por materia. <paramref name="BloquesLogrados"/> y
/// <paramref name="Objetivo"/> solo se llenan en materias de tipo Trabajo
/// (Fase 8); en Estudio van null porque allí no se declara objetivo.
/// </summary>
public record EvidenciaMateriaDto(
    Guid MateriaId,
    string Materia,
    string TipoMateria,
    int Bloques,
    int MinutosFocoReal,
    int? BloquesLogrados,
    string? Objetivo);

/// <summary>
/// Lo que convendría hacer un día. <paramref name="MinutosTotales"/> suma solo
/// los ítems NO descartables: es el número que el planificador contrasta contra
/// las horas reales del día para avisar si está sobrecargado.
/// </summary>
public record SugerenciasDto(
    DateOnly Fecha,
    int MinutosTotales,
    VelocidadRepasoDto VelocidadRepaso,
    List<SugerenciaItemDto> Items);

/// <summary>
/// De dónde salió el tiempo por tarjeta. Se declara para que nada quede en fe
/// ciega: si el número parece raro, se sabe si viene del historial real o del
/// respaldo genérico. <paramref name="Origen"/> ∈ "derivado" | "respaldo".
/// </summary>
public record VelocidadRepasoDto(int SegundosPorTarjeta, int Muestras, string Origen);

/// <summary>
/// Un candidato para el día. <paramref name="Motivo"/> es texto en español ya
/// redactado: el planificador lo MUESTRA tal cual, nunca lo interpreta. Eso es
/// lo que permite que Chunker cambie su algoritmo por dentro (p. ej. el día que
/// FSRS sustituya a SM-2) sin romper nada del otro lado.
/// </summary>
public record SugerenciaItemDto(
    string Tipo,
    string Titulo,
    Guid? MateriaId,
    string? Materia,
    string? TipoMateria,
    Guid? TemaId,
    string? Tema,
    int? MinutosEstimados,
    string Urgencia,
    bool Descartable,
    string Tecnica,
    string Motivo);
