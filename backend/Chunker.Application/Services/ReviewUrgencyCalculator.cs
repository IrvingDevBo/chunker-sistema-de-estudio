using Chunker.Application.Interfaces;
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
///
/// B4/B5 (design D9): el criterio es POR TARJETA, sobre una proyección liviana
/// (<see cref="CardUrgencyInput"/>), no sobre la entidad Card con navegaciones.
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
    /// CRITERIO VIGENTE (B4, spec subject-study-overview): POR TARJETA. Cada tarjeta se
    /// compara con SU propio umbral (30% de su intervalo, piso de 1 día); el grupo es
    /// vencido si ALGUNA tarjeta supera su umbral o si hay señal de ilusión. Así una
    /// tarjeta de intervalo chico atrasada ya no queda tapada por otra de intervalo grande.
    /// </summary>
    public const double FraccionAtrasoUrgente = 0.30;

    /// <summary>Piso: por debajo de 1 día de atraso nada es urgente (y cubre el intervalo 0 de las nuevas).</summary>
    public const int PisoAtrasoDias = 1;

    /// <summary>
    /// Urgencia del grupo. Orden de decisión (el primero que aplica gana):
    /// 1. Dominado → Optional. POR QUÉ PISA AL ATRASO: si ya lo dominás, repasarlo
    ///    hoy es un costo sin beneficio; el atraso ya no debe presionarte.
    /// 2. Señal de ilusión (alguna tarjeta) o alguna tarjeta con atraso ≥ SU umbral → Overdue.
    /// 3. Resto → OnTime.
    /// </summary>
    /// <param name="cards">Tarjetas del grupo (proyección liviana), vencidas o no.</param>
    /// <param name="temasDominados">Ids de temas dominados (señal de dominio, Fase 6).</param>
    /// <param name="tarjetasConIlusion">Ids de tarjetas con señal anti-ilusión (D-41).</param>
    /// <param name="referencia">Fin del día pedido en UTC; el atraso se mide contra esta fecha.</param>
    public static SuggestionUrgency Calculate(
        IReadOnlyCollection<CardUrgencyInput> cards,
        ISet<Guid> temasDominados,
        ISet<Guid> tarjetasConIlusion,
        DateTime referencia)
    {
        if (cards.Count == 0)
            throw new ArgumentException("Un grupo de repaso no puede estar vacío.", nameof(cards));

        // Dominado solo si TODO el grupo pertenece a temas dominados. Hoy el grupo
        // es un tema, así que equivale a "el tema está dominado".
        var dominado = cards.All(c => temasDominados.Contains(c.TopicId));
        if (dominado) return SuggestionUrgency.Optional;

        var hayIlusion = cards.Any(c => tarjetasConIlusion.Contains(c.CardId));
        var algunaUrgente = cards.Any(c => EsUrgente(c, referencia));

        return (hayIlusion || algunaUrgente) ? SuggestionUrgency.Overdue : SuggestionUrgency.OnTime;
    }

    /// <summary>Una tarjeta es urgente si su atraso (en días enteros) alcanza SU propio umbral.</summary>
    private static bool EsUrgente(CardUrgencyInput c, DateTime referencia)
    {
        var umbral = Math.Max(PisoAtrasoDias, (int)Math.Round(c.Interval * FraccionAtrasoUrgente));
        var atraso = (int)Math.Floor((referencia - c.NextReview).TotalDays);
        return atraso >= umbral;
    }

    /// <summary>
    /// Atraso del grupo en días enteros = el de la tarjeta más atrasada (solo para el TEXTO del motivo).
    /// POR QUÉ FLOOR Y NO REDONDEO: un repaso con 2,9 días de atraso aún no cumple 3 días completos.
    /// </summary>
    public static int DiasDeAtraso(IReadOnlyCollection<CardUrgencyInput> cards, DateTime referencia)
        => cards.Max(c => (int)Math.Floor((referencia - c.NextReview).TotalDays));
}
