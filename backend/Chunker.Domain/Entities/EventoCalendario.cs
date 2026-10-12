using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Mapeo 1:1 entre una tarjeta que vence y el evento que Chunker creó en el
/// calendario "Chunker" de Google (Fase 9).
///
/// POR QUÉ EXISTE: sin esta tabla, cada sincronización volvería a crear los
/// mismos eventos (duplicados sin fin). Guardar el <see cref="GoogleEventId"/>
/// es lo que hace el envío IDEMPOTENTE: al sincronizar de nuevo, Chunker sabe
/// qué evento ya existe, cuál hay que mover porque su repaso cambió de fecha, y
/// cuál sobra porque la tarjeta salió de la ventana.
///
/// Es un DETALLE DE SINCRONIZACIÓN, no conocimiento: no viaja al .md de
/// Obsidian ni se muestra en la Biblioteca. Si algún día se desconecta Google,
/// estas filas se pueden borrar sin perder nada del sistema de estudio.
///
/// Cascada con <see cref="Card"/>: el mapeo pertenece a la tarjeta. ⚠️ Efecto
/// conocido: si se borra una tarjeta, su fila desaparece y el evento queda
/// huérfano en Google hasta que se limpie a mano (documentado como limitación;
/// por eso el evento lleva el id de la tarjeta en sus propiedades extendidas,
/// para poder barrer huérfanos en el futuro sin adivinar).
/// </summary>
public class EventoCalendario : Entity
{
    public Guid CardId { get; set; }
    public Card? Card { get; set; }

    /// <summary>Id que Google asignó al evento; la llave para actualizarlo o borrarlo.</summary>
    public string GoogleEventId { get; set; } = string.Empty;

    /// <summary>
    /// Día en que está puesto el evento hoy. Se compara con el ProximoRepaso
    /// actual para decidir si hay que MOVERLO (y no tocar nada si coincide).
    /// </summary>
    public DateOnly FechaObjetivo { get; set; }

    public DateTime ActualizadoAt { get; set; }
}
