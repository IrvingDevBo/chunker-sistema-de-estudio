using Chunker.Application.DTOs.Study;
using Chunker.Application.DTOs.Subjects;
using Chunker.Application.Services;
using Chunker.Application.Validators;
using Chunker.Domain.Entities;
using Chunker.Tests.Fakes;

namespace Chunker.Tests;

/// <summary>
/// Tests de SERVICIO de <see cref="SubjectService"/> para los datos por materia del hub
/// (tarea 2.3, ROJO). Cubre que <c>GetAllAsync</c> y <c>GetByIdAsync</c> devuelven en el
/// <see cref="SubjectDto"/> los campos <c>ReviewsDue</c>, <c>NextReview</c>,
/// <c>LastActivity</c> y <c>ReviewUrgency</c>.
///
/// CONTRATO ASUMIDO (todavía NO existe; se implementa en 2.4):
/// <c>new SubjectService(subjects, unitOfWork, createValidator, updateValidator,
/// subjectAggregates, cards, study, studyService)</c>
/// - <c>subjectAggregates</c> (<see cref="ISubjectRepository"/>): aporta
///   ReviewsDue / NextReview / LastActivity por materia (GROUP BY).
/// - <c>cards</c> (<see cref="ICardRepository"/>): tarjetas vencidas con Note→Topic→Subject,
///   para armar el grupo de urgencia de cada materia.
/// - <c>study</c> + <c>studyService</c>: señal anti-ilusión y temas dominados, igual que
///   SuggestionService (la urgencia no duplica esa lógica).
/// - La urgencia se calcula POR TEMA con <see cref="ReviewUrgencyCalculator"/> (cada tema es
///   un grupo, según la spec subject-study-overview) y la materia toma el PEOR caso de sus
///   temas, con orden vencido &gt; aTiempo &gt; opcional.
///
/// POR QUÉ NO POR MATERIA DIRECTO: con el intervalo mayor de la materia como umbral, una
/// tarjeta chica atrasada quedaba tapada por un tema de intervalo grande (el hub decía
/// "aTiempo" donde el Puente decía "vencido" para el mismo tema).
///
/// CRITERIO DE DOMINIO: un tema es "opcional" si está dominado (el dominio pisa al atraso).
/// La materia es "opcional" SOLO si TODOS sus temas con vencidas están dominados; basta un
/// tema no dominado para que la materia NO sea opcional.
///
/// Valores de urgencia (contrato del puente, ver ContractNames.Name): "vencido",
/// "aTiempo", "opcional". Se escriben literales a propósito: el test documenta el
/// contrato, no reusa la función que está probando.
///
/// El reloj: el servicio usa DateTime.UtcNow, así que los escenarios se arman con
/// márgenes de días holgados respecto de "ahora" (no dependen de horas exactas).
/// </summary>
public class SubjectServiceOverviewTests
{
    private readonly DateTime _ahora = DateTime.UtcNow;

    // ---------- Campos por materia en GetAllAsync y GetByIdAsync ----------

    [Fact]
    public async Task GetAll_Expone_Repasos_Proximo_Ultima_Actividad_Y_Urgencia_Por_Materia()
    {
        var escenario = new Escenario();
        var materiaA = escenario.Materia("[TEST] Materia A");
        var materiaB = escenario.Materia("[TEST] Materia B");

        // A: dos repasos vencidos; el más atrasado (5 días, intervalo 10) marca la materia.
        var temaA = escenario.Tema("[TEST] Tema A", materiaA);
        escenario.Vencida(temaA, intervalo: 10, proximoRepaso: _ahora.AddDays(-5));
        escenario.Vencida(temaA, intervalo: 10, proximoRepaso: _ahora.AddDays(-1));
        escenario.Agregado(materiaA.Id, reviewsDue: 2,
            nextReview: _ahora.AddDays(-5), lastActivity: _ahora.AddHours(-1));

        // B: nada vencido; tiene agenda futura y pomodoros de hace días.
        escenario.Agregado(materiaB.Id, reviewsDue: 0,
            nextReview: _ahora.AddDays(3), lastActivity: _ahora.AddDays(-4));

        var lista = await escenario.Servicio().GetAllAsync();

        var a = lista.Single(s => s.Id == materiaA.Id);
        Assert.Equal(2, a.ReviewsDue);
        Assert.Equal(_ahora.AddDays(-5), a.NextReview);
        Assert.Equal(_ahora.AddHours(-1), a.LastActivity);
        Assert.Equal("vencido", a.ReviewUrgency);

        var b = lista.Single(s => s.Id == materiaB.Id);
        Assert.Equal(0, b.ReviewsDue);
        Assert.Equal(_ahora.AddDays(3), b.NextReview);
        Assert.Equal(_ahora.AddDays(-4), b.LastActivity);
        Assert.Equal("aTiempo", b.ReviewUrgency);
    }

