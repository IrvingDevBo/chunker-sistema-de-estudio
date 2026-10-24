using System.Text.Json;
using System.Text.RegularExpressions;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Spec date-display (change polish-ui-and-ux, design D2): los instantes que se leen
/// de la base vuelven con <c>DateTimeKind.Utc</c>, y por eso la API los serializa con
/// la marca <c>Z</c>.
///
/// POR QUÉ: SQLite no guarda la zona. Sin la marca, EF devolvía <c>Unspecified</c>,
/// el JSON salía sin <c>Z</c> y el navegador interpretaba "00:30" como hora LOCAL:
/// una nota creada de noche aparecía con la fecha del día siguiente.
/// </summary>
public class UtcDateTimeKindTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly DbContextOptions<ChunkerDbContext> _opciones;
    private static readonly DateTime Instante = new(2026, 10, 24, 0, 30, 0, DateTimeKind.Utc);

    public UtcDateTimeKindTests()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();
        _opciones = new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(_conexion).Options;
        using var contexto = new ChunkerDbContext(_opciones);
        contexto.Database.EnsureCreated();
    }

    public void Dispose() => _conexion.Dispose();

    [Fact]
    public async Task Entidad_Leida_De_La_Base_Trae_Kind_Utc_En_DateTime_Y_DateTime_Nullable()
    {
        var cardId = Guid.NewGuid();
        await using (var escritura = new ChunkerDbContext(_opciones))
        {
            var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", CreatedAt = Instante };
            var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Tema", CreatedAt = Instante };
            var nota = new Note { Id = Guid.NewGuid(), TopicId = tema.Id, Title = "[TEST] Nota", Body = "x", CreatedAt = Instante };
            escritura.AddRange(materia, tema, nota,
                new Card { Id = cardId, NoteId = nota.Id, Question = "[TEST] q", Answer = "[TEST] a", CreatedAt = Instante, ApprovedAt = Instante });
            await escritura.SaveChangesAsync();
        }

        // Contexto NUEVO: el change tracker no devuelve la instancia en memoria,
        // así que lo que se mide es lo que materializa EF desde SQLite.
        await using var lectura = new ChunkerDbContext(_opciones);
        var card = await lectura.Cards.SingleAsync(c => c.Id == cardId);

        Assert.Equal(DateTimeKind.Utc, card.CreatedAt.Kind);
        Assert.Equal(DateTimeKind.Utc, card.ApprovedAt!.Value.Kind);
        Assert.Equal(Instante, card.CreatedAt);
    }
}

/// <summary>
/// Endpoint (spec date-display): el instante de creación de una nota llega con la marca
/// UTC explícita, y el puente con el planificador conserva su formato de fechas.
/// </summary>
public class UtcDateTimeJsonEndpointTests : IClassFixture<ChunkerWebApplicationFactory>
{
    private readonly ChunkerWebApplicationFactory _factory;

    public UtcDateTimeJsonEndpointTests(ChunkerWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Fecha_De_Creacion_De_Una_Nota_Se_Serializa_Con_Z()
    {
        var instante = new DateTime(2026, 10, 24, 0, 30, 0, DateTimeKind.Utc);
        var notaId = Guid.NewGuid();
        await _factory.SeedAsync(db =>
        {
            var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia fechas", CreatedAt = instante };
            var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Tema fechas", CreatedAt = instante };
            db.AddRange(materia, tema,
                new Note { Id = notaId, TopicId = tema.Id, Title = "[TEST] Nota nocturna", Body = "x", CreatedAt = instante });
            return Task.CompletedTask;
        });

        var json = await _factory.CreateClient().GetStringAsync($"/api/notes/{notaId}");
        var createdAt = JsonDocument.Parse(json).RootElement.GetProperty("createdAt").GetString();

        Assert.Equal("2026-10-24T00:30:00Z", createdAt);
    }

    /// <summary>
    /// CARACTERIZACIÓN (nace en verde): fija el formato ACTUAL de las fechas del puente
    /// (CONTRATO-PUENTE). Sus DTOs usan DateTimeOffset y DateOnly, no DateTime, así que
    /// el conversor de EF no debe alterarlas. Si este test se rompe, se rompió el contrato.
    /// </summary>
    [Fact]
    public async Task Puente_Conserva_El_Formato_De_Sus_Fechas()
    {
        var hoy = DateOnly.FromDateTime(DateTime.Now);
        var ayer = hoy.AddDays(-1).ToString("yyyy-MM-dd");
        var manana = hoy.AddDays(1).ToString("yyyy-MM-dd");

        var json = await _factory.CreateClient()
            .GetStringAsync($"/api/puente?evidenciaDe={ayer}&sugerenciasPara={manana}");
        var raiz = JsonDocument.Parse(json).RootElement;

        // generadoEn: DateTimeOffset con desplazamiento explícito (+hh:mm / -hh:mm), nunca "Z".
        Assert.Matches(
            new Regex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d+)?[+-]\d{2}:\d{2}$"),
            raiz.GetProperty("generadoEn").GetString()!);
        // fecha de cada mitad: DateOnly como AAAA-MM-DD, sin hora.
        Assert.Equal(ayer, raiz.GetProperty("evidencia").GetProperty("fecha").GetString());
        Assert.Equal(manana, raiz.GetProperty("sugerencias").GetProperty("fecha").GetString());
    }
}
