using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Tests.Fakes;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CourseImportService (grupo 3 de carga-en-bloque-de-curso) con FAKES en
/// memoria: sin BD, sin HTTP (mismo patrón que ImportServiceTests). Verifican el
/// servicio de carga en bloque:
///  - crea jerarquía materia→tema→nota→tarjeta de un curso de Estudio;
///  - crea-o-reutiliza materia/tema por nombre (notas siempre nuevas);
///  - backdating: ancla el primer repaso a fecha-estudio+1 sin fabricar historial;
///  - Trabajo no genera tarjetas ni agendas;
///  - un archivo inválido se rechaza sin escribir nada.
/// </summary>
public class CourseImportServiceTests
{
    // Escenario reutilizable: CourseImportService cableado con repos fake que el
    // test puede inspeccionar (cuántas materias/temas/notas/tarjetas/agendas quedaron).
    private sealed class Escenario
    {
        public FakeRepository<Subject> Subjects { get; } = new();
        public FakeRepository<Topic> Topics { get; } = new();
        public FakeRepository<Note> Notes { get; } = new();
        public FakeRepository<Card> Cards { get; } = new();
        public FakeRepository<ReviewSchedule> Schedules { get; } = new();
        public FakeUnitOfWork UnitOfWork { get; } = new();
        public CourseImportService Servicio { get; }

        // Por defecto la zona UTC: los demás casos comparan contra DateTime.UtcNow.Date y
        // así no dependen de la zona horaria de la máquina que corre la suite.
        public Escenario(TimeZoneInfo? zonaLocal = null)
        {
            Servicio = new CourseImportService(
                Subjects, Topics, Notes, Cards, Schedules, UnitOfWork, zonaLocal ?? TimeZoneInfo.Utc);
        }

        /// <summary>Verdadero si NO se agregó NADA a ningún repositorio.</summary>
        public bool SinEscrituras =>
            Subjects.Items.Count == 0
            && Topics.Items.Count == 0
            && Notes.Items.Count == 0
            && Cards.Items.Count == 0
            && Schedules.Items.Count == 0;
    }

    // Fecha formateada como la espera el frontmatter (YYYY-MM-DD). Se calcula
    // relativa a hoy para que los casos de backdating sean deterministas.
    private static string Fecha(int offsetDias) =>
        DateTime.UtcNow.Date.AddDays(offsetDias).ToString("yyyy-MM-dd");

    // ---------- 3.1 Estudio con materia nueva ----------

    [Fact]
    public async Task Estudio_Materia_Nueva_Crea_Jerarquia_Y_Reporta_Conteos()
    {
        var esc = new Escenario();
        var md =
            "---\n" +
            "materia: [TEST] Biología\n" +
            "tipo: Estudio\n" +
            $"fecha-estudio: {Fecha(-3)}\n" +
            "---\n" +
            "## Tema: Célula\n" +
            "### Nota: La membrana\n" +
            "Cuerpo de la membrana.\n" +
            "**Metáfora:** como una muralla\n" +
            "#flashcards\n" +
            "¿Qué hace la membrana? :: Controla el paso\n" +
            "¿De qué está hecha? :: Lípidos\n" +
            "### Nota: El núcleo\n" +
            "Cuerpo del núcleo.\n" +
            "## Tema: Genética\n" +
            "### Nota: El ADN\n" +
            "Cuerpo del ADN.\n" +
            "#flashcards\n" +
            "¿Qué guarda el ADN? :: La información\n";

        var resumen = await esc.Servicio.ImportCourseAsync(md);

        // El resumen refleja materia nueva y los conteos de lo creado.
        Assert.Null(resumen.RejectionReason);
        Assert.True(resumen.Accepted);
        Assert.Equal("[TEST] Biología", resumen.SubjectName);
        Assert.False(resumen.SubjectReused);
        Assert.Equal(2, resumen.TopicsCreated);  // Célula, Genética
        Assert.Equal(3, resumen.NotesCreated);   // membrana, núcleo, ADN
        Assert.Equal(3, resumen.CardsCreated);   // 2 + 0 + 1

        // La jerarquía quedó en los repositorios.
        var materia = Assert.Single(esc.Subjects.Items);
        Assert.Equal("[TEST] Biología", materia.Name);
        Assert.Equal(SubjectType.Study, materia.Type); // mapeó "Estudio"
        Assert.Equal(2, esc.Topics.Items.Count);
        Assert.Equal(3, esc.Notes.Items.Count);
        Assert.Equal(3, esc.Cards.Items.Count);
        Assert.Equal(3, esc.Schedules.Items.Count);

        // Una sola unidad de trabajo: un único SaveChanges al final (atomicidad).
        Assert.Equal(1, esc.UnitOfWork.SaveChangesCalls);

        // La nota conserva cuerpo y metáfora parseados.
        var membrana = esc.Notes.Items.Single(n => n.Title == "La membrana");
        Assert.Equal("Cuerpo de la membrana.", membrana.Body);
        Assert.Equal("como una muralla", membrana.Metaphor);
    }

