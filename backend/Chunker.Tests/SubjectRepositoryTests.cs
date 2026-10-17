using Chunker.Application.DTOs.Subjects;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Tests de REPOSITORIO de <see cref="ISubjectRepository"/>: los agregados por
/// materia (repasos vencidos, próximo repaso y última actividad) que
/// `GET /subjects` necesita para el hub.
///
/// CONCEPTO: test de integración contra SQLite EN MEMORIA (no un fake LINQ).
/// Por qué: el agregado se resuelve como GROUP BY en SQL (ver StatsRepository).
/// Un fake en memoria no detectaría un error de traducción a SQL; SQLite real sí.
/// Por qué en memoria y no el archivo de la base de pruebas: ningún test toca un
/// archivo en disco, así no hay riesgo de apuntar a la base real o a la de dev.
/// La conexión se mantiene abierta durante todo el test: en SQLite ":memory:" la
/// base vive solo mientras su conexión esté abierta.
/// </summary>
public class SubjectRepositoryTests : IDisposable
{
    // Momento de referencia FIJO (UTC): los tests no dependen del reloj real.
    private static readonly DateTime Ahora = new(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc);

    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;
    private readonly ISubjectRepository _repositorio;

    public SubjectRepositoryTests()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();

        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>()
            .UseSqlite(_conexion)
            .Options;

        _contexto = new ChunkerDbContext(opciones);
        _contexto.Database.EnsureCreated(); // esquema completo, sin migraciones