    [Fact]
    public async Task GetById_Expone_Los_Mismos_Campos_Que_GetAll()
    {
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia por id");
        var tema = escenario.Tema("[TEST] Tema por id", materia);
        escenario.Vencida(tema, intervalo: 10, proximoRepaso: _ahora.AddDays(-5));
        escenario.Agregado(materia.Id, reviewsDue: 1,
            nextReview: _ahora.AddDays(-5), lastActivity: _ahora.AddHours(-2));

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal(1, dto.ReviewsDue);
        Assert.Equal(_ahora.AddDays(-5), dto.NextReview);
        Assert.Equal(_ahora.AddHours(-2), dto.LastActivity);
        Assert.Equal("vencido", dto.ReviewUrgency);
    }

    // ---------- Materia sin datos ----------

    [Fact]
    public async Task Materia_Sin_Datos_Reporta_Cero_Nulos_Y_Urgencia_Normal_No_Vencida()
    {
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia vacía");
        escenario.Tema("[TEST] Tema vacío", materia); // sin tarjetas ni pomodoros
        escenario.Agregado(materia.Id, reviewsDue: 0, nextReview: null, lastActivity: null);

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal(0, dto.ReviewsDue);
        Assert.Null(dto.NextReview);
        Assert.Null(dto.LastActivity);
        // Sin tarjetas vencidas no hay grupo que calcular: la urgencia es la normal.
        // Un grupo vacío no puede lanzar excepción ni marcarse "vencido".
        Assert.Equal("aTiempo", dto.ReviewUrgency);
    }

    // ---------- Dominio por materia = All ----------

    [Fact]
    public async Task Materia_Con_Un_Tema_Dominado_Y_Otro_No_No_Es_Opcional()
    {
        // Criterio All: basta UN tema no dominado con repaso vencido para que la materia
        // no sea "opcional". Ambos temas tienen el mismo atraso (5 días, intervalo 10):
        // si el dominio fuera "any", la materia saldría "opcional"; con All sale "vencido".
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia mixta");
        var temaDominado = escenario.Tema("[TEST] Tema dominado", materia);
        var temaNoDominado = escenario.Tema("[TEST] Tema no dominado", materia);
        escenario.Vencida(temaDominado, intervalo: 10, proximoRepaso: _ahora.AddDays(-5));
        escenario.Vencida(temaNoDominado, intervalo: 10, proximoRepaso: _ahora.AddDays(-5));
        escenario.Dominado(temaDominado, materia);
        escenario.Agregado(materia.Id, reviewsDue: 2,
            nextReview: _ahora.AddDays(-5), lastActivity: null);

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal("vencido", dto.ReviewUrgency);
        Assert.NotEqual("opcional", dto.ReviewUrgency);
    }

    [Fact]
    public async Task Materia_Cuyas_Vencidas_Son_Todas_De_Temas_Dominados_Es_Opcional()
    {
        // Criterio All en el caso positivo: todas las vencidas de la materia pertenecen a
        // temas dominados → la materia es "opcional" (se puede saltar sin costo).
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia dominada");
        var tema1 = escenario.Tema("[TEST] Dominado 1", materia);
        var tema2 = escenario.Tema("[TEST] Dominado 2", materia);
        escenario.Vencida(tema1, intervalo: 10, proximoRepaso: _ahora.AddDays(-5));
        escenario.Vencida(tema2, intervalo: 10, proximoRepaso: _ahora.AddDays(-5));
        escenario.Dominado(tema1, materia);
        escenario.Dominado(tema2, materia);
        escenario.Agregado(materia.Id, reviewsDue: 2,
            nextReview: _ahora.AddDays(-5), lastActivity: null);

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal("opcional", dto.ReviewUrgency);
    }

    // ---------- Urgencia por tema y colapso a materia (peor caso) ----------

