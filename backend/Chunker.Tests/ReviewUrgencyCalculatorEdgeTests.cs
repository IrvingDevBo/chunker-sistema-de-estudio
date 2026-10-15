using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Pasada de refuerzo del tester (modo B) sobre <see cref="ReviewUrgencyCalculator"/>: casos borde
/// que los tests del coder no cubren. Función pura, sin BD ni HTTP.
///
/// Incluye un test que documenta la limitación conocida del criterio POR GRUPO
/// (<see cref="Limitacion_Por_Grupo_Una_Tarjeta_Chica_Atrasada_No_Marca_El_Grupo_Si_La_Grande_No_Llega_Al_Umbral"/>):
/// el atraso es el máximo del grupo y el umbral es el del intervalo mayor. Así lo decidió Irving
/// (opción por grupo); el criterio por tarjeta queda para negociarse con el Puente.
/// </summary>
public class ReviewUrgencyCalculatorEdgeTests
{
    private static readonly DateTime Referencia = new(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc);
    private static readonly ISet<Guid> SinDominio = new HashSet<Guid>();
    private static readonly ISet<Guid> SinIlusion = new HashSet<Guid>();

    [Fact]
    public void Intervalo_Cero_Sin_Atraso_Es_A_Tiempo()
    {
        // Tarjeta nueva (intervalo 0) vencida exactamente hoy: atraso 0 < piso 1 → OnTime.
        var tema = Tema();
        var tarjeta = Tarjeta(tema, intervalo: 0, proximoRepaso: Referencia);

        var urgencia = ReviewUrgencyCalculator.Calculate(new[] { tarjeta }, SinDominio, SinIlusion, Referencia);

        Assert.Equal(SuggestionUrgency.OnTime, urgencia);
    }

    [Fact]
    public void Intervalo_Cero_Con_Un_Dia_De_Atraso_Es_Vencido_Por_El_Piso()
    {
        // Intervalo 0 → umbral = max(1, round(0)) = 1. Un día de atraso lo alcanza.
        var tema = Tema();
        var tarjeta = Tarjeta(tema, intervalo: 0, proximoRepaso: Referencia.AddDays(-1));

        var urgencia = ReviewUrgencyCalculator.Calculate(new[] { tarjeta }, SinDominio, SinIlusion, Referencia);

        Assert.Equal(SuggestionUrgency.Overdue, urgencia);
    }

    [Fact]
    public void Grupo_Vacio_Lanza_ArgumentException()
    {
        // Un grupo vacío no tiene urgencia que decidir: el contrato lo rechaza explícitamente.
        Assert.Throws<ArgumentException>(() =>
            ReviewUrgencyCalculator.Calculate(Array.Empty<Card>(), SinDominio, SinIlusion, Referencia));
    }

    [Fact]
    public void Grupo_Todo_Dominado_Es_Opcional_Aunque_Tenga_Senal_De_Ilusion()
    {
        // El dominio PISA a la ilusión (el orden de decisión es 1. dominado, 2. ilusión).
        var tema = Tema();
        var tarjeta = Tarjeta(tema, intervalo: 10, proximoRepaso: Referencia.AddDays(-5));
        var dominados = new HashSet<Guid> { tema.Id };
        var conIlusion = new HashSet<Guid> { tarjeta.Id };

        var urgencia = ReviewUrgencyCalculator.Calculate(new[] { tarjeta }, dominados, conIlusion, Referencia);

        Assert.Equal(SuggestionUrgency.Optional, urgencia);
    }