        _repositorio = new SubjectRepository(_contexto);
    }

    public void Dispose()
    {
        _contexto.Dispose();
        _conexion.Dispose();
    }

    // ---------- Repasos pendientes y próximo repaso ----------

    [Fact]
    public async Task Cuenta_Solo_Repasos_Vencidos_De_La_Materia_Y_Toma_El_Proximo_Mas_Cercano()
    {
        // Materia A: 2 tarjetas vencidas (hace 1 y 3 días) + 1 que vence mañana.
        var materiaA = await CrearMateriaAsync("[TEST] Materia A");
        var temaA = await CrearTemaAsync(materiaA.Id, "[TEST] Tema A");
        await CrearTarjetaConRepasoAsync(temaA.Id, Ahora.AddDays(-1));
        await CrearTarjetaConRepasoAsync(temaA.Id, Ahora.AddDays(-3));
        await CrearTarjetaConRepasoAsync(temaA.Id, Ahora.AddDays(1));

        // Materia B: tarjeta vencida que NO debe contarse en A.
        var materiaB = await CrearMateriaAsync("[TEST] Materia B");
        var temaB = await CrearTemaAsync(materiaB.Id, "[TEST] Tema B");
        await CrearTarjetaConRepasoAsync(temaB.Id, Ahora.AddDays(-2));

        var agregados = await _repositorio.GetAggregatesAsync(Ahora);

        var a = agregados.Single(x => x.SubjectId == materiaA.Id);
        Assert.Equal(2, a.ReviewsDue);
        // El próximo repaso es el MENOR entre todas las tarjetas de A (la vencida
        // hace 3 días), no el de mañana: min(NextReview) sobre la materia.
        Assert.Equal(Ahora.AddDays(-3), a.NextReview);

        var b = agregados.Single(x => x.SubjectId == materiaB.Id);
        Assert.Equal(1, b.ReviewsDue);
    }

    [Fact]
    public async Task Materia_Sin_Tarjetas_Reporta_Cero_Repasos_Y_Proximo_Nulo()
    {
        var materia = await CrearMateriaAsync("[TEST] Materia sin tarjetas");

        var agregados = await _repositorio.GetAggregatesAsync(Ahora);

        var fila = agregados.Single(x => x.SubjectId == materia.Id);
        Assert.Equal(0, fila.ReviewsDue);
        Assert.Null(fila.NextReview);
    }

    // ---------- Última actividad (pomodoros) ----------

    [Fact]
    public async Task Ultima_Actividad_Es_El_StartedAt_Maximo_Incluyendo_Sesiones_Sin_Completar()
    {
        var materia = await CrearMateriaAsync("[TEST] Materia con pomodoros");
        var tema = await CrearTemaAsync(materia.Id, "[TEST] Tema pomodoros");

        // Sesión completada hace 2 días.
        await CrearPomodoroAsync(materia.Id, tema.Id, Ahora.AddDays(-2), completada: true);
        // Sesión ABANDONADA (sin CompletedAt) hoy: es la más reciente y DEBE ganar
        // (D6: "actividad" = haber empezado a estudiar).
        await CrearPomodoroAsync(materia.Id, tema.Id, Ahora.AddHours(-1), completada: false);

        var agregados = await _repositorio.GetAggregatesAsync(Ahora);

        var fila = agregados.Single(x => x.SubjectId == materia.Id);
        Assert.Equal(Ahora.AddHours(-1), fila.LastActivity);
    }

    [Fact]
    public async Task Materia_Sin_Pomodoros_Reporta_Ultima_Actividad_Nula()
    {
        var materia = await CrearMateriaAsync("[TEST] Materia sin pomodoros");
        await CrearTemaAsync(materia.Id, "[TEST] Tema sin pomodoros");

        var agregados = await _repositorio.GetAggregatesAsync(Ahora);

        var fila = agregados.Single(x => x.SubjectId == materia.Id);
        Assert.Null(fila.LastActivity);
    }

    // ---------- Último tema estudiado (pomodoro de StartedAt máximo) ----------

    [Fact]
    public async Task Ultimo_Tema_Es_El_Del_Pomodoro_De_StartedAt_Maximo_Y_Coincide_Con_LastActivity()
    {
        var materia = await CrearMateriaAsync("[TEST] Materia ultimo tema");
        var temaViejo = await CrearTemaAsync(materia.Id, "[TEST] Tema viejo");
        var temaNuevo = await CrearTemaAsync(materia.Id, "[TEST] Tema nuevo");

        // El más reciente (abandonado) es del tema nuevo; se siembra primero a propósito
        // para que el resultado no dependa del orden de inserción.
        await CrearPomodoroAsync(materia.Id, temaNuevo.Id, Ahora.AddHours(-1), completada: false);
        await CrearPomodoroAsync(materia.Id, temaViejo.Id, Ahora.AddDays(-2), completada: true);

        var agregados = await _repositorio.GetAggregatesAsync(Ahora);

        var fila = agregados.Single(x => x.SubjectId == materia.Id);
        Assert.Equal(temaNuevo.Id, fila.LastTopicId);
        Assert.Equal("[TEST] Tema nuevo", fila.LastTopicName);
        // Coherencia: el tema sale del MISMO pomodoro que fija LastActivity.
        Assert.Equal(Ahora.AddHours(-1), fila.LastActivity);
    }

    [Fact]
    public async Task Materia_Sin_Pomodoros_Reporta_Ultimo_Tema_Nulo()
    {
        var materia = await CrearMateriaAsync("[TEST] Materia sin pomodoros (tema)");
        await CrearTemaAsync(materia.Id, "[TEST] Tema sin pomodoros");

        var agregados = await _repositorio.GetAggregatesAsync(Ahora);

        var fila = agregados.Single(x => x.SubjectId == materia.Id);
        Assert.Null(fila.LastTopicId);
        Assert.Null(fila.LastTopicName);
    }

    // ---------- Helpers de siembra (datos [TEST]) ----------

    private async Task<Subject> CrearMateriaAsync(string nombre)
    {
        var materia = new Subject
        {
            Id = Guid.NewGuid(),
            Name = nombre,
            CreatedAt = Ahora,
        };
        _contexto.Subjects.Add(materia);
        await _contexto.SaveChangesAsync();
        return materia;
    }

    private async Task<Topic> CrearTemaAsync(Guid materiaId, string nombre)
    {
        var tema = new Topic
        {
            Id = Guid.NewGuid(),
            SubjectId = materiaId,
            Name = nombre,
            CreatedAt = Ahora,
        };
        _contexto.Topics.Add(tema);
        await _contexto.SaveChangesAsync();
        return tema;
    }

    /// <summary>
    /// Tarjeta con su agenda SM-2. La cadena de materia es
    /// Card.NoteId → Note.TopicId → Topic.SubjectId: por eso se crea una nota
    /// bajo el tema indicado.
    /// </summary>
    private async Task CrearTarjetaConRepasoAsync(Guid temaId, DateTime proximoRepaso)
    {
        var nota = new Note
        {
            Id = Guid.NewGuid(),
            TopicId = temaId,
            Title = "[TEST] Nota",
            Body = "[TEST] cuerpo",
            CreatedAt = Ahora,
        };
        var tarjeta = new Card
        {
            Id = Guid.NewGuid(),
            NoteId = nota.Id,
            Question = "[TEST] pregunta",
            Answer = "[TEST] respuesta",
            CreatedAt = Ahora,
            // Los agregados por materia solo cuentan tarjetas APROBADAS (change
            // separar-practica-y-repaso-espaciado); el material de repaso nace aprobado.
            ApprovedAt = Ahora,
        };
        _contexto.Notes.Add(nota);
        _contexto.Cards.Add(tarjeta);
        _contexto.ReviewSchedules.Add(new ReviewSchedule
        {
            Id = Guid.NewGuid(),
            CardId = tarjeta.Id,
            NextReview = proximoRepaso,
        });
        await _contexto.SaveChangesAsync();
    }

    private async Task CrearPomodoroAsync(Guid materiaId, Guid temaId, DateTime iniciadoEn, bool completada)
    {
        _contexto.PomodoroSessions.Add(new PomodoroSession
        {
            Id = Guid.NewGuid(),
            SubjectId = materiaId,
            TopicId = temaId,
            StartedAt = iniciadoEn,
            CompletedAt = completada ? iniciadoEn.AddMinutes(25) : null,
        });
        await _contexto.SaveChangesAsync();
    }
}