    [Fact]
    public async Task Tema_Muy_Atrasado_Oculto_Por_Otro_Tema_Hace_Vencida_A_La_Materia()
    {
        // Criterio POR TEMA: el tema A tiene una tarjeta de intervalo 2 atrasada 2 días
        // (umbral 1 día → vencido en su tema). El tema B tiene una de intervalo 60 que está
        // vencida pero NO atrasada (1 día, umbral 18). Calculado sobre la materia entera, el
        // intervalo mayor (60) subiría el umbral y ocultaría el atraso de A: saldría "aTiempo".
        // Con peor caso por tema, la materia tiene que salir "vencido".
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia con tema oculto");
        var temaA = escenario.Tema("[TEST] Tema chico atrasado", materia);
        var temaB = escenario.Tema("[TEST] Tema grande al día", materia);
        escenario.Vencida(temaA, intervalo: 2, proximoRepaso: _ahora.AddDays(-2));
        escenario.Vencida(temaB, intervalo: 60, proximoRepaso: _ahora.AddDays(-1));
        escenario.Agregado(materia.Id, reviewsDue: 2,
            nextReview: _ahora.AddDays(-2), lastActivity: null);

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal("vencido", dto.ReviewUrgency);
    }

    [Fact]
    public async Task Tema_Dominado_Atrasado_No_Arrastra_A_La_Materia_Si_Otro_Tema_Esta_A_Tiempo()
    {
        // El tema dominado (atrasado 5 días, intervalo 10) cae en "opcional" por su propio grupo:
        // el dominio pisa al atraso. El tema no dominado (atraso 1 día, intervalo 10, umbral 3)
        // queda "aTiempo". Peor caso entre temas → la materia es "aTiempo", ni "vencido" (el
        // atraso del dominado no cuenta) ni "opcional" (no todos sus temas están dominados).
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia dominado y a tiempo");
        var temaDominado = escenario.Tema("[TEST] Tema dominado atrasado", materia);
        var temaNoDominado = escenario.Tema("[TEST] Tema no dominado a tiempo", materia);
        escenario.Vencida(temaDominado, intervalo: 10, proximoRepaso: _ahora.AddDays(-5));
        escenario.Vencida(temaNoDominado, intervalo: 10, proximoRepaso: _ahora.AddDays(-1));
        escenario.Dominado(temaDominado, materia);
        escenario.Agregado(materia.Id, reviewsDue: 2,
            nextReview: _ahora.AddDays(-5), lastActivity: null);

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal("aTiempo", dto.ReviewUrgency);
    }

    [Fact]
    public async Task Materia_Con_Tema_Dominado_Vencido_Y_Tema_No_Dominado_Sin_Vencidas_Es_ATiempo()
    {
        // Colapso sobre TODOS los temas (spec subject-study-overview). El tema dominado tiene
        // tarjetas vencidas → "opcional" por su grupo. El tema NO dominado tiene tarjetas pero
        // ninguna vencida: no entra a la cola due, pero igual aporta "aTiempo" al colapso.
        // Peor caso → la materia es "aTiempo". Si solo se miraran las vencidas, saldría "opcional".
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia dominado vencido y no dominado sin vencidas");
        var temaDominado = escenario.Tema("[TEST] Tema dominado con vencidas", materia);
        var temaNoDominado = escenario.Tema("[TEST] Tema no dominado sin vencidas", materia);
        escenario.Vencida(temaDominado, intervalo: 10, proximoRepaso: _ahora.AddDays(-5));
        escenario.SinVencer(temaNoDominado, intervalo: 10, proximoRepaso: _ahora.AddDays(3));
        escenario.Dominado(temaDominado, materia);
        escenario.Agregado(materia.Id, reviewsDue: 1,
            nextReview: _ahora.AddDays(-5), lastActivity: null);

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal("aTiempo", dto.ReviewUrgency);
        Assert.NotEqual("opcional", dto.ReviewUrgency);
    }

    [Fact]
    public async Task Materia_Con_Todos_Los_Temas_Dominados_Y_Sin_Vencidas_Es_Opcional()
    {
        // Borde del colapso: ningún tema tiene tarjetas vencidas, pero los dos están dominados.
        // Cada tema aporta "opcional" → la materia es "opcional" (se puede saltar sin costo).
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia dominada a tiempo");
        var tema1 = escenario.Tema("[TEST] Dominado a tiempo 1", materia);
        var tema2 = escenario.Tema("[TEST] Dominado a tiempo 2", materia);
        escenario.SinVencer(tema1, intervalo: 10, proximoRepaso: _ahora.AddDays(3));
        escenario.SinVencer(tema2, intervalo: 10, proximoRepaso: _ahora.AddDays(3));
        escenario.Dominado(tema1, materia);
        escenario.Dominado(tema2, materia);
        escenario.Agregado(materia.Id, reviewsDue: 0, nextReview: _ahora.AddDays(3), lastActivity: null);

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal("opcional", dto.ReviewUrgency);
    }

