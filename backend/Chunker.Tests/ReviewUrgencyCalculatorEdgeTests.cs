using Chunker.Application.Interfaces;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Casos borde de <see cref="ReviewUrgencyCalculator"/>. Tarea 10.2 (B4): el criterio es POR TARJETA
/// sobre <see cref="CardUrgencyInput"/>; cada tarjeta se mide contra su propio umbral. Función pura.
/// </summary>
public class ReviewUrgencyCalculatorEdgeTests
{
    private static readonly DateTime Referencia = new(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc);
    private static readonly ISet<Guid> SinDominio = new HashSet<Guid>();
    private static readonly ISet<Guid> SinIlusion = new HashSet<Guid>();

    private static CardUrgencyInput Input(int intervalo, DateTime proximoRepaso, Guid? tema = null, Guid? card = null) =>
        new(card ?? Guid.NewGuid(), tema ?? Guid.NewGuid(), Guid.NewGuid(), proximoRepaso, intervalo);

    [Fact]
    public void Intervalo_Cero_Sin_Atraso_Es_A_Tiempo()
    {
        var c = Input(intervalo: 0, proximoRepaso: Referencia);
        Assert.Equal(SuggestionUrgency.OnTime,
            ReviewUrgencyCalculator.Calculate(new[] { c }, SinDominio, SinIlusion, Referencia));
    }

    [Fact]
    public void Intervalo_Cero_Con_Un_Dia_De_Atraso_Es_Vencido_Por_El_Piso()
    {
        var c = Input(intervalo: 0, proximoRepaso: Referencia.AddDays(-1));
        Assert.Equal(SuggestionUrgency.Overdue,
            ReviewUrgencyCalculator.Calculate(new[] { c }, SinDominio, SinIlusion, Referencia));
    }

    [Fact]
    public void Grupo_Vacio_Lanza_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            ReviewUrgencyCalculator.Calculate(Array.Empty<CardUrgencyInput>(), SinDominio, SinIlusion, Referencia));
    }

    [Fact]
    public void Grupo_Todo_Dominado_Es_Opcional_Aunque_Tenga_Senal_De_Ilusion()
    {
        var tema = Guid.NewGuid();
        var c = Input(intervalo: 10, proximoRepaso: Referencia.AddDays(-5), tema: tema);
        var dominados = new HashSet<Guid> { tema };
        var conIlusion = new HashSet<Guid> { c.CardId };
        Assert.Equal(SuggestionUrgency.Optional,
            ReviewUrgencyCalculator.Calculate(new[] { c }, dominados, conIlusion, Referencia));
    }

    [Fact]
    public void Grupo_Con_Un_Tema_Dominado_Y_Otro_No_No_Es_Opcional()
    {
        var temaDominado = Guid.NewGuid();
        var temaNoDominado = Guid.NewGuid();
        var a = Input(intervalo: 10, proximoRepaso: Referencia.AddDays(-5), tema: temaDominado);
        var b = Input(intervalo: 10, proximoRepaso: Referencia.AddDays(-5), tema: temaNoDominado);
        var dominados = new HashSet<Guid> { temaDominado };

        var urgencia = ReviewUrgencyCalculator.Calculate(new[] { a, b }, dominados, SinIlusion, Referencia);
        Assert.NotEqual(SuggestionUrgency.Optional, urgencia);
        Assert.Equal(SuggestionUrgency.Overdue, urgencia);
    }

    [Fact]
    public void Ilusion_En_Una_Sola_Tarjeta_Del_Grupo_Marca_Vencido_Aunque_Las_Demas_Esten_A_Tiempo()
    {
        var sinIlusion = Input(intervalo: 30, proximoRepaso: Referencia);
        var conIlusion = Input(intervalo: 30, proximoRepaso: Referencia);
        var ilusion = new HashSet<Guid> { conIlusion.CardId };

        Assert.Equal(SuggestionUrgency.Overdue,
            ReviewUrgencyCalculator.Calculate(new[] { sinIlusion, conIlusion }, SinDominio, ilusion, Referencia));
    }

    [Fact]
    public void Basta_Una_Tarjeta_Que_Supere_Su_Umbral_Para_Marcar_El_Grupo()
    {
        // Dos tarjetas de intervalo 10 (umbral 3 cada una). Con máximo atraso 2 → a tiempo; con 3 → vencido.
        var aTiempo = Input(intervalo: 10, proximoRepaso: Referencia);
        var dosDias = Input(intervalo: 10, proximoRepaso: Referencia.AddDays(-2));
        var tresDias = Input(intervalo: 10, proximoRepaso: Referencia.AddDays(-3));

        Assert.Equal(SuggestionUrgency.OnTime,
            ReviewUrgencyCalculator.Calculate(new[] { aTiempo, dosDias }, SinDominio, SinIlusion, Referencia));
        Assert.Equal(SuggestionUrgency.Overdue,
            ReviewUrgencyCalculator.Calculate(new[] { aTiempo, tresDias }, SinDominio, SinIlusion, Referencia));
    }

    [Theory]
    [InlineData(1, 0, SuggestionUrgency.OnTime)]
    [InlineData(1, 1, SuggestionUrgency.Overdue)]
    [InlineData(2, 0, SuggestionUrgency.OnTime)]
    [InlineData(2, 1, SuggestionUrgency.Overdue)]
    [InlineData(5, 1, SuggestionUrgency.OnTime)]
    [InlineData(5, 2, SuggestionUrgency.Overdue)]
    [InlineData(15, 4, SuggestionUrgency.Overdue)]
    [InlineData(15, 3, SuggestionUrgency.OnTime)]
    public void Umbral_Proporcional_Con_Piso_Y_Redondeo(int intervalo, int atrasoDias, SuggestionUrgency esperada)
    {
        var c = Input(intervalo: intervalo, proximoRepaso: Referencia.AddDays(-atrasoDias));
        Assert.Equal(esperada,
            ReviewUrgencyCalculator.Calculate(new[] { c }, SinDominio, SinIlusion, Referencia));
    }

    [Fact]
    public void Atraso_Fraccionario_Se_Trunca_A_Dias_Enteros()
    {
        var c = Input(intervalo: 10, proximoRepaso: Referencia.AddDays(-2.9));
        Assert.Equal(2, ReviewUrgencyCalculator.DiasDeAtraso(new[] { c }, Referencia));
        Assert.Equal(SuggestionUrgency.OnTime,
            ReviewUrgencyCalculator.Calculate(new[] { c }, SinDominio, SinIlusion, Referencia));
    }

    [Fact]
    public void Por_Tarjeta_La_Chica_Atrasada_Marca_El_Grupo_Aunque_La_Grande_No_Llegue()
    {
        // ANTES era una limitación conocida (criterio por grupo). Ahora (B4) el criterio por tarjeta la
        // corrige: intervalo 2 con 2 días de atraso (umbral 1 → urgente) marca el grupo, aunque la de
        // intervalo 60 con 5 días (umbral 18) no llegue.
        var chicaAtrasada = Input(intervalo: 2, proximoRepaso: Referencia.AddDays(-2));
        var grandeLevemente = Input(intervalo: 60, proximoRepaso: Referencia.AddDays(-5));

        Assert.Equal(SuggestionUrgency.Overdue,
            ReviewUrgencyCalculator.Calculate(new[] { chicaAtrasada, grandeLevemente }, SinDominio, SinIlusion, Referencia));
    }
}
