using Chunker.Application.DTOs.Cards;
using Chunker.Application.Services;
using Chunker.Application.Validators;
using Chunker.Domain.Entities;
using Chunker.Tests.Fakes;

namespace Chunker.Tests;

/// <summary>
/// Spec study-phases, requisito "La aprobación es un estado de la tarjeta": toda
/// tarjeta recién creada nace EN PRÁCTICA (<c>ApprovedAt</c> nulo), por las tres
/// vías de alta —tarjeta suelta, lote pegado e importación de curso—.
///
/// POR QUÉ las tres vías: el estado vive en la tarjeta justamente para que una
/// tarjeta nueva nunca entre a la retención sin pasar por la práctica; si una sola
/// vía sellara la aprobación al crear, el gate manual se rompería por ahí.
/// </summary>
public class TarjetaNaceEnPracticaTests
{
    // ---------- Tarjeta suelta y lote: CardService ----------

    private static CardService ServicioDeTarjetas(
        FakeCardRepositoryParaSugerencias cards, FakeNoteRepository notes, FakeRepository<Topic> topics) => new(
            cards: cards,
            notes: notes,
            study: new FakeStudyRepositoryParaSugerencias(),
            topics: topics,
            subjects: new FakeRepository<Subject>(),
            schedules: new FakeRepository<ReviewSchedule>(),
            logs: new FakeRepository<ReviewLog>(),
            unitOfWork: new FakeUnitOfWork(),
            createValidator: new CreateCardValidator(),
            updateValidator: new UpdateCardValidator(),
            reviewValidator: new ReviewRequestValidator(),
            loteValidator: new CreateCardLoteValidator());

    [Fact]
    public async Task CreateAsync_Nace_En_Practica()
    {
        var notes = new FakeNoteRepository();
        var nota = new Note { Id = Guid.NewGuid(), TopicId = Guid.NewGuid(), Title = "[TEST] Nota", Body = "x", CreatedAt = DateTime.UtcNow };
        await notes.AddAsync(nota);
        var cards = new FakeCardRepositoryParaSugerencias();

        var dto = await ServicioDeTarjetas(cards, notes, new FakeRepository<Topic>())
            .CreateAsync(nota.Id, new CreateCardDto("¿q?", "r"));

        Assert.Null(dto.ApprovedAt);
        Assert.Null(cards.Items.Single().ApprovedAt);
    }

    [Fact]
    public async Task CreateLoteAsync_Nace_En_Practica()
    {
        var topics = new FakeRepository<Topic>();
        var tema = new Topic { Id = Guid.NewGuid(), SubjectId = Guid.NewGuid(), Name = "[TEST] Tema", CreatedAt = DateTime.UtcNow };
        await topics.AddAsync(tema);
        var cards = new FakeCardRepositoryParaSugerencias();

        await ServicioDeTarjetas(cards, new FakeNoteRepository(), topics)
            .CreateLoteAsync(tema.Id, new CreateCardBatchDto("[TEST] Banco", new()
            {
                new CardBatchItemDto("¿q1?", "r1"),
                new CardBatchItemDto("¿q2?", "r2"),
            }));

        Assert.Equal(2, cards.Items.Count);
        Assert.All(cards.Items, c => Assert.Null(c.ApprovedAt));
    }

    // ---------- Importación de curso: CourseImportService ----------

    [Fact]
    public async Task Importacion_Todas_Las_Tarjetas_Nacen_En_Practica()
    {
        var subjects = new FakeRepository<Subject>();
        var topics = new FakeRepository<Topic>();
        var notes = new FakeRepository<Note>();
        var cards = new FakeRepository<Card>();
        var schedules = new FakeRepository<ReviewSchedule>();
        var servicio = new CourseImportService(subjects, topics, notes, cards, schedules, new FakeUnitOfWork());

        var fecha = DateTime.UtcNow.Date.AddDays(-3).ToString("yyyy-MM-dd");
        var md =
            "---\n" +
            "materia: [TEST] Biología\n" +
            "tipo: Estudio\n" +
            $"fecha-estudio: {fecha}\n" +
            "---\n" +
            "## Tema: Célula\n" +
            "### Nota: La membrana\n" +
            "Cuerpo.\n" +
            "#flashcards\n" +
            "¿Qué hace? :: Controla\n" +
            "¿De qué? :: Lípidos\n";

        await servicio.ImportCourseAsync(md);

        Assert.Equal(2, cards.Items.Count);
        Assert.All(cards.Items, c => Assert.Null(c.ApprovedAt));
    }
}
