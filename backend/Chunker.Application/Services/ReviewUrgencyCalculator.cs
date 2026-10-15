using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

/// <summary>
/// Decide la urgencia de repaso de UN GRUPO de tarjetas. El grupo es un TEMA; la materia
/// no es un grupo de cálculo: toma el PEOR caso de la urgencia de sus temas (ver
/// SubjectService). Función pura: no toca BD,
/// no lee el reloj (recibe la referencia) y no sabe nada de DTOs ni de la UI.
///
/// POR QUÉ EXISTE COMO PIEZA APARTE: "urgente" tiene que significar lo mismo en el
/// Puente (sugerencias por tema) y en el hub (datos por materia). Si cada uno tuviera
/// su propio cálculo, con el tiempo divergirían y el planificador vería dos verdades.
/// Una sola definición, invocada desde los dos lados.
/// </summary>
public static class ReviewUrgencyCalculator
{
    /// <summary>
    /// Cuánto atraso, EN PROPORCIÓN al intervalo previsto, convierte un repaso
    /// en urgente.
    ///
    /// POR QUÉ PROPORCIONAL Y NO UN UMBRAL FIJO DE DÍAS: el intervalo que
    /// calcula SM-2 ya es una predicción de cuándo tu recuerdo baja al nivel
    /// objetivo. Llegar 1 día tarde a una tarjeta de intervalo 2 días es un
    /// desvío enorme; llegar 1 día tarde a una de 60 no es nada. Un umbral fijo
    /// trataría ambos casos igual — justo lo que el espaciado existe para
    /// evitar. Además el olvido es gradual: no hay un día en que la memoria se
    /// rompa de golpe.
    ///
    /// CRITERIO VIGENTE: POR GRUPO (ver spec subject-study-overview). El atraso es el
    /// de la tarjeta más atrasada del grupo y el umbral el del intervalo mayor. La
    /// versión por tarjeta del razonamiento de arriba queda como limitación conocida
    /// (una tarjeta de intervalo chico atrasada no marca el grupo si otra de intervalo
    /// grande no llega a su umbral). Cambiarla afecta el Puente: requiere negociarlo
    /// en CONTRATO-PUENTE.md.
    /// </summary>
    public const double FraccionAtrasoUrgente = 0.30;

    /// <summary>Piso: por debajo de 1 día de atraso nada es urgente (y cubre el intervalo 0 de las nuevas).</summary>
    public const int PisoAtrasoDias = 1;

    /// <summary>
    /// Urgencia del grupo. Orden de decisión (el primero que aplica gana):
    /// 1. Dominado → Optional. POR QUÉ PISA AL ATRASO: si ya lo dominás, repasarlo
    ///    hoy es un costo sin beneficio; el atraso ya no debe presionarte.
    /// 2. Señal de ilusión (alguna tarjeta) o atraso ≥ umbral → Overdue. POR QUÉ LA
    ///    ILUSIÓN CUENTA AUNQUE NO HAYA ATRASO: 3 "fácil" seguidos pueden ser
    ///    ilusión de competencia (LHTL ficha 6); el sistema debe pedirte repaso igual.
    /// 3. Resto → OnTime.
    /// </summary>
    /// <param name="tarjetasVencidas">Tarjetas del grupo, con su agenda y su tema (Note.Topic).</param>
    /// <param name="temasDominados">Ids de temas dominados (señal de dominio, Fase 6).</param>
    /// <param name="tarjetasConIlusion">Ids de tarjetas con señal anti-ilusión (D-41).</param>
    /// <param name="referencia">Fin del día pedido en UTC; el atraso se mide contra esta fecha.</param>
    public static SuggestionUrgency Calculate(
        IReadOnlyCollection<Card> tarjetasVencidas,
        ISet<Guid> temasDominados,
        ISet<Guid> tarjetasConIlusion,
        DateTime referencia)
    {
        if (tarjetasVencidas.Count == 0)
            throw new ArgumentException("Un grupo de repaso no puede estar vacío.", nameof(tarjetasVencidas));

        // Dominado solo si TODO el grupo pertenece a temas dominados. Hoy el grupo
        // es un tema, así que equivale a "el tema está dominado".
        var dominado = tarjetasVencidas.All(c => temasDominados.Contains(c.Note!.Topic!.Id));
        if (dominado) return SuggestionUrgency.Optional;

        var hayIlusion = tarjetasVencidas.Any(c => tarjetasConIlusion.Contains(c.Id));

        // Umbral del grupo = el del intervalo más largo, con piso de 1 día.
        // Mismo criterio que SuggestionService tenía antes de la extracción.
        var intervaloTipico = tarjetasVencidas.Max(c => c.Schedule!.Interval);
        var umbral = Math.Max(PisoAtrasoDias, (int)Math.Round(intervaloTipico * FraccionAtrasoUrgente));

        var vencido = hayIlusion || DiasDeAtraso(tarjetasVencidas, referencia) >= umbral;
        return vencido ? SuggestionUrgency.Overdue : SuggestionUrgency.OnTime;
    }

    /// <summary>
    /// Atraso del grupo en días enteros = el de la tarjeta más atrasada.
    /// POR QUÉ FLOOR Y NO REDONDEO: un repaso con 2,9 días de atraso aún no
    /// cumple 3 días completos; contar días enteros evita urgencias "fantasma"
    /// por fracciones de día.
    /// </summary>
    public static int DiasDeAtraso(IReadOnlyCollection<Card> tarjetas, DateTime referencia)
        => tarjetas.Max(c => (int)Math.Floor((referencia - c.Schedule!.NextReview).TotalDays));
}
