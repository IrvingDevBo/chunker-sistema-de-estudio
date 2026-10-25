using System.Diagnostics;
using System.Net.Http.Json;
using Chunker.Domain.Entities;
using Xunit;
using Xunit.Abstractions;

namespace Chunker.Tests;

/// <summary>
/// Tareas 10.1/10.4 (B5): medición informal del tiempo de <c>GET /api/subjects</c> sobre la base
/// aislada con datos [TEST] voluminosos, para anotar la cifra en el design. No es un test de
/// comportamiento (no asume un umbral que dependa de la máquina): solo imprime el tiempo y verifica
/// que la respuesta llega bien. El objetivo es dejar constancia de que la consulta liviana
/// (ListUrgencyInputsAsync, design D9) no empeora el tablero.
/// </summary>
public class SubjectsTimingSmokeTests
{
    private readonly ITestOutputHelper _output;
    public SubjectsTimingSmokeTests(ITestOutputHelper output) => _output = output;

    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Mide_GET_Subjects_Con_Datos_Voluminosos()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarVoluminosoAsync(fabrica, materias: 10, temasPorMateria: 10, tarjetasPorTema: 20);
        var cliente = fabrica.CreateClient();

        // Primera llamada (calienta EF/model) y luego la medida.
        await cliente.GetAsync("/api/subjects");
        var sw = Stopwatch.StartNew();
        var resp = await cliente.GetAsync("/api/subjects");
        sw.Stop();

        resp.EnsureSuccessStatusCode();
        _output.WriteLine($"GET /api/subjects con 10×10×20 = 2000 tarjetas: {sw.ElapsedMilliseconds} ms");
        Assert.True(sw.ElapsedMilliseconds >= 0);
    }

    private static async Task SembrarVoluminosoAsync(
        ChunkerWebApplicationFactory fabrica, int materias, int temasPorMateria, int tarjetasPorTema)
    {
        await fabrica.SeedAsync(db =>
        {
            for (var m = 0; m < materias; m++)
            {
                var materiaId = Guid.NewGuid();
                db.Subjects.Add(new Subject { Id = materiaId, Name = $"[TEST] Materia {m}", Type = SubjectType.Study, CreatedAt = Ahora });
                for (var t = 0; t < temasPorMateria; t++)
                {
                    var temaId = Guid.NewGuid();
                    db.Topics.Add(new Topic { Id = temaId, SubjectId = materiaId, Name = $"[TEST] Tema {m}-{t}", CreatedAt = Ahora });
                    var notaId = Guid.NewGuid();
                    db.Notes.Add(new Note { Id = notaId, TopicId = temaId, Title = $"[TEST] Nota {m}-{t}", Body = "x", CreatedAt = Ahora });
                    for (var c = 0; c < tarjetasPorTema; c++)
                    {
                        var cardId = Guid.NewGuid();
                        db.Cards.Add(new Card
                        {
                            Id = cardId, NoteId = notaId, Question = "P", Answer = "R", CreatedAt = Ahora, ApprovedAt = Ahora,
                            Schedule = new ReviewSchedule { Id = Guid.NewGuid(), CardId = cardId, Interval = 10, EaseFactor = 2.5, Repetitions = 2, NextReview = Ahora.AddDays(-3) },
                        });
                    }
                }
            }
            return Task.CompletedTask;
        });
    }
}
