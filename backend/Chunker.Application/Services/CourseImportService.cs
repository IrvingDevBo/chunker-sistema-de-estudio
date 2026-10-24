using System.Security.Cryptography;
using System.Text;
using Chunker.Application.Common;
using Chunker.Application.DTOs.Import;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

public interface ICourseImportService
{
    Task<CourseImportSummaryDto> ImportCourseAsync(string content, Guid? subjectId = null, CancellationToken ct = default);
}

/// <summary>
/// CONCEPTO: servicio de CARGA EN BLOQUE de un curso estudiado offline (design D3).
/// Recibe el texto de un .md jerárquico, lo parsea con <see cref="CourseMarkdownParser"/>
/// y ORQUESTA el alta de la jerarquía materia→tema→nota→tarjeta.
///
/// POR QUÉ orquesta DIRECTO sobre los repositorios (y no reutiliza
/// SubjectService/TopicService/NoteService/CardService): cada uno de esos servicios
/// hace su PROPIO SaveChanges y CardService agenda SIEMPRE "hoy". Aquí necesitamos
/// (1) UNA sola unidad de trabajo —un archivo que falla a mitad no debe dejar
/// jerarquía a medias (atomicidad)— y (2) agendar con backdating, no "hoy".
/// Sí se reutilizan los PATRONES de alta (ContentHash de la nota, Sm2Scheduler).
/// </summary>
public class CourseImportService : ICourseImportService
{
    private readonly IRepository<Subject> _subjects;
    private readonly IRepository<Topic> _topics;
    private readonly IRepository<Note> _notes;
    private readonly IRepository<Card> _cards;
    private readonly IRepository<ReviewSchedule> _schedules;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeZoneInfo _localZone;
    private readonly TimeProvider _tiempo;

    // localZone: la zona del usuario para fijar la medianoche LOCAL del primer repaso.
    // POR QUÉ opcional: en producción no se registra en DI y vale TimeZoneInfo.Local (el
    // servicio corre en la máquina de Irving); los tests pasan una zona fija y no dependen
    // de dónde se ejecuta la suite.
    // timeProvider: el reloj. Se inyecta para que "hoy" (día local) sea determinista en
    // los tests; en producción vale TimeProvider.System.
    public CourseImportService(
        IRepository<Subject> subjects,
        IRepository<Topic> topics,
        IRepository<Note> notes,
        IRepository<Card> cards,
        IRepository<ReviewSchedule> schedules,
        IUnitOfWork unitOfWork,
        TimeZoneInfo? localZone = null,
        TimeProvider? timeProvider = null)
    {
        _localZone = localZone ?? TimeZoneInfo.Local;
        _tiempo = timeProvider ?? TimeProvider.System;
        _subjects = subjects;
        _topics = topics;
        _notes = notes;
        _cards = cards;
        _schedules = schedules;
        _unitOfWork = unitOfWork;
    }