    // ---------- 3.3 Crear-o-reutilizar ----------

    [Fact]
    public async Task Materia_Y_Tema_Existentes_No_Se_Duplican_Y_Notas_Siempre_Nuevas()
    {
        var esc = new Escenario();

        // Base previa: materia "[TEST] Física", con tema "Cinemática" y una nota
        // "Velocidad" ya existente (para probar que una nota de título repetido NO
        // reconcilia por GUID: se crea igual).
        var materia = new Subject
        {
            Id = Guid.NewGuid(),
            Name = "[TEST] Física",
            Type = SubjectType.Study,
            CreatedAt = DateTime.UtcNow
        };
        var temaExistente = new Topic
        {
            Id = Guid.NewGuid(),
            SubjectId = materia.Id,
            Name = "Cinemática",
            CreatedAt = DateTime.UtcNow
        };
        var notaExistente = new Note
        {
            Id = Guid.NewGuid(),
            TopicId = temaExistente.Id,
            Title = "Velocidad",
            Body = "Vieja.",
            CreatedAt = DateTime.UtcNow,
            ContentHash = "hash-viejo"
        };
        esc.Subjects.Items.Add(materia);
        esc.Topics.Items.Add(temaExistente);
        esc.Notes.Items.Add(notaExistente);

        // El archivo reutiliza la materia y el tema "Cinemática" (con una nota de
        // título repetido) y agrega un tema NUEVO "Dinámica".
        var md =
            "---\n" +
            "materia: [TEST] Física\n" +
            "tipo: Estudio\n" +
            $"fecha-estudio: {Fecha(-1)}\n" +
            "---\n" +
            "## Tema: Cinemática\n" +
            "### Nota: Velocidad\n" +
            "Distancia sobre tiempo.\n" +
            "## Tema: Dinámica\n" +
            "### Nota: Fuerza\n" +
            "Masa por aceleración.\n";

        var resumen = await esc.Servicio.ImportCourseAsync(md);

        // Materia reutilizada: NO se duplica.
        Assert.True(resumen.SubjectReused);
        Assert.Single(esc.Subjects.Items);

        // Tema existente reutilizado + un tema nuevo: solo 1 creado, 2 en total.
        Assert.Equal(1, resumen.TopicsCreated);
        Assert.Equal(2, esc.Topics.Items.Count);
        Assert.Single(esc.Topics.Items, t => t.Name == "Cinemática"); // no se duplicó

        // Notas SIEMPRE nuevas: se crearon 2 (Velocidad repetida + Fuerza), y ahora
        // hay 2 notas con título "Velocidad" (la vieja y la nueva: no reconcilia).
        Assert.Equal(2, resumen.NotesCreated);
        Assert.Equal(3, esc.Notes.Items.Count);
        Assert.Equal(2, esc.Notes.Items.Count(n => n.Title == "Velocidad"));

        // La nota nueva "Velocidad" cuelga del tema existente (reutilizado).
        Assert.Contains(esc.Notes.Items, n =>
            n.Title == "Velocidad" && n.Body == "Distancia sobre tiempo." && n.TopicId == temaExistente.Id);
    }