    [Fact]
    public void Grupo_Con_Un_Tema_Dominado_Y_Otro_No_No_Es_Opcional()
    {
        // "Dominado solo si TODO el grupo lo está": con un tema no dominado, el grupo no es opcional.
        var temaDominado = Tema();
        var temaNoDominado = Tema();
        var a = Tarjeta(temaDominado, intervalo: 10, proximoRepaso: Referencia.AddDays(-5));
        var b = Tarjeta(temaNoDominado, intervalo: 10, proximoRepaso: Referencia.AddDays(-5));
        var dominados = new HashSet<Guid> { temaDominado.Id };

        var urgencia = ReviewUrgencyCalculator.Calculate(new[] { a, b }, dominados, SinIlusion, Referencia);

        Assert.NotEqual(SuggestionUrgency.Optional, urgencia);
        Assert.Equal(SuggestionUrgency.Overdue, urgencia); // 5 días sobre intervalo 10 → vencido
    }

    [Fact]
    public void Ilusion_En_Una_Sola_Tarjeta_Del_Grupo_Marca_Vencido_Aunque_Las_Demas_Esten_A_Tiempo()
    {
        var tema = Tema();
        var sinIlusion = Tarjeta(tema, intervalo: 30, proximoRepaso: Referencia);
        var conIlusion = Tarjeta(tema, intervalo: 30, proximoRepaso: Referencia);
        var ilusion = new HashSet<Guid> { conIlusion.Id };

        var urgencia = ReviewUrgencyCalculator.Calculate(new[] { sinIlusion, conIlusion }, SinDominio, ilusion, Referencia);

        Assert.Equal(SuggestionUrgency.Overdue, urgencia);
    }

    [Fact]
    public void El_Atraso_Del_Grupo_Es_El_Maximo_De_Sus_Tarjetas()
    {
        // Intervalo 10 para ambas → umbral 3. Máximo atraso = 2 (una tarjeta con 0, otra con 2): a tiempo.
        // Subiendo el máximo a 3 (la otra tarjeta sigue en 0): vencido.
        var tema = Tema();
        var aTiempo = Tarjeta(tema, intervalo: 10, proximoRepaso: Referencia);
        var dosDias = Tarjeta(tema, intervalo: 10, proximoRepaso: Referencia.AddDays(-2));
        var tresDias = Tarjeta(tema, intervalo: 10, proximoRepaso: Referencia.AddDays(-3));

        Assert.Equal(SuggestionUrgency.OnTime,
            ReviewUrgencyCalculator.Calculate(new[] { aTiempo, dosDias }, SinDominio, SinIlusion, Referencia));
        Assert.Equal(SuggestionUrgency.Overdue,
            ReviewUrgencyCalculator.Calculate(new[] { aTiempo, tresDias }, SinDominio, SinIlusion, Referencia));
    }

    [Fact]
    public void El_Umbral_Del_Grupo_Sale_Del_Intervalo_Mas_Largo()
    {
        // Intervalos 60 y 2. Umbral del grupo = round(60 × 0.30) = 18 (no el de la de intervalo 2).
        // Atraso máximo 17 → a tiempo; atraso 18 → vencido.
        var tema = Tema();
        var grande = Tarjeta(tema, intervalo: 60, proximoRepaso: Referencia.AddDays(-17));
        var chica = Tarjeta(tema, intervalo: 2, proximoRepaso: Referencia);
        var grande18 = Tarjeta(tema, intervalo: 60, proximoRepaso: Referencia.AddDays(-18));

        Assert.Equal(SuggestionUrgency.OnTime,
            ReviewUrgencyCalculator.Calculate(new[] { grande, chica }, SinDominio, SinIlusion, Referencia));
        Assert.Equal(SuggestionUrgency.Overdue,
            ReviewUrgencyCalculator.Calculate(new[] { grande18, chica }, SinDominio, SinIlusion, Referencia));
    }