    public async Task<CourseImportSummaryDto> ImportCourseAsync(string content, Guid? subjectId = null, CancellationToken ct = default)
    {
        // DETERMINISMO: "hoy" se resuelve una sola vez y se pasa al parser (que lo
        // usa para rechazar fechas futuras). El scheduler recibirá la fecha ya resuelta.
        // G3: es el día LOCAL del usuario, no el UTC (en UTC-4 a las 21:00 ya es mañana en UTC).
        var today = LocalDay.Today(_tiempo.GetUtcNow().UtcDateTime, _localZone);
        var parsed = CourseMarkdownParser.Parse(content, today);

        // FAIL FAST: si el frontmatter es inválido (o el archivo no parsea), se devuelve
        // el resumen de rechazo con el motivo y conteos en cero, SIN escribir NADA ni
        // confirmar la unidad de trabajo. POR QUÉ antes de todo: o entra todo o no entra
        // nada; el rechazo ocurre antes de la primera escritura (atomicidad, design).
        if (!parsed.IsValid)
            return new CourseImportSummaryDto(
                parsed.Subject ?? string.Empty, false, 0, 0, 0, parsed.RejectionReason);

        // MATERIA DESTINO FORZADA (importar DESDE una materia): si llega subjectId, todo
        // se asocia a ESA materia y se IGNORA el nombre `materia:` del archivo. POR QUÉ:
        // estando dentro de una materia no tiene sentido que el archivo cree o apunte a
        // otra. Es opcional: sin subjectId el comportamiento histórico no cambia
        // (compatibilidad hacia atrás). Si el id no existe se rechaza SIN escribir nada.
        Subject? subject;
        if (subjectId is not null)
        {
            subject = await _subjects.GetByIdAsync(subjectId.Value, ct);
            if (subject is null)
                return new CourseImportSummaryDto(
                    string.Empty, false, 0, 0, 0, "La materia destino no existe.");
        }
        else
        {
            // CREAR-O-REUTILIZAR la materia por nombre (coincidencia exacta, trim). POR QUÉ:
            // el usuario puede subir varios archivos de la misma materia; reutilizarla evita
            // duplicar la jerarquía y acumula los temas bajo la materia ya existente (spec).
            var subjectName = parsed.Subject!.Trim();
            var existingSubjects = await _subjects.ListAsync(s => s.Name == subjectName, ct);
            subject = existingSubjects.FirstOrDefault();
        }
        bool subjectReused = subject is not null;
        if (subject is null)
        {
            EnumPersistence.TryParseSubjectType(parsed.Type, true, out var subjectType);
            subject = new Subject
            {
                Id = Guid.NewGuid(),
                Name = parsed.Subject!.Trim(),
                Type = subjectType,
                CreatedAt = DateTime.UtcNow
            };
            await _subjects.AddAsync(subject, ct);
        }

        int topicsCreated = 0, notesCreated = 0, cardsCreated = 0;

        // TRABAJO NO GENERA REPASOS (spec): un proyecto no usa repetición espaciada,
        // así que no se crean tarjetas ni agendas AUNQUE el archivo traiga #flashcards.
        // El parser solo resuelve StudyDate en Estudio; por eso también condiciona el
        // cálculo del primer repaso a este flag (evita el null en Trabajo).
        // También mira el tipo de la materia destino: importar un archivo de Estudio en un
        // proyecto de Trabajo existente no debe crear tarjetas ni agendas.
        bool isStudy = parsed.StudyDate is not null && subject.Type == SubjectType.Study;

        // Temas resueltos en ESTA corrida (los ya existentes en la materia + los que
        // vamos creando), para no duplicar un tema que aparezca dos veces en el archivo.
        var resolvedTopics = (await _topics.ListAsync(t => t.SubjectId == subject.Id, ct)).ToList();

        // Primer repaso ANCLADO a fecha-estudio + primer intervalo SM-2 (= 1 día, D2),
        // a la medianoche LOCAL de ese día, convertida a UTC para guardarla como el resto
        // de los instantes. Solo se calcula en Estudio (tiene StudyDate).
        // POR QUÉ local (polish-ui-and-ux, design D2): la fecha-estudio es un día del
        // calendario del usuario. Antes se guardaba la medianoche UTC y "se veía bien" solo
        // porque el navegador leía el ISO sin Z como hora local; con las fechas ya marcadas
        // en UTC, esa medianoche UTC se mostraría como el día ANTERIOR en UTC-4.
        // POR QUÉ +1 día y no la fecha pelada ni "todo vencido hoy" (LHTL / anti-ilusión):
        // la exposición inicial ya ocurrió al estudiar offline (equivale al repaso del alta
        // normal, que cae "hoy"); el primer repaso ESPACIADO es el día siguiente. Anclarlo a
        // la fecha de subida perdería el espaciado real; volcarlo todo como vencido fabricaría
        // urgencia falsa. Con Repetitions=0 (ver Sm2Scheduler) solo se mueve CUÁNDO asoma la
        // tarjeta, sin inventar historial.
        // QUÉ: si esa medianoche local NO existe (zonas como Cuba/Chile adelantan el reloj a las
        // 00:00), se usa el primer instante válido del día (+1 h) en vez de convertirla tal cual.
        // POR QUÉ: ConvertTimeToUtc lanza ArgumentException con una hora inexistente y una
        // importación no debe caerse por una rareza del horario de verano; 1 h de diferencia
        // es irrelevante para "el día siguiente".
        var firstReview = default(DateTime);
        if (isStudy)
        {
            var nextMidnight = parsed.StudyDate!.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
            if (_localZone.IsInvalidTime(nextMidnight)) nextMidnight = nextMidnight.AddHours(1);
            firstReview = TimeZoneInfo.ConvertTimeToUtc(nextMidnight, _localZone);
        }

        foreach (var pt in parsed.Topics)
        {
            // CREAR-O-REUTILIZAR el tema por nombre DENTRO de la materia. Las notas se
            // acumulan bajo el tema existente; solo se crea si no había uno homónimo.
            var topicName = pt.Name.Trim();
            var topic = resolvedTopics.FirstOrDefault(t => t.Name == topicName);
            if (topic is null)
            {
                topic = new Topic
                {
                    Id = Guid.NewGuid(),
                    SubjectId = subject.Id,
                    Name = topicName,
                    CreatedAt = DateTime.UtcNow
                };
                await _topics.AddAsync(topic, ct);
                resolvedTopics.Add(topic);
                topicsCreated++;
            }

            foreach (var pn in pt.Notes)
            {
                var note = NewNote(topic.Id, pn);
                await _notes.AddAsync(note, ct);
                notesCreated++;

                // Solo Estudio crea tarjetas; en Trabajo se ignoran las #flashcards.
                if (isStudy)
                {
                    foreach (var pc in pn.Cards)
                    {
                        await AddCardAsync(note.Id, pc, firstReview, ct);
                        cardsCreated++;
                    }
                }
            }
        }

        // UNA sola confirmación al final: atomicidad del archivo completo.
        await _unitOfWork.SaveChangesAsync(ct);

        return new CourseImportSummaryDto(
            subject.Name, subjectReused, topicsCreated, notesCreated, cardsCreated, null);
    }