    // ---------- 3.4 Backdating a nivel servicio ----------

    [Fact]
    public async Task Fecha_Estudio_Ayer_Agenda_Primer_Repaso_Hoy_Sin_Historial()
    {
        var esc = new Escenario();
        var md = CursoDeUnaTarjeta("[TEST] Ayer", Fecha(-1));

        await esc.Servicio.ImportCourseAsync(md);

        // fecha-estudio = ayer, primer intervalo SM-2 = 1 día ⇒ primer repaso HOY.
        var agenda = Assert.Single(esc.Schedules.Items);
        Assert.Equal(DateTime.UtcNow.Date, agenda.NextReview.Date);
        // Anti-ilusión: sin historial fabricado.
        Assert.Equal(0, agenda.Repetitions);
        Assert.Equal(0, agenda.Interval);
    }

    [Fact]
    public async Task Fecha_Estudio_Hace_Una_Semana_Deja_Tarjeta_Vencida_Sin_Historial()
    {
        var esc = new Escenario();
        var md = CursoDeUnaTarjeta("[TEST] Semana", Fecha(-7));

        await esc.Servicio.ImportCourseAsync(md);

        // hace 7 días + 1 ⇒ primer repaso en el pasado ⇒ tarjeta VENCIDA (en la cola).
        var agenda = Assert.Single(esc.Schedules.Items);
        Assert.True(agenda.NextReview < DateTime.UtcNow,
            "una fecha de estudio vieja debe dejar el repaso vencido (en el pasado)");
        // Igual que el caso reciente: cero repeticiones, sin calificación previa.
        Assert.Equal(0, agenda.Repetitions);
        Assert.Null(agenda.LastResult);
    }

    // ---------- 3.5 Trabajo no genera repasos ----------

    [Fact]
    public async Task Trabajo_Crea_Jerarquia_Pero_Ninguna_Tarjeta_Ni_Agenda()
    {
        var esc = new Escenario();
        // tipo Trabajo, SIN fecha-estudio, y con #flashcards igual: no deben generar
        // tarjetas (no se aplica repetición espaciada a la ejecución de un proyecto).
        var md =
            "---\n" +
            "materia: [TEST] Proyecto X\n" +
            "tipo: Trabajo\n" +
            "---\n" +
            "## Tema: Tarea 1\n" +
            "### Nota: Diseño\n" +
            "Bosquejo inicial.\n" +
            "#flashcards\n" +
            "¿Esto cuenta? :: No, es Trabajo\n";

        var resumen = await esc.Servicio.ImportCourseAsync(md);

        // Jerarquía creada…
        Assert.Null(resumen.RejectionReason);
        Assert.Equal(SubjectType.Work, Assert.Single(esc.Subjects.Items).Type);
        Assert.Equal(1, resumen.TopicsCreated);
        Assert.Equal(1, resumen.NotesCreated);
        // …pero CERO tarjetas y CERO agendas.
        Assert.Equal(0, resumen.CardsCreated);
        Assert.Empty(esc.Cards.Items);
        Assert.Empty(esc.Schedules.Items);
    }

    // ---------- 3.6 Resumen de rechazo sin escrituras ----------

    [Fact]
    public async Task Archivo_Invalido_Devuelve_Motivo_Y_No_Escribe_Nada()
    {
        var esc = new Escenario();
        // Falta el campo obligatorio 'materia': el parser lo marca inválido.
        var md =
            "---\n" +
            "tipo: Estudio\n" +
            $"fecha-estudio: {Fecha(-1)}\n" +
            "---\n" +
            "## Tema: Algo\n" +
            "### Nota: Nota\n" +
            "Cuerpo.\n";

        var resumen = await esc.Servicio.ImportCourseAsync(md);

        // Resumen con motivo y conteos en cero.
        Assert.False(resumen.Accepted);
        Assert.NotNull(resumen.RejectionReason);
        Assert.Contains("materia", resumen.RejectionReason!, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, resumen.TopicsCreated);
        Assert.Equal(0, resumen.NotesCreated);
        Assert.Equal(0, resumen.CardsCreated);

        // Fail fast: NADA se escribió ni se confirmó la unidad de trabajo.
        Assert.True(esc.SinEscrituras, "un archivo rechazado no debe escribir nada");
        Assert.Equal(0, esc.UnitOfWork.SaveChangesCalls);
    }

