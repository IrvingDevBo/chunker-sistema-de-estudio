using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Una tarjeta dentro de una ronda + MI respuesta (Fase 6.2).
///
/// Las filas se crean PENDIENTES al armar la ronda (MiRespuesta = null): así la
/// ronda "recuerda" su conjunto ordenado de tarjetas y se puede RETOMAR a medias
/// sin re-seleccionar (decisión D-32). Al responder, se rellena MiRespuesta y,
/// opcionalmente, Resultado (auto-marcado subjetivo).
///
/// CardId es OPCIONAL con SetNull: borrar la tarjeta NO destruye mi respuesta
/// histórica (mismo criterio que las anclas de PlanItem/RondaTema). Las
/// respuestas de ronda son historial de PRÁCTICA, no conocimiento: NO viajan al
/// .md de Obsidian (mismo criterio que las transcripciones, D-24).
/// </summary>
public class RespuestaRonda : Entity
{
    public Guid RondaPracticaId { get; set; }
    public RondaPractica? RondaPractica { get; set; }

    // Nullable para SetNull al borrar la tarjeta (ver ChunkerDbContext).
    public Guid? CardId { get; set; }
    public Card? Card { get; set; }

    // Orden dentro de la ronda (0..n-1): preserva la secuencia con la que se
    // presentaron las tarjetas (cola SM-2, round-robin intercalado, o barajado
    // en Turbo) para reproducirla igual al retomar.
    public int Orden { get; set; }

    // null = pendiente (aún no la respondí); con valor = respondida.
    public string? MiRespuesta { get; set; }

    // Auto-marcado OPCIONAL (subjetivo). Se guarda como texto (como los enums).
    public ResultadoRonda? Resultado { get; set; }

    // --- Fase 11.2: marcar el problema en el momento en que se detecta ---
    //
    // El mejor momento para notar que una pregunta está mal formulada es justo
    // al chocar con ella; el peor para arreglarla es a mitad de la ronda. Estas
    // dos banderas dejan constancia en un clic y la corrección se hace después
    // desde el panel de reportadas.
    //
    // Viven en RespuestaRonda y no en Card a propósito: son el juicio de UNA
    // práctica concreta, con su fecha. Eso es lo que permite saber si la marca
    // es anterior o posterior a la última edición de la tarjeta (11.3) y, por
    // tanto, cerrar el reporte por derivación en vez de con un botón.
    public bool PreguntaConProblema { get; set; }
    public bool MetaforaConProblema { get; set; }

    // Opcional: en qué consiste el problema. Corto a propósito (500): es una
    // anotación al vuelo, no un informe.
    public string? Observacion { get; set; }

    // CUÁNDO se marcó. No sirve CreatedAt: esa es la fecha en que se ARMÓ la
    // ronda (las filas nacen pendientes, D-32), que puede ser días anterior a
    // la marca. Sin este campo, una tarjeta editada entre ambos momentos daría
    // un reporte 'ya atendido' que nunca se llega a ver. Null = nunca marcada.
    public DateTime? MarcadaEn { get; set; }

    public DateTime CreatedAt { get; set; }
}
