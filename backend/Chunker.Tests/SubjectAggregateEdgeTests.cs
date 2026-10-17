using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Pasada de refuerzo del tester (modo B) sobre los agregados por materia (<see cref="SubjectRepository"/>)
/// y sobre el camino null/vacío de <see cref="CardRepository"/>. SQLite en memoria, momento FIJO.
/// </summary>
public class SubjectAggregateEdgeTests : IDisposable
{
    private static readonly DateTime Ahora = new(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc);

    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;

    public SubjectAggregateEdgeTests()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();
        _contexto = new ChunkerDbContext(new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(_conexion).Options);
        _contexto.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _contexto.Dispose();
        _conexion.Dispose();
    }

    [Fact]
    public async Task Tarjeta_Cuyo_Repaso_Vence_Exactamente_Ahora_Cuenta_Como_Vencida_Y_Un_Tick_Despues_No()
    {
        // Frontera: la cola usa NextReview <= ahora. El agregado debe usar el mismo criterio.
        var materia = Materia("[TEST] Frontera");
        var tema = Tema(materia.Id);
        AgregarTarjeta(tema, Ahora);                              // justo ahora → vencida
        AgregarTarjeta(tema, Ahora.AddTicks(1));                  // un tick después → no vencida
        await _contexto.SaveChangesAsync();

        var agregado = (await Repositorio().GetAggregatesAsync(Ahora)).Single(a => a.SubjectId == materia.Id);

        Assert.Equal(1, agregado.ReviewsDue);
        Assert.Equal(Ahora, agregado.NextReview);
    }

    [Fact]
    public async Task Materia_Solo_Con_Pomodoros_Sin_Tarjetas_Reporta_Cero_Repasos_Proximo_Nulo_Y_Actividad()
    {
        // Caso de borde: hay actividad pero ninguna agenda. El GROUP BY de agenda no la trae; el LEFT JOIN
        // en memoria debe igual devolverla con 0 / null / actividad.
        var materia = Materia("[TEST] Solo pomodoro");
        var tema = Tema(materia.Id);
        _contexto.PomodoroSessions.Add(Pomodoro(materia.Id, tema.Id, Ahora.AddHours(-2), completada: true));
        await _contexto.SaveChangesAsync();

        var agregado = (await Repositorio().GetAggregatesAsync(Ahora)).Single(a => a.SubjectId == materia.Id);

        Assert.Equal(0, agregado.ReviewsDue);
        Assert.Null(agregado.NextReview);
        Assert.Equal(Ahora.AddHours(-2), agregado.LastActivity);
    }

    [Fact]
    public async Task Ultima_Actividad_Es_El_Maximo_Aunque_Se_Inserte_En_Otro_Orden()
    {
        // Se insertan primero el más reciente y después el viejo: el máximo no depende del orden de inserción.
        var materia = Materia("[TEST] Orden");
        var tema = Tema(materia.Id);
        _contexto.PomodoroSessions.Add(Pomodoro(materia.Id, tema.Id, Ahora.AddHours(-1), completada: false));
        _contexto.PomodoroSessions.Add(Pomodoro(materia.Id, tema.Id, Ahora.AddDays(-4), completada: true));
        _contexto.PomodoroSessions.Add(Pomodoro(materia.Id, tema.Id, Ahora.AddDays(-2), completada: true));
        await _contexto.SaveChangesAsync();

        var agregado = (await Repositorio().GetAggregatesAsync(Ahora)).Single(a => a.SubjectId == materia.Id);

        Assert.Equal(Ahora.AddHours(-1), agregado.LastActivity);
    }

    [Fact]
    public async Task Repasos_Y_Actividad_De_Otra_Materia_No_Se_Mezclan()
    {
        var a = Materia("[TEST] A");
        var b = Materia("[TEST] B");
        var temaA = Tema(a.Id);
        var temaB = Tema(b.Id);
        AgregarTarjeta(temaA, Ahora.AddDays(-1));
        _contexto.PomodoroSessions.Add(Pomodoro(a.Id, temaA.Id, Ahora.AddHours(-1), completada: true));
        await _contexto.SaveChangesAsync();

        var agregados = (await Repositorio().GetAggregatesAsync(Ahora)).ToDictionary(x => x.SubjectId);

        Assert.Equal(1, agregados[a.Id].ReviewsDue);
        Assert.NotNull(agregados[a.Id].LastActivity);
        Assert.Equal(0, agregados[b.Id].ReviewsDue);
        Assert.Null(agregados[b.Id].LastActivity);
        Assert.Null(agregados[b.Id].NextReview);
    }

    [Fact]
    public async Task Cola_Sin_Filtro_Con_Lista_Nula_Y_Vacia_Devuelve_Lo_Mismo()
    {
        // D4: null y lista vacía son el MISMO camino (sin WHERE extra). Se compara el conjunto de tarjetas.
        var materia = Materia("[TEST] Equivalencia");
        var tema = Tema(materia.Id);
        AgregarTarjeta(tema, Ahora.AddDays(-1));
        AgregarTarjeta(tema, Ahora.AddDays(-2));
        AgregarTarjeta(tema, Ahora.AddDays(5));
        await _contexto.SaveChangesAsync();
        var repo = new CardRepository(_contexto);

        var conNulo = await repo.ListDueAsync(Ahora, null);
        var conVacia = await repo.ListDueAsync(Ahora, new List<Guid>());
        var conteoNulo = await repo.CountDueAsync(Ahora, null);
        var conteoVacio = await repo.CountDueAsync(Ahora, new List<Guid>());

        Assert.Equal(2, conNulo.Count);
        Assert.Equal(conNulo.Select(c => c.Id).ToHashSet(), conVacia.Select(c => c.Id).ToHashSet());
        Assert.Equal(2, conteoNulo);
        Assert.Equal(conteoNulo, conteoVacio);
    }

    // ------------------------------ ayudas ------------------------------

    private ISubjectRepository Repositorio() => new SubjectRepository(_contexto);

    private Subject Materia(string nombre)
    {
        var materia = new Subject { Id = Guid.NewGuid(), Name = nombre, Type = SubjectType.Study, CreatedAt = Ahora };
        _contexto.Subjects.Add(materia);
        return materia;
    }

    private Topic Tema(Guid subjectId)
    {
        var tema = new Topic { Id = Guid.NewGuid(), SubjectId = subjectId, Name = "[TEST] Tema", CreatedAt = Ahora };
        _contexto.Topics.Add(tema);
        return tema;
    }

    /// <summary>Tarjeta con agenda: Card → Note → Topic (la materia sale del tema).</summary>
    private void AgregarTarjeta(Topic tema, DateTime proximoRepaso)
    {
        var nota = new Note { Id = Guid.NewGuid(), TopicId = tema.Id, Title = "[TEST] Nota", Body = "[TEST] cuerpo", CreatedAt = Ahora };
        // Material de repaso: aprobado (change separar-practica-y-repaso-espaciado).
        var tarjeta = new Card { Id = Guid.NewGuid(), NoteId = nota.Id, Question = "[TEST] p", Answer = "[TEST] r", CreatedAt = Ahora, ApprovedAt = Ahora };
        _contexto.Notes.Add(nota);
        _contexto.Cards.Add(tarjeta);
        _contexto.ReviewSchedules.Add(new ReviewSchedule { Id = Guid.NewGuid(), CardId = tarjeta.Id, Interval = 10, NextReview = proximoRepaso });
    }

    private static PomodoroSession Pomodoro(Guid subjectId, Guid topicId, DateTime inicio, bool completada) => new()
    {
        Id = Guid.NewGuid(),
        SubjectId = subjectId,
        TopicId = topicId,
        StartedAt = inicio,
        CompletedAt = completada ? inicio.AddMinutes(25) : null,
    };
}
