using Chunker.Application.DTOs.Study;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Tests.Fakes;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CARACTERIZACIÓN de la urgencia de repaso POR TEMA que hoy produce
/// <see cref="SuggestionService"/>. Documentan lo que el código hace HOY, no lo
/// que "debería" hacer: nacen en verde y sirven de red de seguridad para el
/// refactor del grupo 1 (extraer la urgencia a una pieza reutilizable). Si el
/// refactor cambia alguno de estos valores, el refactor está mal, no el test.
///
/// Fecha fija (15-oct-2026) para que la decisión de "vencida" sea determinista.
/// Las fechas de repaso se calculan RESTANDO días a la referencia que la propia
/// lógica usa (fin del día local), así el resultado no depende de la zona horaria
/// de la máquina donde corre el test.
/// </summary>
public class UrgenciaRepasoPorTemaCaracterizacionTests
{
    private static readonly DateOnly Fecha = new(2026, 10, 15);

    /// <summary>
    /// Escenario conocido con cuatro temas, cada uno con UNA tarjeta, para cubrir
    /// los cuatro caminos de la decisión de urgencia:
    ///
    /// - Vencida: atraso 5 días ≥ umbral 3 (30% de un intervalo 10, redondeado) → "vencido".
    /// - OnTime: atraso 2 días &lt; umbral 3 → "aTiempo".
    /// - Dominada: atraso 5 días (sería vencida), pero el tema está dominado →
    ///   "opcional" y descartable. Muestra que el dominio PISA al atraso.
    /// - Con ilusión: atraso 1 día &lt; umbral 9 (30% de un intervalo 30), pero sus
    ///   últimas 3 calificaciones son "facil" → "vencido" por señal anti-ilusión.
    /// </summary>
    [Fact]
    public async Task Urgencia_Por_Tema_Conserva_Vencida_OnTime_Dominada_E_Ilusion()
    {
        var referencia = EvidenceServiceReferencia();

        var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", Type = SubjectType.Study };
        var temaVencido = Tema("[TEST] Tema vencido", materia);
        var temaAtiempo = Tema("[TEST] Tema a tiempo", materia);
        var temaDominado = Tema("[TEST] Tema dominado", materia);
        var temaIlusion = Tema("[TEST] Tema con ilusión", materia);

        var tarjetaVencida = Tarjeta(temaVencido, intervalo: 10, proximoRepaso: referencia.AddDays(-5));
        var tarjetaAtiempo = Tarjeta(temaAtiempo, intervalo: 10, proximoRepaso: referencia.AddDays(-2));
        var tarjetaDominada = Tarjeta(temaDominado, intervalo: 10, proximoRepaso: referencia.AddDays(-5));
        var tarjetaIlusion = Tarjeta(temaIlusion, intervalo: 30, proximoRepaso: referencia.AddDays(-1));

        var cards = new FakeCardRepositoryParaSugerencias();
        cards.Items.AddRange(new[] { tarjetaVencida, tarjetaAtiempo, tarjetaDominada, tarjetaIlusion });

        var study = new FakeStudyRepositoryParaSugerencias();
        study.CalificacionesRecientes[tarjetaIlusion.Id] = new List<string> { "facil", "facil", "facil" };

        var estudio = new FakeStudyServiceParaSugerencias();
        estudio.Dominados.Add(new MasteredTopicDto(temaDominado.Id, temaDominado.Name, materia.Name, 1, 1.0));

        var servicio = new SuggestionService(
            cards, study, estudio, new FakeBridgeRepositoryParaSugerencias(), new FakeReviewSpeedServiceParaSugerencias());

        var resultado = await servicio.GetAsync(Fecha);

        // Solo nos interesan los candidatos de repaso (un ítem por tema).
        var repasos = resultado.Items
            .Where(i => i.Type == "repaso")
            .ToDictionary(i => i.TopicId!.Value);

        Assert.Equal(4, repasos.Count);

        Assert.Equal("vencido", repasos[temaVencido.Id].Urgency);
        Assert.False(repasos[temaVencido.Id].Dismissible);

        Assert.Equal("aTiempo", repasos[temaAtiempo.Id].Urgency);
        Assert.False(repasos[temaAtiempo.Id].Dismissible);

        Assert.Equal("opcional", repasos[temaDominado.Id].Urgency);
        Assert.True(repasos[temaDominado.Id].Dismissible);

        Assert.Equal("vencido", repasos[temaIlusion.Id].Urgency);
        Assert.False(repasos[temaIlusion.Id].Dismissible);
    }

    // ------------------------------ ayudas ------------------------------

    /// <summary>
    /// La referencia que usa SuggestionService: el fin del día local pedido, en UTC.
    /// Se reusa la misma función de producción para que el test y el código coincidan
    /// en cualquier zona horaria.
    /// </summary>
    private static DateTime EvidenceServiceReferencia()
    {
        var (_, toUtc) = EvidenceService.LocalDayUtcRange(Fecha);
        return toUtc;
    }

    private static Topic Tema(string nombre, Subject materia) => new()
    {
        Id = Guid.NewGuid(),
        Name = nombre,
        SubjectId = materia.Id,
        Subject = materia,
    };

    /// <summary>
    /// Tarjeta con su nota→tema→materia (la sugerencia agrupa por tema desde ahí)
    /// y su agenda SM-2 con el intervalo y el próximo repaso pedidos.
    /// </summary>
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
