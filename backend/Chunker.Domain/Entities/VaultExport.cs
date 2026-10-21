using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Registro de un envío de Chunker al vault de Obsidian (puente al vault, Fase 1). Es la
/// entidad de rastreo del envío, análoga a <see cref="CalendarEvent"/> del puente de Google.
///
/// CONCEPTO: entidad de rastreo POLIMÓRFICA. La llave lógica es (<see cref="SourceKind"/>,
/// <see cref="SourceId"/>) y NO hay FK a Note: hoy solo existe la clase <c>recalled-chunk</c>/
/// <c>reference</c> (ambas nacen de Note), pero las fases siguientes (transcript, worklog) nacen
/// de otras entidades. Una sola tabla con un discriminador de texto evita tres tablas gemelas.
///
/// POR QUÉ EXISTE: sin esta fila, reexportar volvería a escribir el mismo archivo sin saber si
/// cambió algo. El <see cref="ExportHash"/> guardado es lo que hace el envío IDEMPOTENTE: si el
/// hash actual de la nota coincide, no se reescribe; si no, se reescribe con el MISMO
/// <see cref="OriginId"/>. Además da el estado de la nota (nunca exportada / al día / con cambios).
///
/// Es un DETALLE DE SINCRONIZACIÓN, no conocimiento: no viaja al .md ni se muestra como logro.
/// Exportar no suma a rachas ni a estadísticas (regla de la Fase 1).
/// </summary>
public class VaultExport : Entity
{
    /// <summary>Clase del artefacto: <c>recalled-chunk</c> o <c>reference</c>. Valor congelado por el contrato.</summary>
    public string SourceKind { get; set; } = string.Empty;

    /// <summary>Guid de la fuente (en Fase 1, el <c>Note.Id</c>). Es el guid que va dentro del <see cref="OriginId"/>.</summary>
    public Guid SourceId { get; set; }

    /// <summary>
    /// Identidad estable del artefacto en el vault: <c>chunker-&lt;SourceId&gt;</c>. No cambia
    /// entre reenvíos, aunque cambie el título o el contenido.
    /// </summary>
    public string OriginId { get; set; } = string.Empty;

    /// <summary>
    /// Hash SHA-256 de TODO lo emitido en el último envío. Se compara con el hash actual para
    /// decidir si hay que reescribir y para derivar el estado de exportación de la nota.
    /// </summary>
    public string ExportHash { get; set; } = string.Empty;

    /// <summary>
    /// Nombre del último archivo escrito. Sirve para quitar el archivo anterior cuando el título
    /// cambia (el nombre deriva del título), y así dejar un solo archivo por <see cref="OriginId"/>.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>Momento del último envío; es la fecha que muestra el estado "exportada y al día".</summary>
    public DateTime ExportedAt { get; set; }
}
