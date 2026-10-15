using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de la PIEZA REUTILIZABLE de urgencia de repaso (tarea 1.2, ROJO).
///
/// CONTRATO ASUMIDO (la pieza aún no existe; se extrae en 1.3 desde
/// <see cref="SuggestionService"/>):
///
/// <c>ReviewUrgencyCalculator.Calculate(tarjetasVencidas, temasDominados,
/// tarjetasConIlusion, referencia) → SuggestionUrgency</c>
///
/// Entradas:
/// - <c>tarjetasVencidas</c>: las tarjetas de UN grupo (un tema hoy; una materia
///   cuando se colapse por materia) con su agenda (<c>Schedule.Interval</c>,
///   <c>Schedule.NextReview</c>) y su tema (<c>Note.Topic.Id</c>).
/// - <c>temasDominados</c>: ids de temas dominados (señal de dominio, Fase 6).
/// - <c>tarjetasConIlusion</c>: ids de tarjetas con señal anti-ilusión (D-41).
/// - <c>referencia</c>: fin del día pedido en UTC (mismo criterio que hoy usa
///   <c>SuggestionService</c>); el atraso de una tarjeta es
///   <c>floor(referencia - NextReview)</c> en días.
///
/// Salida (decisión, sin efectos secundarios, sin BD):
/// - Tema dominado → <see cref="SuggestionUrgency.Optional"/> (PISA al atraso).
/// - Ilusión en alguna tarjeta, o atraso del grupo ≥ umbral →
///   <see cref="SuggestionUrgency.Overdue"/>.
/// - Resto → <see cref="SuggestionUrgency.OnTime"/>.
/// - Umbral = <c>max(1, round(intervalo × 0.30))</c> (piso de 1 día), con el
///   intervalo de la tarjeta de MAYOR intervalo del grupo.
/// - Atraso del grupo = el MÁXIMO atraso de sus tarjetas (el dato más atrasado
///   marca el grupo). Es la semántica que hoy usa <c>SuggestionService</c> por
///   tema; se conserva para no alterar el Puente.
///
/// Fecha fija y sin zona horaria: la referencia es un DateTime UTC literal, así el
/// resultado es determinista en cualquier máquina.
/// </summary>
public class ReviewUrgencyCalculatorTests
{
    private static readonly DateTime Referencia = new(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Atraso_igual_o_mayor_al_umbral_proporcional_es_vencido()
    {
        // Intervalo 10 → umbral = round(10 × 0.30) = 3 días.
        // Atraso exactamente 3 días (≥ umbral) → vencido.
        var tema = Tema();
        var tarjeta = Tarjeta(tema, intervalo: 10, proximoRepaso: Referencia.AddDays(-3));

        var urgencia = ReviewUrgencyCalculator.Calculate(
            new[] { tarjeta }, new HashSet<Guid>(), new HashSet<Guid>(), Referencia);

        Assert.Equal(SuggestionUrgency.Overdue, urgencia);
    }

    [Fact]
    public void Atraso_por_debajo_del_umbral_proporcional_no_es_urgente()
    {
        // Intervalo 10 → umbral 3 días. Atraso 2 días (< umbral) → a tiempo, no vencido.
        var tema = Tema();
        var tarjeta = Tarjeta(tema, intervalo: 10, proximoRepaso: Referencia.AddDays(-2));

        var urgencia = ReviewUrgencyCalculator.Calculate(
            new[] { tarjeta }, new HashSet<Guid>(), new HashSet<Guid>(), Referencia);

        Assert.Equal(SuggestionUrgency.OnTime, urgencia);
    }

    [Fact]
    public void Piso_de_un_dia_para_intervalos_chicos()
    {
        // Intervalo 1 → 30% redondea a 0, pero el piso fija el umbral en 1 día.
        // Atraso 0 días → a tiempo (nada es urgente por debajo del piso).
        // Atraso 1 día → vencido (cumple el piso).
        var tema = Tema();
        var sinAtraso = Tarjeta(tema, intervalo: 1, proximoRepaso: Referencia);
        var conUnDia = Tarjeta(tema, intervalo: 1, proximoRepaso: Referencia.AddDays(-1));

        var aTiempo = ReviewUrgencyCalculator.Calculate(
            new[] { sinAtraso }, new HashSet<Guid>(), new HashSet<Guid>(), Referencia);
        var vencido = ReviewUrgencyCalculator.Calculate(
            new[] { conUnDia }, new HashSet<Guid>(), new HashSet<Guid>(), Referencia);

        Assert.Equal(SuggestionUrgency.OnTime, aTiempo);
        Assert.Equal(SuggestionUrgency.Overdue, vencido);
    }

    [Fact]
    public void Tema_dominado_no_cuenta_como_urgente_aunque_tenga_atraso()
    {
        // Atraso 5 días sobre intervalo 10 (sería vencido), pero el tema está dominado
        // → opcional. El dominio PISA al atraso.
        var tema = Tema();
        var tarjeta = Tarjeta(tema, intervalo: 10, proximoRepaso: Referencia.AddDays(-5));
        var dominados = new HashSet<Guid> { tema.Id };

        var urgencia = ReviewUrgencyCalculator.Calculate(
            new[] { tarjeta }, dominados, new HashSet<Guid>(), Referencia);

        Assert.Equal(SuggestionUrgency.Optional, urgencia);
    }

    [Fact]
    public void Senal_de_ilusion_marca_urgente_aunque_no_haya_atraso()
    {
        // Intervalo 30 → umbral 9 días. Atraso 1 día (muy por debajo del umbral),
        // pero la tarjeta tiene señal de ilusión → vencido.
        var tema = Tema();
        var tarjeta = Tarjeta(tema, intervalo: 30, proximoRepaso: Referencia.AddDays(-1));
        var conIlusion = new HashSet<Guid> { tarjeta.Id };

        var urgencia = ReviewUrgencyCalculator.Calculate(
            new[] { tarjeta }, new HashSet<Guid>(), conIlusion, Referencia);

        Assert.Equal(SuggestionUrgency.Overdue, urgencia);
    }

    // ------------------------------ ayudas ------------------------------

    private static Topic Tema()
    {
        var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", Type = SubjectType.Study };
        return new Topic
        {
            Id = Guid.NewGuid(),
            Name = "[TEST] Tema",
            SubjectId = materia.Id,
            Subject = materia,
        };
    }

    /// <summary>Tarjeta con nota→tema (la urgencia agrupa por tema desde ahí) y agenda SM-2.</summary>
    private static Card Tarjeta(Topic tema, int intervalo, DateTime proximoRepaso)
    {
        var nota = new Note
        {
            Id = Guid.NewGuid(),
            Title = "[TEST] Nota",
            TopicId = tema.Id,
            Topic = tema,
        };

        return new Card
        {
            Id = Guid.NewGuid(),
            NoteId = nota.Id,
            Note = nota,
            Question = "[TEST] Pregunta",
            Answer = "[TEST] Respuesta",
            Schedule = new ReviewSchedule
            {
                Id = Guid.NewGuid(),
                Interval = intervalo,
                NextReview = proximoRepaso,
            },
        };
    }
}
