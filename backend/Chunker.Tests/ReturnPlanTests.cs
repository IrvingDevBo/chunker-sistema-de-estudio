using Chunker.Application.Interfaces;
using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 11.3 (spec subject-pause): <see cref="ReturnPlan"/> ordena por riesgo (atraso/intervalo), toma
/// <c>20 − repasadas hoy</c>, "continuar" entrega las siguientes en el mismo orden, y el regreso termina
/// el día en que las vencidas caben en el tope.
/// </summary>
public class ReturnPlanTests
{
    private static readonly DateTime Ref = new(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc);

    private static CardUrgencyInput Card(int intervalo, int atrasoDias) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Ref.AddDays(-atrasoDias), intervalo);

    [Fact]
    public void Cabe_En_El_Tope_Cuando_Hay_20_O_Menos()
    {
        Assert.True(ReturnPlan.FitsInCap(20));
        Assert.True(ReturnPlan.FitsInCap(8));
        Assert.False(ReturnPlan.FitsInCap(21));
    }

    [Fact]
    public void Summarize_Reparte_55_En_3_Dias()
    {
        var (days, perDay) = ReturnPlan.Summarize(55);
        Assert.Equal(3, days); // ceil(55/20)
        Assert.Equal(20, perDay);
    }

    [Fact]
    public void Summarize_En_El_Borde_Del_Tope()
    {
        // Tarea 12.1 (caso borde): exactamente 20 vencidas caben en UN día; 21 ya necesitan dos; 0 no arma plan.
        Assert.Equal(0, ReturnPlan.Summarize(0).Days);
        Assert.Equal(1, ReturnPlan.Summarize(20).Days);
        Assert.Equal(2, ReturnPlan.Summarize(21).Days);
    }

    [Fact]
    public void Ordena_Por_Atraso_Relativo_Al_Intervalo()
    {
        // Riesgo = atraso/intervalo. La de intervalo 2 con 2 días (riesgo 1,0) va antes que la de
        // intervalo 60 con 6 días (riesgo 0,1), aunque esta tenga más días absolutos.
        var chicaMuyAtrasada = Card(intervalo: 2, atrasoDias: 2);
        var grandePocoAtrasada = Card(intervalo: 60, atrasoDias: 6);

        var orden = ReturnPlan.OrderByRisk(new[] { grandePocoAtrasada, chicaMuyAtrasada }, Ref);

        Assert.Equal(chicaMuyAtrasada.CardId, orden[0].CardId);
    }

    [Fact]
    public void TakeForToday_Toma_20_Menos_Las_Repasadas_Hoy()
    {
        var vencidas = Enumerable.Range(0, 55).Select(_ => Card(10, 5)).ToList();
        var ordenadas = ReturnPlan.OrderByRisk(vencidas, Ref);

        Assert.Equal(20, ReturnPlan.TakeForToday(ordenadas, reviewedToday: 0).Count);
        Assert.Equal(15, ReturnPlan.TakeForToday(ordenadas, reviewedToday: 5).Count);
        Assert.Empty(ReturnPlan.TakeForToday(ordenadas, reviewedToday: 20));
    }

    [Fact]
    public void Continuar_Entrega_Las_Siguientes_En_El_Mismo_Orden()
    {
        var vencidas = Enumerable.Range(0, 55).Select(_ => Card(10, 5)).ToList();
        var ordenadas = ReturnPlan.OrderByRisk(vencidas, Ref);

        var hoy = ReturnPlan.TakeForToday(ordenadas, reviewedToday: 0);
        var siguientes = ReturnPlan.TakeForToday(ordenadas, reviewedToday: 0, continueReturn: true);

        // Las siguientes son las de después del tope, sin solaparse con las de hoy.
        Assert.Equal(ordenadas.Skip(20).Take(20).Select(c => c.CardId), siguientes.Select(c => c.CardId));
        Assert.Empty(hoy.Select(c => c.CardId).Intersect(siguientes.Select(c => c.CardId)));
    }
}
