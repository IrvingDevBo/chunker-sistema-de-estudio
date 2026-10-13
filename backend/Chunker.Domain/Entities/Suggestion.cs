namespace Chunker.Domain.Entities;

/// <summary>
/// Qué clase de sugerencia es (Fase 10). NO se persiste en ningún lado: solo
/// viaja como texto en el JSON del puente. Es un enum de dominio para que el
/// cálculo sea type-safe por dentro, no una tabla.
/// </summary>
public enum SuggestionType
{
    /// <summary>Tarjetas de la cola SM-2 que vencen, agrupadas por tema.</summary>
    Review,

    /// <summary>Tema marcado como difícil (hard-start): conviene atacarlo temprano.</summary>
    HardTopic,

    /// <summary>Cabos sueltos abiertos de una tarea (Fase 8.3).</summary>
    ActionItem,

    /// <summary>Tarea de trabajo con tiempo estimado que aún no se ha consumido.</summary>
    UnusedEstimate,
}

/// <summary>
/// Cuánto apremia una sugerencia. Define el orden en que el planificador la
/// presenta, no una obligación.
/// </summary>
public enum SuggestionUrgency
{
    /// <summary>El atraso ya es significativo para el intervalo de esa tarjeta.</summary>
    Overdue,

    /// <summary>Toca justo el día pedido: hacerlo mantiene la agenda al día.</summary>
    OnTime,

    /// <summary>Se puede saltar sin costo real (dominado, o estimación sin consumir).</summary>
    Optional,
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
public static class ContractNames
{
    public static string Name(this SuggestionType tipo) => tipo switch
    {
        SuggestionType.Review => "repaso",
        SuggestionType.HardTopic => "temaDificil",
        SuggestionType.ActionItem => "pendiente",
        SuggestionType.UnusedEstimate => "estimadoSinConsumir",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo)),
    };

    public static string Name(this SuggestionUrgency urgencia) => urgencia switch
    {
        SuggestionUrgency.Overdue => "vencido",
        SuggestionUrgency.OnTime => "aTiempo",
        SuggestionUrgency.Optional => "opcional",
        _ => throw new ArgumentOutOfRangeException(nameof(urgencia)),
    };
}
