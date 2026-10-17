using System.Net;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chunker.Tests;

/// <summary>
/// Endpoints de aprobar y devolver a la práctica un tema (tarea 3.7). Test de
/// integración: recorre routing, [Authorize] (auth de prueba) y SQLite temporal.
/// Cubre el 404 en tema inexistente y el efecto real sobre Card.ApprovedAt.
/// </summary>
public class TopicApprovalEndpointTests : IClassFixture<ChunkerWebApplicationFactory>
{
    private readonly ChunkerWebApplicationFactory _factory;

    public TopicApprovalEndpointTests(ChunkerWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Approve_Tema_Inexistente_Devuelve_404()
    {
        var cliente = _factory.CreateClient();
        var resp = await cliente.PostAsync($"/api/topics/{Guid.NewGuid()}/approve", null);
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task ReturnToPractice_Tema_Inexistente_Devuelve_404()
    {
        var cliente = _factory.CreateClient();
        var resp = await cliente.PostAsync($"/api/topics/{Guid.NewGuid()}/return-to-practice", null);
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Approve_Sella_La_Tarjeta_En_Practica()
    {
        var temaId = Guid.NewGuid();
        var cardId = Guid.NewGuid();
        await _factory.SeedAsync(db =>
        {
            var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", CreatedAt = DateTime.UtcNow };
            var tema = new Topic { Id = temaId, SubjectId = materia.Id, Name = "[TEST] Tema", CreatedAt = DateTime.UtcNow };
            var nota = new Note { Id = Guid.NewGuid(), TopicId = temaId, Title = "[TEST] Nota", Body = "x", CreatedAt = DateTime.UtcNow };
            var card = new Card { Id = cardId, NoteId = nota.Id, Question = "[TEST] q", Answer = "[TEST] a", CreatedAt = DateTime.UtcNow, ApprovedAt = null };
            db.Subjects.Add(materia);
            db.Topics.Add(tema);
            db.Notes.Add(nota);
            db.Cards.Add(card);
            db.ReviewSchedules.Add(new ReviewSchedule { Id = Guid.NewGuid(), CardId = cardId, NextReview = DateTime.UtcNow.AddDays(-1) });
            return Task.CompletedTask;
        });

        var cliente = _factory.CreateClient();
        var resp = await cliente.PostAsync($"/api/topics/{temaId}/approve", null);
        Assert.Equal(HttpStatusCode.NoContent, resp.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db2 = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        var card2 = await db2.Cards.AsNoTracking().FirstAsync(c => c.Id == cardId);
        Assert.NotNull(card2.ApprovedAt);
    }
}
