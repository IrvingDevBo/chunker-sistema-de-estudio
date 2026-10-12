namespace Chunker.Application.DTOs.Rondas;

/// <summary>
/// Crear una ronda de práctica (Fase 6.2 / 6.5).
/// - <paramref name="TemaIds"/>: 1 tema (PorTema) o 2–3 (Intercalada).
/// - <paramref name="Turbo"/>: si true, modo Turbo (todas las tarjetas, ignora SM-2).
/// - <paramref name="Tamano"/>: 10 o 15 (por defecto 15). Se ignora en Turbo.
/// El Modo NO lo manda el cliente: lo deriva el servicio (turbo → Turbo; si no,
/// 1 tema → PorTema, 2–3 → Intercalada).
/// </summary>
public record CrearRondaDto(List<Guid> TemaIds, bool Turbo = false, int Tamano = 15);

/// <summary>
/// Guardar mi respuesta a una tarjeta de la ronda. Resultado opcional ("Saque"/"Falle").
/// Fase 11.2: los tres últimos permiten marcar que la TARJETA está mal (no yo).
/// Son opcionales y por defecto false/null: una respuesta sin marcas se guarda
/// exactamente igual que antes de la Fase 11.
/// </summary>
public record GuardarRespuestaDto(
    Guid CardId,
    string MiRespuesta,
    string? Resultado,
    bool PreguntaConProblema = false,
    bool MetaforaConProblema = false,
    string? Observacion = null);

/// <summary>
/// Una tarjeta dentro de una ronda + mi respuesta (si ya la contesté).
/// Pregunta/Respuesta oficial vienen de la tarjeta viva; si la tarjeta fue
/// borrada (CardId null), llegan como marcador.
/// </summary>
public record RondaItemDto(
    Guid RespuestaId,
    int Orden,
    Guid? CardId,
    string Pregunta,
    string Respuesta,
    string TemaNombre,
    string MateriaNombre,
    string? MateriaColor,
    string? MiRespuesta,
    string? Resultado,
    // Fase 7.5: se revela junto con la respuesta oficial, colapsada.
    string? Metafora = null,
    // Fase 11.2: marcas de problema hechas durante la ronda.
    bool PreguntaConProblema = false,
    bool MetaforaConProblema = false,
    string? Observacion = null,
    // Fase 11.4: los 8 hex del Card.Id — identifican la tarjeta sin ambigüedad
    // en la evaluación externa. Null si la tarjeta fue borrada.
    string? Marker = null);

/// <summary>
/// Detalle completo de una ronda: cabecera + todas sus tarjetas en orden (con
/// mis respuestas). Sirve para practicar, retomar y ver el detalle histórico.
/// </summary>
public record RondaDetalleDto(
    Guid Id,
    DateOnly Fecha,
    string Modo,
    DateTime CreatedAt,
    DateTime? CerradaAt,
    List<string> Temas,
    List<RondaItemDto> Items);

/// <summary>Fila del historial de rondas (lista de /rondas).</summary>
public record RondaResumenDto(
    Guid Id,
    DateOnly Fecha,
    string Modo,
    DateTime? CerradaAt,
    List<string> Temas,
    int Total,
    int Respondidas);

/// <summary>Markdown de la ronda para pegar a Claude (Fase 6.3).</summary>
public record RondaMarkdownDto(string Archivo, string Contenido);
