namespace Chunker.Application.DTOs.Study;

/// <summary>
/// Tema candidato a "hard-start" (empezar por lo difícil, ficha 19). Ordenados
/// por Dificultad desc: el modo difuso trabaja lo duro en segundo plano.
/// </summary>
public record HardStartTopicDto(
    Guid TopicId,
    string TopicNombre,
    Guid SubjectId,
    string SubjectNombre,
    int? Dificultad,
    int Notas);

/// <summary>
/// Sesión intercalada (interleaving real, ficha 7): la lista de temas que se
/// están mezclando + las tarjetas ya ALTERNADAS entre ellos (round-robin).
/// </summary>
public record InterleavedSessionDto(
    List<string> Temas,
    List<Cards.DueCardDto> Tarjetas);

// ------------------------------- Fase 6.4 -------------------------------

/// <summary>
/// Tema "dominado": cada tarjeta con ≥3 repasos y ≥90% de aciertos (bien/fácil).
/// Señal para pedirle a Claude un set más difícil (rotación de bancos).
/// </summary>
public record TemaDominadoDto(
    Guid TopicId,
    string TopicNombre,
    string SubjectNombre,
    int Tarjetas,
    double TasaAciertos);

/// <summary>Tarjeta "atascada": sus últimos 3 repasos fueron "otraVez/dificil". Reescríbela (Feynman).</summary>
public record TarjetaAtascadaDto(
    Guid CardId,
    string Pregunta,
    string TopicNombre,
    string SubjectNombre);

/// <summary>Las dos listas de la señal de rotación de bancos (Fase 6.4).</summary>
public record SenalesDominioDto(
    List<TemaDominadoDto> Dominados,
    List<TarjetaAtascadaDto> Atascadas);

// ------------------------------- Fase 11 -------------------------------

/// <summary>
/// Una nota que se escribió y nunca se convirtió en tarjetas (Fase 11.1).
/// Escribir la nota es elaboración; recuperarla después es lo que la fija. Sin
/// tarjeta, la nota es un archivo, no un recuerdo.
/// </summary>
public record NotaSinTarjetasDto(
    Guid Id,
    string Titulo,
    string MateriaNombre,
    string TemaNombre,
    Guid TemaId,
    Guid SubjectId,
    int DiasDesdeCreacion);

/// <summary>Total + la lista. El total permite decir "y N más" sin pintarlas todas.</summary>
public record NotasSinTarjetasDto(int Total, List<NotaSinTarjetasDto> Notas);

/// <summary>
/// Una tarjeta que marqué como problemática durante una ronda y que TODAVÍA no
/// he editado (Fase 11.3). Si la misma tarjeta se marcó en varias rondas se
/// agrega en una sola fila: los booleanos con OR y las observaciones apiladas.
/// </summary>
public record TarjetaReportadaDto(
    Guid CardId,
    string Pregunta,
    Guid NoteId,
    string TemaNombre,
    string MateriaNombre,
    Guid SubjectId,
    Guid TemaId,
    bool ProblemaPregunta,
    bool ProblemaMetafora,
    List<string> Observaciones,
    DateTime UltimaMarcaEn);