    // ================= REFUERZO (tester, pasada independiente) =================

    // ---------- Reutilización COMBINADA: materia + tema existentes ----------

    [Fact]
    public async Task Materia_Y_Tema_Existentes_Sin_Tema_Nuevo_No_Crean_Tema_Y_Notas_Cuelgan_Del_Tema_Correcto()
    {
        var esc = new Escenario();

        // Base: materia "[TEST] Historia" con tema "Edad Media" (y otro tema para
        // comprobar que la nota nueva NO cae en el tema equivocado).
        var materia = new Subject
        {
            Id = Guid.NewGuid(),
            Name = "[TEST] Historia",
            Type = SubjectType.Study,
            CreatedAt = DateTime.UtcNow
        };
        var temaMedio = new Topic
        {
            Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "Edad Media", CreatedAt = DateTime.UtcNow
        };
        var temaModerna = new Topic
        {
            Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "Edad Moderna", CreatedAt = DateTime.UtcNow
        };
        esc.Subjects.Items.Add(materia);
        esc.Topics.Items.Add(temaMedio);
        esc.Topics.Items.Add(temaModerna);

        // El archivo reutiliza materia y tema "Edad Media" y agrega SOLO una nota.
        var md =
            "---\n" +
            "materia: [TEST] Historia\n" +
            "tipo: Estudio\n" +
            $"fecha-estudio: {Fecha(-1)}\n" +
            "---\n" +
            "## Tema: Edad Media\n" +
            "### Nota: Feudalismo\n" +
            "Cuerpo del feudalismo.\n";

        var resumen = await esc.Servicio.ImportCourseAsync(md);

        // Ni materia ni tema se duplican: 0 temas creados, los 2 temas previos siguen.
        Assert.True(resumen.SubjectReused);
        Assert.Single(esc.Subjects.Items);
        Assert.Equal(0, resumen.TopicsCreated);
        Assert.Equal(2, esc.Topics.Items.Count);

        // La nota nueva cuelga del TEMA correcto (Edad Media), y ese tema sigue
        // bajo la MATERIA correcta.
        Assert.Equal(1, resumen.NotesCreated);
        var nota = Assert.Single(esc.Notes.Items);
        Assert.Equal(temaMedio.Id, nota.TopicId);
        Assert.Equal(materia.Id, esc.Topics.Items.Single(t => t.Id == nota.TopicId).SubjectId);
    }

    // ---------- Dedup de tema repetido DENTRO del mismo archivo ----------

    [Fact]
    public async Task Dos_Temas_Con_El_Mismo_Nombre_En_El_Archivo_No_Se_Duplican()
    {
        var esc = new Escenario();
        // El mismo nombre de tema aparece DOS veces en el archivo: resolvedTopics
        // debe reconocer el ya creado en esta corrida y colgar las notas de ambos
        // bloques bajo un ÚNICO tema (sin duplicar).
        var md =
            "---\n" +
            "materia: [TEST] Química\n" +
            "tipo: Estudio\n" +
            $"fecha-estudio: {Fecha(-2)}\n" +
            "---\n" +
            "## Tema: Enlaces\n" +
            "### Nota: Iónico\n" +
            "Transferencia de electrones.\n" +
            "## Tema: Enlaces\n" +
            "### Nota: Covalente\n" +
            "Compartición de electrones.\n";

        var resumen = await esc.Servicio.ImportCourseAsync(md);

        Assert.Equal(1, resumen.TopicsCreated);
        var tema = Assert.Single(esc.Topics.Items);
        Assert.Equal("Enlaces", tema.Name);
        // Las dos notas (una de cada bloque) cuelgan del MISMO tema.
        Assert.Equal(2, resumen.NotesCreated);
        Assert.Equal(2, esc.Notes.Items.Count(n => n.TopicId == tema.Id));
    }