    /// <summary>Crea la entidad Note con su ContentHash (mismo patrón que NoteService).</summary>
    private static Note NewNote(Guid topicId, ParsedCourseNote pn)
    {
        var note = new Note
        {
            Id = Guid.NewGuid(),
            TopicId = topicId,
            Title = pn.Title.Trim(),
            Body = pn.Body.Trim(),
            Metaphor = string.IsNullOrWhiteSpace(pn.Metaphor) ? null : pn.Metaphor.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        note.ContentHash = ComputeContentHash(note);
        return note;
    }

    /// <summary>
    /// Crea una tarjeta y su agenda retrodatada. Repetitions queda en 0 (anti-ilusión:
    /// el primer recuerdo real lo hace el usuario; NO se fabrica historial).
    /// </summary>
    private async Task AddCardAsync(Guid noteId, ParsedCard pc, DateTime firstReview, CancellationToken ct)
    {
        var card = new Card
        {
            Id = Guid.NewGuid(),
            NoteId = noteId,
            Question = pc.Question.Trim(),
            Answer = pc.Answer.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        await _cards.AddAsync(card, ct);
        await _schedules.AddAsync(Sm2Scheduler.CreateInitial(card.Id, firstReview), ct);
    }

    // Igual que NoteService/CardService.ComputeContentHash: huella del contenido para
    // el round-trip. Duplicado mínimo y aislado (no se justifica un servicio nuevo).
    private static string ComputeContentHash(Note note)
    {
        var contenido = $"{note.Title}\n{note.Body}\n{note.Metaphor}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(contenido));
        return Convert.ToHexStringLower(bytes);
    }
}