    [Theory]
    [InlineData(1, 0, SuggestionUrgency.OnTime)]   // round(0.3)=0 → piso 1: atraso 0 no alcanza
    [InlineData(1, 1, SuggestionUrgency.Overdue)]  // piso 1: un día sí
    [InlineData(2, 0, SuggestionUrgency.OnTime)]   // round(0.6)=1
    [InlineData(2, 1, SuggestionUrgency.Overdue)]
    [InlineData(5, 1, SuggestionUrgency.OnTime)]   // round(1.5)=2 (redondeo bancario de .NET): 1 no alcanza
    [InlineData(5, 2, SuggestionUrgency.Overdue)]  // y 2 sí
    [InlineData(15, 4, SuggestionUrgency.Overdue)] // round(4.5)=4 (banker's): 4 alcanza
    [InlineData(15, 3, SuggestionUrgency.OnTime)]
    public void Umbral_Proporcional_Con_Piso_Y_Redondeo(int intervalo, int atrasoDias, SuggestionUrgency esperada)
    {
        var tema = Tema();
        var tarjeta = Tarjeta(tema, intervalo: intervalo, proximoRepaso: Referencia.AddDays(-atrasoDias));

        var urgencia = ReviewUrgencyCalculator.Calculate(new[] { tarjeta }, SinDominio, SinIlusion, Referencia);

        Assert.Equal(esperada, urgencia);
    }

    [Fact]
    public void Atraso_Fraccionario_Se_Trunca_A_Dias_Enteros()
    {
        // 2,9 días de atraso son 2 días completos: no alcanzan el umbral de 3 (intervalo 10).
        var tema = Tema();
        var tarjeta = Tarjeta(tema, intervalo: 10, proximoRepaso: Referencia.AddDays(-2.9));

        var dias = ReviewUrgencyCalculator.DiasDeAtraso(new[] { tarjeta }, Referencia);
        var urgencia = ReviewUrgencyCalculator.Calculate(new[] { tarjeta }, SinDominio, SinIlusion, Referencia);

        Assert.Equal(2, dias);
        Assert.Equal(SuggestionUrgency.OnTime, urgencia);
    }

    /// <summary>
    /// ROJO DECLARADO (discrepancia spec ↔ implementación, NO se corrige en producción).
    /// Limitación conocida del criterio por grupo (spec <c>subject-study-overview</c>, escenario
    /// "Tarjeta de intervalo chico atrasada dentro de un grupo con intervalo grande"): tarjeta de
    /// intervalo 2 con 2 días de atraso (su umbral = 1) y tarjeta de intervalo 60 con 5 días (umbral
    /// del grupo = 18). Atraso del grupo 5 &lt; 18 → OnTime. Se documenta, no se corrige en este change.
    /// </summary>
    [Fact]
    public void Limitacion_Por_Grupo_Una_Tarjeta_Chica_Atrasada_No_Marca_El_Grupo_Si_La_Grande_No_Llega_Al_Umbral()
    {
        var tema = Tema();
        var chicaAtrasada = Tarjeta(tema, intervalo: 2, proximoRepaso: Referencia.AddDays(-2));
        var grandeLevemente = Tarjeta(tema, intervalo: 60, proximoRepaso: Referencia.AddDays(-5));

        var urgencia = ReviewUrgencyCalculator.Calculate(
            new[] { chicaAtrasada, grandeLevemente }, SinDominio, SinIlusion, Referencia);

        Assert.Equal(SuggestionUrgency.OnTime, urgencia);
    }

    // ------------------------------ ayudas ------------------------------

    private static Topic Tema()
    {
        var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", Type = SubjectType.Study };
        return new Topic { Id = Guid.NewGuid(), Name = "[TEST] Tema", SubjectId = materia.Id, Subject = materia };
    }

    private static Card Tarjeta(Topic tema, int intervalo, DateTime proximoRepaso)
    {
        var nota = new Note { Id = Guid.NewGuid(), Title = "[TEST] Nota", TopicId = tema.Id, Topic = tema };
        return new Card
        {
            Id = Guid.NewGuid(),
            NoteId = nota.Id,
            Note = nota,
            Question = "[TEST] Pregunta",
            Answer = "[TEST] Respuesta",
            Schedule = new ReviewSchedule { Id = Guid.NewGuid(), Interval = intervalo, NextReview = proximoRepaso },
        };
    }
}