    // ---------- Backdating: valor EXACTO del primer repaso ----------

    [Fact]
    public async Task Backdating_Ancla_NextReview_A_Medianoche_Local_Del_Dia_Siguiente_Expresada_En_Utc()
    {
        // Zona fija UTC-4: el test no depende de la zona de la máquina que lo corre.
        var utcMenos4 = TimeZoneInfo.CreateCustomTimeZone(
            "[TEST] UTC-4", TimeSpan.FromHours(-4), "[TEST] UTC-4", "[TEST] UTC-4");
        var esc = new Escenario(utcMenos4);
        // fecha-estudio D = hace 3 días. Primer repaso esperado = medianoche LOCAL de D+1,
        // que en UTC-4 son las 04:00 UTC de D+1 (change polish-ui-and-ux, design D2).
        var fechaEstudio = DateTime.UtcNow.Date.AddDays(-3);
        var md = CursoDeUnaTarjeta("[TEST] Exacto", fechaEstudio.ToString("yyyy-MM-dd"));

        await esc.Servicio.ImportCourseAsync(md);

        var agenda = Assert.Single(esc.Schedules.Items);
        var esperado = DateTime.SpecifyKind(fechaEstudio.AddDays(1).AddHours(4), DateTimeKind.Utc);
        Assert.Equal(esperado, agenda.NextReview);
        Assert.Equal(DateTimeKind.Utc, agenda.NextReview.Kind);
        // Vista en la hora local del usuario, cae a la medianoche del día siguiente al estudio.
        Assert.Equal(fechaEstudio.AddDays(1), TimeZoneInfo.ConvertTimeFromUtc(agenda.NextReview, utcMenos4));
        // Semilla SM-2 sin historial fabricado.
        Assert.Equal(2.5, agenda.EaseFactor, 2);
        Assert.Equal(0, agenda.Interval);
        Assert.Equal(0, agenda.Repetitions);
        Assert.Null(agenda.LastResult);
    }

    // ---------- Estudio con varias notas y varias tarjetas: conteo total ----------

    [Fact]
    public async Task Estudio_Con_Varias_Notas_Y_Tarjetas_Crea_Una_Agenda_Por_Tarjeta()
    {
        var esc = new Escenario();
        // 3 notas con 3 + 1 + 2 = 6 tarjetas en total: CardsCreated y la cantidad
        // de agendas deben ser 6 (una agenda por tarjeta).
        var md =
            "---\n" +
            "materia: [TEST] Conteo\n" +
            "tipo: Estudio\n" +
            $"fecha-estudio: {Fecha(-1)}\n" +
            "---\n" +
            "## Tema: Único\n" +
            "### Nota: A\n" +
            "Cuerpo A.\n" +
            "#flashcards\n" +
            "¿A1? :: r\n" +
            "¿A2? :: r\n" +
            "¿A3? :: r\n" +
            "### Nota: B\n" +
            "Cuerpo B.\n" +
            "#flashcards\n" +
            "¿B1? :: r\n" +
            "### Nota: C\n" +
            "Cuerpo C.\n" +
            "#flashcards\n" +
            "¿C1? :: r\n" +
            "¿C2? :: r\n";

        var resumen = await esc.Servicio.ImportCourseAsync(md);

        Assert.Equal(3, resumen.NotesCreated);
        Assert.Equal(6, resumen.CardsCreated);
        Assert.Equal(6, esc.Cards.Items.Count);
        Assert.Equal(6, esc.Schedules.Items.Count); // una agenda por tarjeta
    }

    // ---------- Importar DESDE una materia (subjectId fuerza el destino) ----------

