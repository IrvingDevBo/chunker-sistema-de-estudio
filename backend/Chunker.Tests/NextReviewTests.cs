using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Change flujos-diarios-completos, tarea 5.5 (spec review-session, D7): <c>GET /api/reviews/next</c> dice cuándo
/// vence el próximo repaso y cuántas tarjetas APROBADAS vencen ese mismo día local. Sin agenda futura, 204.
/// </summary>
public class NextReviewTests
{
    private static readonly DateTime Base = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    // Mediodía LOCAL de dentro de n días, como instante UTC (así el día local es el esperado en cualquier zona).
    private static DateTime MediodiaLocalEn(int dias) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.Today.AddDays(dias).AddHours(12), TimeZoneInfo.Local);

    [Fact]
    public async Task Devuelve_El_Dia_Mas_Cercano_Y_Cuantas_Vencen_Ese_Dia()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarAsync(fabrica,
            aprobadas: Enumerable.Repeat(MediodiaLocalEn(2), 5).Concat(Enumerable.Repeat(MediodiaLocalEn(3), 2)).ToArray(),
            sinAprobar: new[] { MediodiaLocalEn(1) }); // una en práctica, más cercana: NO cuenta
        var cliente = fabrica.CreateClient();

        var r = await cliente.GetAsync("/api/reviews/next");

        r.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
        Assert.Equal(5, json.RootElement.GetProperty("count").GetInt32());
        var fecha = json.RootElement.GetProperty("date").GetDateTime().ToLocalTime().Date;
        Assert.Equal(DateTime.Today.AddDays(2), fecha);
    }

    [Fact]
    public async Task Sin_Aprobadas_Con_Agenda_Futura_Da_204()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarAsync(fabrica, aprobadas: Array.Empty<DateTime>(), sinAprobar: new[] { MediodiaLocalEn(2) });
        var cliente = fabrica.CreateClient();

        var r = await cliente.GetAsync("/api/reviews/next");

        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);
    }

    [Fact]
    public async Task Las_Vencidas_De_Hoy_No_Son_El_Proximo_Repaso()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarAsync(fabrica, aprobadas: new[] { Base }, sinAprobar: Array.Empty<DateTime>()); // ya vencida

        var r = await fabrica.CreateClient().GetAsync("/api/reviews/next");

        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);
    }

    private static async Task SembrarAsync(ChunkerWebApplicationFactory fabrica, DateTime[] aprobadas, DateTime[] sinAprobar)
    {
        await fabrica.SeedAsync(db =>
        {
            var materia = Guid.NewGuid();
            var tema = Guid.NewGuid();
            var nota = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Base });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = Base });
            db.Notes.Add(new Note { Id = nota, TopicId = tema, Title = "[TEST] Nota", Body = "x", CreatedAt = Base });
            void Agregar(DateTime proximo, bool aprobada)
            {
                var id = Guid.NewGuid();
                var agenda = Sm2Scheduler.CreateInitial(id);
                agenda.NextReview = proximo;
                db.Cards.Add(new Card
                {
                    Id = id, NoteId = nota, Question = "¿P?", Answer = "R", CreatedAt = Base,
                    ApprovedAt = aprobada ? Base : null, Schedule = agenda,
                });
            }
            foreach (var d in aprobadas) Agregar(d, true);
            foreach (var d in sinAprobar) Agregar(d, false);
            return Task.CompletedTask;
        });
    }
}
