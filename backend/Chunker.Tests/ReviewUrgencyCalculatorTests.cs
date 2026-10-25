using Chunker.Application.Interfaces;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de la PIEZA REUTILIZABLE de urgencia de repaso. Tarea 10.2 (B4, spec subject-study-overview):
/// el criterio pasa a ser POR TARJETA sobre una proyección liviana (<see cref="CardUrgencyInput"/>):
/// cada tarjeta se compara con SU propio umbral (30% de su intervalo, piso de 1 día) y el grupo es
/// vencido si ALGUNA supera su umbral o hay ilusión. Dominado sigue pisando al atraso.
///
/// Fecha fija y sin zona horaria: la referencia es un DateTime UTC literal, así el resultado es
/// determinista en cualquier máquina.
/// </summary>
public class ReviewUrgencyCalculatorTests
{
    private static readonly DateTime Referencia = new(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Tema = Guid.NewGuid();

    private static CardUrgencyInput Input(int intervalo, DateTime proximoRepaso, Guid? tema = null, Guid? card = null) =>
        new(card ?? Guid.NewGuid(), tema ?? Tema, Guid.NewGuid(), proximoRepaso, intervalo);

    [Fact]
    public void Atraso_igual_o_mayor_al_umbral_proporcional_es_vencido()
    {
        // Intervalo 10 → umbral = round(10 × 0.30) = 3 días. Atraso exactamente 3 → vencido.
        var c = Input(intervalo: 10, proximoRepaso: Referencia.AddDays(-3));
        Assert.Equal(SuggestionUrgency.Overdue,
            ReviewUrgencyCalculator.Calculate(new[] { c }, new HashSet<Guid>(), new HashSet<Guid>(), Referencia));
    }

    [Fact]
    public void Atraso_por_debajo_del_umbral_proporcional_no_es_urgente()
    {
        var c = Input(intervalo: 10, proximoRepaso: Referencia.AddDays(-2));
        Assert.Equal(SuggestionUrgency.OnTime,
            ReviewUrgencyCalculator.Calculate(new[] { c }, new HashSet<Guid>(), new HashSet<Guid>(), Referencia));
    }

    [Fact]
    public void Piso_de_un_dia_para_intervalos_chicos()
    {
        var sinAtraso = Input(intervalo: 1, proximoRepaso: Referencia);
        var conUnDia = Input(intervalo: 1, proximoRepaso: Referencia.AddDays(-1));

        Assert.Equal(SuggestionUrgency.OnTime,
            ReviewUrgencyCalculator.Calculate(new[] { sinAtraso }, new HashSet<Guid>(), new HashSet<Guid>(), Referencia));
        Assert.Equal(SuggestionUrgency.Overdue,
            ReviewUrgencyCalculator.Calculate(new[] { conUnDia }, new HashSet<Guid>(), new HashSet<Guid>(), Referencia));
    }

    [Fact]
    public void Tema_dominado_no_cuenta_como_urgente_aunque_tenga_atraso()
    {
        var c = Input(intervalo: 10, proximoRepaso: Referencia.AddDays(-5));
        var dominados = new HashSet<Guid> { Tema };
        Assert.Equal(SuggestionUrgency.Optional,
            ReviewUrgencyCalculator.Calculate(new[] { c }, dominados, new HashSet<Guid>(), Referencia));
    }

    [Fact]
    public void Senal_de_ilusion_marca_urgente_aunque_no_haya_atraso()
    {
        var c = Input(intervalo: 30, proximoRepaso: Referencia.AddDays(-1));
        var conIlusion = new HashSet<Guid> { c.CardId };
        Assert.Equal(SuggestionUrgency.Overdue,
            ReviewUrgencyCalculator.Calculate(new[] { c }, new HashSet<Guid>(), conIlusion, Referencia));
    }

    // ---------- Criterio POR TARJETA (B4): la de intervalo chico ya no queda tapada ----------

    [Fact]
    public void Una_tarjeta_de_intervalo_chico_atrasada_marca_el_grupo_aunque_otra_grande_no_llegue()
    {
        // Intervalo 2 con 1 día de atraso (umbral 1 → urgente) junto a otra de intervalo 60 sin atraso.
        var chica = Input(intervalo: 2, proximoRepaso: Referencia.AddDays(-1));
        var grande = Input(intervalo: 60, proximoRepaso: Referencia.AddDays(-1));

        Assert.Equal(SuggestionUrgency.Overdue,
            ReviewUrgencyCalculator.Calculate(new[] { chica, grande }, new HashSet<Guid>(), new HashSet<Guid>(), Referencia));
    }

    [Fact]
    public void Una_tarjeta_de_intervalo_grande_con_atraso_chico_queda_a_tiempo()
    {
        // Intervalo 60 con 5 días de atraso → umbral 18, no llega → a tiempo.
        var c = Input(intervalo: 60, proximoRepaso: Referencia.AddDays(-5));
        Assert.Equal(SuggestionUrgency.OnTime,
            ReviewUrgencyCalculator.Calculate(new[] { c }, new HashSet<Guid>(), new HashSet<Guid>(), Referencia));
    }
}
