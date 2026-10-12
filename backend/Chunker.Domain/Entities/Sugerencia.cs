namespace Chunker.Domain.Entities;

/// <summary>
/// Qué clase de sugerencia es (Fase 10). NO se persiste en ningún lado: solo
/// viaja como texto en el JSON del puente. Es un enum de dominio para que el
/// cálculo sea type-safe por dentro, no una tabla.
/// </summary>
public enum TipoSugerencia
{
    /// <summary>Tarjetas de la cola SM-2 que vencen, agrupadas por tema.</summary>
    Repaso,

    /// <summary>Tema marcado como difícil (hard-start): conviene atacarlo temprano.</summary>
    TemaDificil,

    /// <summary>Cabos sueltos abiertos de una tarea (Fase 8.3).</summary>
    Pendiente,

    /// <summary>Tarea de trabajo con tiempo estimado que aún no se ha consumido.</summary>
    EstimadoSinConsumir,
}

/// <summary>
/// Cuánto apremia una sugerencia. Define el orden en que el planificador la
/// presenta, no una obligación.
/// </summary>
public enum UrgenciaSugerencia
{
    /// <summary>El atraso ya es significativo para el intervalo de esa tarjeta.</summary>
    Vencido,

    /// <summary>Toca justo el día pedido: hacerlo mantiene la agenda al día.</summary>
    ATiempo,

    /// <summary>Se puede saltar sin costo real (dominado, o estimación sin consumir).</summary>
    Opcional,
}

/// <summary>
/// Traducción de los enums al vocabulario del CONTRATO del puente.
///
/// POR QUÉ existe: el contrato con el planificador fija los valores en
/// camelCase (`repaso`, `temaDificil`, `aTiempo`), no en el PascalCase de C#.
/// Convertir aquí — en un solo sitio — evita que el nombre del enum se filtre
/// al JSON por accidente y que renombrar un enum rompa al otro proyecto en
/// silencio: si mañana `TemaDificil` se llamara distinto, el contrato seguiría
/// diciendo `temaDificil` hasta que alguien decida cambiarlo a propósito.
/// </summary>
public static class NombresContrato
{
    public static string Nombre(this TipoSugerencia tipo) => tipo switch
    {
        TipoSugerencia.Repaso => "repaso",
        TipoSugerencia.TemaDificil => "temaDificil",
        TipoSugerencia.Pendiente => "pendiente",
        TipoSugerencia.EstimadoSinConsumir => "estimadoSinConsumir",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo)),
    };

    public static string Nombre(this UrgenciaSugerencia urgencia) => urgencia switch
    {
        UrgenciaSugerencia.Vencido => "vencido",
        UrgenciaSugerencia.ATiempo => "aTiempo",
        UrgenciaSugerencia.Opcional => "opcional",
        _ => throw new ArgumentOutOfRangeException(nameof(urgencia)),
    };
}