    [Fact]
    public async Task Materia_Al_Dia_Con_Un_Tema_No_Dominado_Sin_Vencidas_Es_ATiempo_Y_No_Vencido()
    {
        // Escenario "Materia al día" con el colapso nuevo: la única tarjeta está dentro de su
        // ventana prevista y el tema NO está dominado. Sin vencidas no hay atraso que marque
        // "vencido", pero el tema aporta "aTiempo": la materia no sale "opcional" ni "vencido".
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia al día");
        var tema = escenario.Tema("[TEST] Tema al día no dominado", materia);
        escenario.SinVencer(tema, intervalo: 10, proximoRepaso: _ahora.AddDays(3));
        escenario.Agregado(materia.Id, reviewsDue: 0, nextReview: _ahora.AddDays(3), lastActivity: null);

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal("aTiempo", dto.ReviewUrgency);
    }

    [Fact]
    public async Task Tema_Sin_Tarjetas_No_Arrastra_A_ATiempo_A_Una_Materia_Opcional()
    {
        // Escenario "Tema sin ninguna tarjeta no afecta la urgencia": el tema B no dominado no
        // tiene tarjetas, así que se ignora. Solo cuenta el tema A (dominado y a tiempo) → "opcional".
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia con tema vacío no dominado");
        var temaConTarjetas = escenario.Tema("[TEST] Dominado con tarjetas", materia);
        escenario.Tema("[TEST] Sin tarjetas no dominado", materia);
        escenario.SinVencer(temaConTarjetas, intervalo: 10, proximoRepaso: _ahora.AddDays(3));
        escenario.Dominado(temaConTarjetas, materia);
        escenario.Agregado(materia.Id, reviewsDue: 0, nextReview: _ahora.AddDays(3), lastActivity: null);

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal("opcional", dto.ReviewUrgency);
    }

    [Fact]
    public async Task Tema_Sin_Tarjetas_No_Cambia_Un_Vencido_De_La_Materia()
    {
        // Un tema sin tarjetas (no dominado) junto a un tema con repaso muy atrasado: la materia
        // sigue "vencido". El tema vacío no baja ni sube la urgencia.
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia vencida con tema vacío");
        var temaAtrasado = escenario.Tema("[TEST] Atrasado", materia);
        escenario.Tema("[TEST] Vacío", materia);
        escenario.Vencida(temaAtrasado, intervalo: 10, proximoRepaso: _ahora.AddDays(-5));
        escenario.Agregado(materia.Id, reviewsDue: 1, nextReview: _ahora.AddDays(-5), lastActivity: null);

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal("vencido", dto.ReviewUrgency);
    }

    [Fact]
    public async Task Materia_Solo_Con_Temas_Sin_Tarjetas_Es_ATiempo_Y_No_Lanza()
    {
        // Ningún tema tiene tarjetas (ni vencidas ni a tiempo). Aunque uno esté dominado, no hay
        // tarjetas que pesen en el colapso: queda en el default "aTiempo" y no se lanza nada.
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia solo temas vacíos");
        var dominadoVacio = escenario.Tema("[TEST] Dominado vacío", materia);
        escenario.Tema("[TEST] No dominado vacío", materia);
        escenario.Dominado(dominadoVacio, materia);
        escenario.Agregado(materia.Id, reviewsDue: 0, nextReview: null, lastActivity: null);

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal("aTiempo", dto.ReviewUrgency);
    }

    [Fact]
    public async Task Peor_Caso_Entre_Tres_Temas_Vencido_Gana_A_ATiempo_Y_Opcional()
    {
        // Tres temas, uno por cada urgencia posible: dominado con vencidas (opcional), no dominado
        // sin vencidas (aTiempo) y no dominado muy atrasado (vencido). El peor caso es "vencido".
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia tres temas");
        var temaOpcional = escenario.Tema("[TEST] Opcional", materia);
        var temaATiempo = escenario.Tema("[TEST] A tiempo", materia);
        var temaVencido = escenario.Tema("[TEST] Vencido", materia);
        escenario.Vencida(temaOpcional, intervalo: 10, proximoRepaso: _ahora.AddDays(-5));
        escenario.Dominado(temaOpcional, materia);
        escenario.SinVencer(temaATiempo, intervalo: 10, proximoRepaso: _ahora.AddDays(3));
        escenario.Vencida(temaVencido, intervalo: 10, proximoRepaso: _ahora.AddDays(-5));
        escenario.Agregado(materia.Id, reviewsDue: 2, nextReview: _ahora.AddDays(-5), lastActivity: null);

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal("vencido", dto.ReviewUrgency);
    }

