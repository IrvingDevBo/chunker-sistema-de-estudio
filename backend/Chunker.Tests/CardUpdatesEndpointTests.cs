using System.Net;
using System.Net.Http.Json;
using Chunker.Application.DTOs.Import;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 5.3 (spec card-update-import, "Vista previa y guardado todo o nada"): <c>preview</c> no escribe;
/// <c>apply</c> con un error responde 400 sin escribir; <c>apply</c> válido aplica todo. La tarjeta
/// actualizada conserva su aprobación y su agenda; la nueva nace en práctica.
/// </summary>
public class CardUpdatesEndpointTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly Guid CardId = Guid.Parse("abc12345-0000-0000-0000-000000000000");
    private static readonly DateTime ProximoRepaso = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Preview_No_Escribe_Nada()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var notaId = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var req = new CardUpdateRequestDto(
            "Pregunta nueva\n---\nRespuesta nueva",
            new CardUpdateContextDto("note", NoteId: notaId));
        var resp = await cliente.PostAsJsonAsync("/api/card-updates/preview", req);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var preview = (await resp.Content.ReadFromJsonAsync<CardUpdatePreviewDto>())!;
        Assert.Equal(1, preview.Creates);
        // No se creó ninguna tarjeta: sigue habiendo solo la sembrada.
        Assert.Equal(1, await ContarTarjetasAsync(fabrica));
    }

    [Fact]
    public async Task Apply_Con_Error_Responde_400_Y_No_Escribe()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var notaId = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        // Una válida y una con marcador desconocido: el error bloquea todo el lote.
        var req = new CardUpdateRequestDto(
            "Buena\n---\nRespuesta\n===\n^ffffffff\nMala\n---\nR",
            new CardUpdateContextDto("note", NoteId: notaId));
        var resp = await cliente.PostAsJsonAsync("/api/card-updates/apply", req);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Equal(1, await ContarTarjetasAsync(fabrica)); // nada creado
    }

    [Fact]
    public async Task Apply_Valido_Actualiza_Conservando_Aprobacion_Y_Agenda_Y_Crea_En_Practica()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var notaId = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var req = new CardUpdateRequestDto(
            "^abc12345\nPregunta corregida\n---\nRespuesta corregida\n===\nTarjeta nueva\n---\nSu respuesta",
            new CardUpdateContextDto("note", NoteId: notaId));
        var resp = await cliente.PostAsJsonAsync("/api/card-updates/apply", req);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var preview = (await resp.Content.ReadFromJsonAsync<CardUpdatePreviewDto>())!;
        Assert.Equal(1, preview.Updates);
        Assert.Equal(1, preview.Creates);

        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        var actualizada = await db.Cards.Include(c => c.Schedule).FirstAsync(c => c.Id == CardId);
        Assert.Equal("Pregunta corregida", actualizada.Question);
        Assert.NotNull(actualizada.ApprovedAt); // conserva su aprobación
        Assert.Equal(ProximoRepaso, actualizada.Schedule!.NextReview); // conserva su agenda

        var nueva = await db.Cards.Include(c => c.Schedule).FirstAsync(c => c.Id != CardId);
        Assert.Null(nueva.ApprovedAt); // nace en práctica
        Assert.NotNull(nueva.Schedule); // con agenda inicial
        Assert.Equal(notaId, nueva.NoteId);
    }

    private static async Task<int> ContarTarjetasAsync(ChunkerWebApplicationFactory fabrica)
    {
        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        return await db.Cards.CountAsync();
    }

    private static async Task<Guid> SembrarAsync(ChunkerWebApplicationFactory fabrica)
    {
        var notaId = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var materia = Guid.NewGuid();
            var tema = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = Ahora });
            db.Notes.Add(new Note { Id = notaId, TopicId = tema, Title = "[TEST] Nota", Body = "x", CreatedAt = Ahora });
            db.Cards.Add(new Card
            {
                Id = CardId, NoteId = notaId, Question = "Vieja", Answer = "Vieja R",
                CreatedAt = Ahora, ApprovedAt = Ahora,
                Schedule = new ReviewSchedule { Id = Guid.NewGuid(), CardId = CardId, Interval = 30, EaseFactor = 2.5, Repetitions = 4, NextReview = ProximoRepaso },
            });
            return Task.CompletedTask;
        });
        return notaId;
    }
}