    [Fact]
    public async Task Con_SubjectId_Todo_Queda_En_La_Materia_Destino_Ignorando_El_Nombre_Del_Archivo()
    {
        var esc = new Escenario();
        var destino = new Subject
        {
            Id = Guid.NewGuid(), Name = "[TEST] Destino", Type = SubjectType.Study, CreatedAt = DateTime.UtcNow
        };
        await esc.Subjects.AddAsync(destino);

        var resumen = await esc.Servicio.ImportCourseAsync(
            CursoDeUnaTarjeta("[TEST] Otra Materia", Fecha(-2)), destino.Id);

        Assert.True(resumen.Accepted);
        Assert.Equal("[TEST] Destino", resumen.SubjectName);
        Assert.True(resumen.SubjectReused);
        // No se creó ninguna materia nueva: solo existe el destino.
        Assert.Single(esc.Subjects.Items);
        var tema = Assert.Single(esc.Topics.Items);
        Assert.Equal(destino.Id, tema.SubjectId);
        Assert.Equal(1, resumen.TopicsCreated);
        Assert.Equal(1, resumen.NotesCreated);
        Assert.Equal(1, resumen.CardsCreated);
        // Backdating reutilizado: hay agenda para la tarjeta.
        Assert.Single(esc.Schedules.Items);
    }

    [Fact]
    public async Task Con_SubjectId_Inexistente_Se_Rechaza_Sin_Crear_Nada()
    {
        var esc = new Escenario();

        var resumen = await esc.Servicio.ImportCourseAsync(
            CursoDeUnaTarjeta("[TEST] X", Fecha(-2)), Guid.NewGuid());

        Assert.False(resumen.Accepted);
        Assert.False(string.IsNullOrWhiteSpace(resumen.RejectionReason));
        Assert.True(esc.SinEscrituras);
        Assert.Equal(0, esc.UnitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Con_SubjectId_Y_Formato_Invalido_Se_Rechaza_Sin_Crear_Nada()
    {
        var esc = new Escenario();
        var destino = new Subject
        {
            Id = Guid.NewGuid(), Name = "[TEST] Destino", Type = SubjectType.Study, CreatedAt = DateTime.UtcNow
        };
        await esc.Subjects.AddAsync(destino);

        var resumen = await esc.Servicio.ImportCourseAsync("esto no es un curso", destino.Id);

        Assert.False(resumen.Accepted);
        Assert.NotNull(resumen.RejectionReason);
        Assert.Empty(esc.Topics.Items);
        Assert.Empty(esc.Notes.Items);
        Assert.Empty(esc.Cards.Items);
        Assert.Equal(0, esc.UnitOfWork.SaveChangesCalls);
    }

    // Curso mínimo de Estudio con un tema, una nota y una sola tarjeta.
    private static string CursoDeUnaTarjeta(string materia, string fechaEstudio) =>
        "---\n" +
        $"materia: {materia}\n" +
        "tipo: Estudio\n" +
        $"fecha-estudio: {fechaEstudio}\n" +
        "---\n" +
        "## Tema: Único\n" +
        "### Nota: Única\n" +
        "Cuerpo.\n" +
        "#flashcards\n" +
        "¿Pregunta? :: Respuesta\n";

    // ---------------------------------------------------------------------------------------------
    // Pasada TESTER (change note-pomodoro-origin, spec note-origin, escenario "Importar notas"):
    // las notas que crea la carga en bloque de curso NUNCA deben quedar asociadas a un pomodoro.
    // NewNote (línea ~204 de CourseImportService.cs) no fija PomodoroSessionId, así que el valor
    // por defecto de Guid? (null) ya cumple el requisito; este test lo deja EXPLÍCITO y en rojo si
    // algún cambio futuro empieza a infectar la importación con un origen.
    // ---------------------------------------------------------------------------------------------

    [Fact]
    public async Task Importar_Curso_Deja_Las_Notas_Sin_Asociacion_A_Ningun_Pomodoro()
    {
        var esc = new Escenario();
        var md = CursoDeUnaTarjeta("[TEST] Importada", Fecha(-1));

        await esc.Servicio.ImportCourseAsync(md);

        var nota = Assert.Single(esc.Notes.Items);
        Assert.Null(nota.PomodoroSessionId);
    }
}