    [Fact]
    public async Task Criterio_Por_Tarjeta_Tema_Con_Tarjeta_Chica_Atrasada_Reporta_Vencido()
    {
        // Escenario de la spec "Tarjeta de intervalo chico atrasada dentro de un grupo con intervalo
        // grande" (B4): en UN tema, la tarjeta de intervalo 2 está 2 días atrasada (sobre su propio
        // umbral de 1), junto a otra de intervalo 60 con 5 días (umbral 18). Con el criterio POR TARJETA
        // la chica ya NO queda tapada: el tema —y la materia— reportan "vencido".
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia criterio por tarjeta");
        var tema = escenario.Tema("[TEST] Tema mixto", materia);
        escenario.Vencida(tema, intervalo: 2, proximoRepaso: _ahora.AddDays(-2));
        escenario.Vencida(tema, intervalo: 60, proximoRepaso: _ahora.AddDays(-5));
        escenario.Agregado(materia.Id, reviewsDue: 2, nextReview: _ahora.AddDays(-5), lastActivity: null);

        var dto = await escenario.Servicio().GetByIdAsync(materia.Id);

        Assert.Equal("vencido", dto.ReviewUrgency);
    }

    // ------------------------------ ayudas ------------------------------

    /// <summary>
    /// Arma el mundo del test con fakes en memoria. Las tarjetas que se siembran son las
    /// VENCIDAS (las que la cola de repaso devolvería); el agregado se siembra aparte,
    /// como lo daría el GROUP BY, para que los números del DTO se comprueben tal cual.
    /// </summary>
    private sealed class Escenario
    {
        private readonly FakeRepository<Subject> _materias = new();
        private readonly FakeSubjectRepository _agregados = new();
        private readonly FakeCardRepositoryParaSugerencias _tarjetas = new();
        private readonly FakeStudyRepositoryParaSugerencias _study = new();
        private readonly FakeStudyServiceParaSugerencias _estudio = new();
        private readonly FakeUnitOfWork _uow = new();

        public Subject Materia(string nombre)
        {
            var materia = new Subject { Id = Guid.NewGuid(), Name = nombre, Type = SubjectType.Study };
            _materias.Items.Add(materia);
            return materia;
        }

        public Topic Tema(string nombre, Subject materia) => new()
        {
            Id = Guid.NewGuid(),
            Name = nombre,
            SubjectId = materia.Id,
            Subject = materia,
        };

        /// <summary>Siembra una tarjeta vencida (aparece en la cola due) de ese tema.</summary>
        public void Vencida(Topic tema, int intervalo, DateTime proximoRepaso)
        {
            var tarjeta = Tarjeta(tema, intervalo, proximoRepaso);
            _tarjetas.Items.Add(tarjeta);
            _study.TodasLasTarjetas.Add(tarjeta);
        }

        /// <summary>Siembra una tarjeta NO vencida: existe en el tema pero no está vencida (NextReview futuro).</summary>
        public void SinVencer(Topic tema, int intervalo, DateTime proximoRepaso)
        {
            var tarjeta = Tarjeta(tema, intervalo, proximoRepaso);
            // B5 (design D9): el tablero ahora lee la proyección de urgencia (ListUrgencyInputsAsync),
            // que incluye TODAS las tarjetas (vencidas o no); la no-vencida igual debe estar ahí.
            _tarjetas.Items.Add(tarjeta);
            _study.TodasLasTarjetas.Add(tarjeta);
        }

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

        /// <summary>Marca el tema como dominado (señal de dominio, Fase 6).</summary>
        public void Dominado(Topic tema, Subject materia) =>
            _estudio.Dominados.Add(new MasteredTopicDto(tema.Id, tema.Name, materia.Name, 1, 1.0));

        public void Agregado(Guid materiaId, int reviewsDue, DateTime? nextReview, DateTime? lastActivity) =>
            _agregados.Agregados.Add(new SubjectAggregate(materiaId, reviewsDue, nextReview, lastActivity));

        public SubjectService Servicio() => new(
            _materias,
            _uow,
            new CreateSubjectValidator(),
            new UpdateSubjectValidator(),
            _agregados,
            _tarjetas,
            _study,
            _estudio);
    }
}
