using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Chunker.Infrastructure.Persistence;

/// <summary>
/// CONCEPTO: DbContext de EF Core (Code First) + Unit of Work.
/// El DbContext ES la implementación natural del patrón Unit of Work: rastrea
/// todos los cambios de la request (change tracker) y los confirma juntos en
/// SaveChangesAsync. Por eso este contexto implementa IUnitOfWork directamente
/// en vez de crear una clase envoltorio que solo delegaría.
/// "Code First": las tablas nacen de estas clases C# vía migraciones
/// (dotnet ef migrations add ...), no de un SQL escrito a mano.
/// </summary>
public class ChunkerDbContext : DbContext, IUnitOfWork
{
    // Las opciones (proveedor SQLite, cadena de conexión) llegan por DI
    // desde Program.cs / DependencyInjection.cs — el contexto no las conoce.
    public ChunkerDbContext(DbContextOptions<ChunkerDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<PomodoroSession> PomodoroSessions => Set<PomodoroSession>();
    public DbSet<Distraction> Distractions => Set<Distraction>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<NoteLink> NoteLinks => Set<NoteLink>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<ReviewSchedule> ReviewSchedules => Set<ReviewSchedule>();
    public DbSet<ReviewLog> ReviewLogs => Set<ReviewLog>();
    public DbSet<VideoReference> VideoReferences => Set<VideoReference>();
    public DbSet<ImportLog> ImportLogs => Set<ImportLog>();
    public DbSet<DailyPlan> DailyPlans => Set<DailyPlan>();
    public DbSet<PlanItem> PlanItems => Set<PlanItem>();
    public DbSet<Reminder> Reminders => Set<Reminder>();
    public DbSet<ActionItem> ActionItems => Set<ActionItem>();
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    public DbSet<PracticeRound> PracticeRounds => Set<PracticeRound>();
    public DbSet<RoundTopic> RoundTopics => Set<RoundTopic>();
    public DbSet<RoundAnswer> RoundAnswers => Set<RoundAnswer>();
    public DbSet<ReviewMix> ReviewMixes => Set<ReviewMix>();
    public DbSet<ReviewMixSubject> ReviewMixSubjects => Set<ReviewMixSubject>();
    public DbSet<VaultExport> VaultExports => Set<VaultExport>();

    /// <summary>
    /// CONCEPTO: Fluent API de EF Core.
    /// La configuración del esquema (longitudes, índices, relaciones, borrado
    /// en cascada) se declara AQUÍ y no con atributos sobre las entidades,
    /// para mantener el Domain libre de dependencias de EF (Clean Architecture).
    ///
    /// REFACTOR SOLO-RENAME (Fase B): las entidades y propiedades se renombraron
    /// a inglés, pero el esquema físico (tablas/columnas) NO debe cambiar — la BD
    /// de producción ya existe. Por eso cada entidad renombrada fija su tabla con
    /// .ToTable("&lt;nombre físico español&gt;") y cada propiedad renombrada fija su
    /// columna con .HasColumnName("&lt;nombre físico español&gt;"). Objetivo medible:
    /// una migración de verificación sale VACÍA. Los nombres físicos quedan
    /// congelados; renombrarlos sería otra decisión (y otra migración real).
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Email).IsRequired().HasMaxLength(200);
            user.Property(u => u.PasswordHash).IsRequired();
            user.Property(u => u.Name).HasColumnName("Nombre").IsRequired().HasMaxLength(100);
            // Índice ÚNICO: la BD misma impide dos cuentas con el mismo email,
            // incluso si la validación de la capa Application fallara (defensa
            // en profundidad).
            user.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Subject>(subject =>
        {
            subject.Property(s => s.Name).HasColumnName("Nombre").IsRequired().HasMaxLength(100);
            subject.Property(s => s.Description).HasColumnName("Descripcion").HasMaxLength(500);
            subject.Property(s => s.Color).HasMaxLength(7); // "#rrggbb"
            // Puente al vault: URL del curso, nullable. Sin HasDefaultValue: una materia
            // sin URL simplemente guarda NULL y el exportador omite la línea course_url.
            subject.Property(s => s.CourseUrl).HasMaxLength(500);
            // Pausa (B1): el motivo es una nota breve, no un informe. Las fechas son nullables sin config.
            subject.Property(s => s.PauseReason).HasMaxLength(500);
            // Fase 8.1: enum como TEXTO (misma técnica que SessionMode). Las
            // materias creadas antes de esta fase quedan en "Estudio" — que es
            // lo que realmente eran (ver el default de la migración).
            subject.Property(s => s.Type)
                   .HasColumnName("Tipo")
                   .HasConversion(v => v.ToDb(), s => EnumPersistence.ParseSubjectType(s))
                   .HasMaxLength(20);
        });

        modelBuilder.Entity<Topic>(topic =>
        {
            topic.Property(t => t.Name).HasColumnName("Nombre").IsRequired().HasMaxLength(100);
            topic.Property(t => t.Difficulty).HasColumnName("Dificultad");
            topic.Property(t => t.EstimatedTimeMin).HasColumnName("TiempoEstimadoMin");
            // A2f: marca del tema "Conexiones y escenarios". DEFAULT false fija la columna para las
            // filas existentes (igual que Note.IsReference), sin backfill.
            topic.Property(t => t.IsConnections).HasDefaultValue(false);
            // Relación 1:N con borrado en cascada: si se elimina la materia,
            // caen sus temas (y por cascada, las notas de esos temas).
            topic.HasOne(t => t.Subject)
                 .WithMany(s => s.Topics)
                 .HasForeignKey(t => t.SubjectId)
                 .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Note>(note =>
        {
            note.Property(n => n.Title).HasColumnName("Titulo").IsRequired().HasMaxLength(200);
            note.Property(n => n.Body).HasColumnName("Cuerpo").IsRequired();
            note.Property(n => n.Metaphor).HasColumnName("Metafora");
            note.Property(n => n.Difficulty).HasColumnName("Dificultad");
            note.Property(n => n.ContentHash).HasMaxLength(64); // SHA-256 hex
            // Puente al vault: marca de referencia. HasDefaultValue(false) fija el DEFAULT en la
            // columna para que las filas que ya existen (y cualquier INSERT que no la nombre)
            // queden como recalled-chunk. Sin esto, AddColumn sobre una tabla con datos fallaría
            // al exigir un valor para una columna NOT NULL.
            note.Property(n => n.IsReference).HasDefaultValue(false);
            note.HasOne(n => n.Topic)
                .WithMany(t => t.Notes)
                .HasForeignKey(n => n.TopicId)
                .OnDelete(DeleteBehavior.Cascade);
            // Origen (change note-pomodoro-origin): SetNull, mismo patrón que ActionItem.CreatedInSession
            // — es solo la TRAZA de en qué pomodoro nació; si la sesión se borra, la nota sobrevive.
            note.HasOne(n => n.PomodoroSession)
                .WithMany()
                .HasForeignKey(n => n.PomodoroSessionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<CalendarEvent>(evento =>
        {
            evento.ToTable("EventosCalendario");
            evento.Property(e => e.GoogleEventId).IsRequired().HasMaxLength(200);
            evento.Property(e => e.TargetDate).HasColumnName("FechaObjetivo");
            evento.Property(e => e.UpdatedAt).HasColumnName("ActualizadoAt");
            // Índice ÚNICO: una tarjeta no puede tener dos eventos. Es la
            // garantía a nivel BD de que la sincronización no duplica.
            evento.HasIndex(e => e.CardId).IsUnique();
            evento.HasOne(e => e.Card)
                  .WithMany()
                  .HasForeignKey(e => e.CardId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ActionItem>(pendiente =>
        {
            pendiente.ToTable("Pendientes");
            pendiente.Property(p => p.Text).HasColumnName("Texto").IsRequired().HasMaxLength(300);
            pendiente.Property(p => p.CreatedInSessionId).HasColumnName("CreadoEnSesionId");
            pendiente.Property(p => p.ResolvedAt).HasColumnName("ResueltoAt");
            // CASCADA con el tema: el pendiente PERTENECE a la tarea (no es una
            // referencia como las anclas de PlanItem/RoundTopic).
            pendiente.HasOne(p => p.Topic)
                     .WithMany(t => t.ActionItems)
                     .HasForeignKey(p => p.TopicId)
                     .OnDelete(DeleteBehavior.Cascade);
            // SetNull con la sesión: es solo la TRAZA de en qué bloque nació.
            pendiente.HasOne(p => p.CreatedInSession)
                     .WithMany()
                     .HasForeignKey(p => p.CreatedInSessionId)
                     .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PomodoroSession>(session =>
        {
            // Fase 8: campos del modo trabajo (nullable; estudio no los usa).
            session.Property(p => p.Goal).HasColumnName("Objetivo").HasMaxLength(300);
            session.Property(p => p.EstimatedMin).HasColumnName("EstimadoMin");
            session.Property(p => p.Achieved).HasColumnName("Logrado");
            // Fase 12.1: sube de 2000 a 8000 porque ahora una sesión de ESTUDIO puede
            // cerrarse pegando una guía procedimental completa, no solo una línea de
            // cierre de Trabajo. Mismo tope que Card.Answer y RoundAnswer.MyAnswer.
            // En SQLite TEXT no tiene límite físico: esto es metadato + validación.
            session.Property(p => p.Journal).HasColumnName("Bitacora").HasMaxLength(8000);

            // Fase 8/7.3: duraciones de fase planeadas y reales (nombres físicos
            // en español; ver pin de columna).
            session.Property(p => p.FocusPhaseMin).HasColumnName("FaseFocoMin");
            session.Property(p => p.NotesPhaseMin).HasColumnName("FaseNotasMin");
            session.Property(p => p.OffScreenPhaseMin).HasColumnName("FaseSinPantallaMin");
            session.Property(p => p.ActualFocusSec).HasColumnName("FocoRealSeg");
            session.Property(p => p.ActualNotesSec).HasColumnName("NotasRealSeg");

            // Fase 7.1: el modo se guarda como TEXTO ("Temporizador"/"Cronometro"),
            // misma técnica que los demás enums. Las filas históricas quedan en
            // el default del enum (Timer), que es lo que realmente eran.
            session.Property(p => p.Mode)
                   .HasColumnName("Modo")
                   .HasConversion(v => v.ToDb(), s => EnumPersistence.ParseSessionModeOrDefault(s))
                   .HasMaxLength(20);

            // Tarea 3.1/3.2: estado explícito como TEXTO, mismo patrón que Modo.
            // "Estado"/"PausadoEn": nombres físicos en español (convención del
            // archivo); backfill de las filas preexistentes en la migración.
            session.Property(p => p.Status)
                   .HasColumnName("Estado")
                   .HasConversion(v => v.ToDb(), s => EnumPersistence.ParsePomodoroStatusOrDefault(s))
                   .HasMaxLength(20);
            session.Property(p => p.PausedAt).HasColumnName("PausadoEn");

            // El histórico de estudio pertenece a su materia/tema: si estos se
            // eliminan, sus sesiones también (cascada). SQLite acepta rutas de
            // cascada múltiples (Subject→Topic→Session y Subject→Session).
            session.HasOne(p => p.Subject)
                   .WithMany()
                   .HasForeignKey(p => p.SubjectId)
                   .OnDelete(DeleteBehavior.Cascade);
            session.HasOne(p => p.Topic)
                   .WithMany()
                   .HasForeignKey(p => p.TopicId)
                   .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Distraction>(distraction =>
        {
            distraction.Property(d => d.Text).HasColumnName("Texto").IsRequired().HasMaxLength(300);
            distraction.HasOne(d => d.PomodoroSession)
                       .WithMany(p => p.Distractions)
                       .HasForeignKey(d => d.PomodoroSessionId)
                       .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Tag>(tag =>
        {
            tag.Property(t => t.Name).HasColumnName("Nombre").IsRequired().HasMaxLength(50);
            // Único: los tags se comparten entre notas, nunca se duplican.
            tag.HasIndex(t => t.Name).IsUnique();

            // CONCEPTO: relación N:N con SKIP NAVIGATIONS.
            // EF Core crea y administra la tabla intermedia "NoteTags" sin
            // que exista una clase NoteTag en el dominio: menos ruido cuando
            // la relación no lleva datos propios (si algún día llevara, p.ej.
            // "fecha de etiquetado", se promovería a entidad explícita).
            tag.HasMany(t => t.Notes)
               .WithMany(n => n.Tags)
               .UsingEntity("NoteTags");
        });

        modelBuilder.Entity<NoteLink>(link =>
        {
            // Self-referencing: dos FKs a Notes con roles distintos.
            link.HasOne(l => l.From)
                .WithMany(n => n.OutgoingLinks)
                .HasForeignKey(l => l.FromNoteId)
                .OnDelete(DeleteBehavior.Cascade);
            link.HasOne(l => l.To)
                .WithMany(n => n.IncomingLinks)
                .HasForeignKey(l => l.ToNoteId)
                .OnDelete(DeleteBehavior.Cascade);
            // No repetir el mismo enlace A→B dos veces (índice compuesto único).
            link.HasIndex(l => new { l.FromNoteId, l.ToNoteId }).IsUnique();
        });

        modelBuilder.Entity<Card>(card =>
        {
            card.Property(c => c.Question).HasColumnName("Pregunta").IsRequired().HasMaxLength(500);
            // Fase 6: subido de 2000 → 8000. Las respuestas "oficiales" de
            // bancos de entrevista pueden traer bloques de código y ser largas.
            // (SQLite no aplica el límite a nivel de columna; es metadato/validación.)
            card.Property(c => c.Answer).HasColumnName("Respuesta").IsRequired().HasMaxLength(8000);
            // Fase 7.5: metáfora opcional (analogía corta, no un ensayo).
            card.Property(c => c.Metaphor).HasColumnName("Metafora").HasMaxLength(2000);
            // Marker es propiedad CALCULADA (derivada del Id): se excluye del
            // esquema — no se guarda lo que se puede derivar.
            card.Ignore(c => c.Marker);
            // IsReviewRequestOpen también es derivada (de ReviewRequestedAt vs UpdatedAt, D6): no se guarda.
            card.Ignore(c => c.IsReviewRequestOpen);
            card.HasOne(c => c.Note)
                .WithMany(n => n.Cards)
                .HasForeignKey(c => c.NoteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReviewSchedule>(schedule =>
        {
            // Relación 1:1: el índice ÚNICO sobre la FK garantiza una sola
            // agenda por tarjeta (así se configura un 1:1 en EF).
            schedule.HasIndex(s => s.CardId).IsUnique();
            schedule.Property(s => s.Interval).HasColumnName("Intervalo");
            schedule.Property(s => s.Repetitions).HasColumnName("Repeticiones");
            schedule.Property(s => s.NextReview).HasColumnName("ProximoRepaso");
            schedule.Property(s => s.LastResult).HasColumnName("UltimoResultado").HasMaxLength(10);
            schedule.HasOne(s => s.Card)
                    .WithOne(c => c.Schedule)
                    .HasForeignKey<ReviewSchedule>(s => s.CardId)
                    .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReviewLog>(log =>
        {
            log.Property(l => l.Date).HasColumnName("Fecha");
            log.Property(l => l.Grade).HasColumnName("Calificacion").IsRequired().HasMaxLength(10);
            log.HasOne(l => l.Card)
               .WithMany(c => c.Logs)
               .HasForeignKey(l => l.CardId)
               .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VideoReference>(video =>
        {
            video.Property(v => v.Url).IsRequired().HasMaxLength(500);
            video.Property(v => v.Title).HasColumnName("Titulo").IsRequired().HasMaxLength(200);
            video.Property(v => v.Platform).HasColumnName("Plataforma").HasMaxLength(50);
            video.Property(v => v.Transcript).HasColumnName("Transcripcion");
            video.Property(v => v.VideoLocation).HasMaxLength(500);
            // N:N gestionada por EF (misma técnica que NoteTags).
            video.HasMany(v => v.Notes)
                 .WithMany(n => n.Videos)
                 .UsingEntity("NoteVideoReferences");
        });

        modelBuilder.Entity<ImportLog>(import =>
        {
            import.Property(i => i.FileName).HasColumnName("ArchivoNombre").IsRequired().HasMaxLength(300);
            import.Property(i => i.Date).HasColumnName("Fecha");
            import.Property(i => i.NotesUpdated).HasColumnName("NotasActualizadas");
            import.Property(i => i.CardsAdded).HasColumnName("TarjetasAgregadas");
            import.Property(i => i.CardsUpdated).HasColumnName("TarjetasActualizadas");
            import.Property(i => i.Conflicts).HasColumnName("Conflictos");
        });

        modelBuilder.Entity<VaultExport>(export =>
        {
            export.ToTable("VaultExports");
            export.Property(e => e.SourceKind).IsRequired().HasMaxLength(30);
            export.Property(e => e.OriginId).IsRequired().HasMaxLength(100);
            export.Property(e => e.ExportHash).IsRequired().HasMaxLength(64); // SHA-256 hex
            export.Property(e => e.FileName).IsRequired().HasMaxLength(300);
            // CONCEPTO: índice ÚNICO compuesto como llave lógica de la entidad polimórfica.
            // POR QUÉ: como no hay FK a Note, la BD es la única que impide dos filas para la misma
            // fuente. Así el upsert del envío es seguro aunque dos reexportaciones corran a la vez.
            export.HasIndex(e => new { e.SourceKind, e.SourceId }).IsUnique();
        });

        modelBuilder.Entity<DailyPlan>(plan =>
        {
            plan.ToTable("PlanDiarios");
            plan.Property(p => p.Date).HasColumnName("Fecha");
            // 1 plan por día: el índice único sobre Fecha lo garantiza a nivel BD
            // (misma técnica que el email único de User).
            plan.HasIndex(p => p.Date).IsUnique();
            plan.HasMany(p => p.Items)
                .WithOne(i => i.DailyPlan)
                .HasForeignKey(i => i.DailyPlanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Reminder>(rec =>
        {
            rec.ToTable("Recordatorios");
            rec.Property(r => r.Time).HasColumnName("Hora");
            rec.Property(r => r.IsActive).HasColumnName("Activo");
            // El enum se guarda como TEXTO ("RepasoNocturno") en vez de int:
            // legible en la BD y robusto si se reordena el enum (misma idea que
            // guardar la calificación de repaso como string).
            rec.Property(r => r.Type)
               .HasColumnName("Tipo")
               .HasConversion(v => v.ToDb(), s => EnumPersistence.ParseReminderType(s))
               .HasMaxLength(20);
            // A lo sumo un recordatorio por tipo.
            rec.HasIndex(r => r.Type).IsUnique();
        });

        modelBuilder.Entity<PlanItem>(item =>
        {
            item.Property(i => i.DailyPlanId).HasColumnName("PlanDiarioId");
            item.Property(i => i.Text).HasColumnName("Texto").IsRequired().HasMaxLength(200);
            // Anclas OPCIONALES con SetNull (no Cascade): si borras la materia o
            // el tema al que apunta un ítem, el ítem conserva su texto y solo
            // pierde el ancla — no se destruye planificación por reorganizar el
            // conocimiento. (Decisión de alcance registrada en CONCEPTOS.)
            item.HasOne(i => i.Subject)
                .WithMany()
                .HasForeignKey(i => i.SubjectId)
                .OnDelete(DeleteBehavior.SetNull);
            item.HasOne(i => i.Topic)
                .WithMany()
                .HasForeignKey(i => i.TopicId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // ---------------------------- Fase 6 ----------------------------

        modelBuilder.Entity<PracticeRound>(ronda =>
        {
            ronda.ToTable("RondasPractica");
            ronda.Property(r => r.ClosedAt).HasColumnName("CerradaAt");
            ronda.Property(r => r.Date).HasColumnName("Fecha");
            // El enum se guarda como TEXTO ("PorTema"/"Intercalada"/"Turbo"):
            // legible en la BD y robusto si se reordena el enum (misma técnica
            // que Reminder.Type).
            ronda.Property(r => r.Mode)
                 .HasColumnName("Modo")
                 .HasConversion(v => v.ToDb(), s => EnumPersistence.ParseRoundModeOrDefault(s))
                 .HasMaxLength(20);

            // Cascada: borrar la ronda borra sus anclas de tema y sus respuestas.
            ronda.HasMany(r => r.Topics)
                 .WithOne(t => t.PracticeRound)
                 .HasForeignKey(t => t.PracticeRoundId)
                 .OnDelete(DeleteBehavior.Cascade);
            ronda.HasMany(r => r.Answers)
                 .WithOne(x => x.PracticeRound)
                 .HasForeignKey(x => x.PracticeRoundId)
                 .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RoundTopic>(tema =>
        {
            tema.ToTable("RondaTemas");
            tema.Property(t => t.PracticeRoundId).HasColumnName("RondaPracticaId");
            // Ancla OPCIONAL con SetNull: borrar el tema no destruye la ronda
            // histórica (mismo criterio que PlanItem).
            tema.HasOne(t => t.Topic)
                .WithMany()
                .HasForeignKey(t => t.TopicId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<RoundAnswer>(resp =>
        {
            resp.ToTable("RespuestasRonda");
            resp.Property(r => r.PracticeRoundId).HasColumnName("RondaPracticaId");
            resp.Property(r => r.Order).HasColumnName("Orden");
            // Mi respuesta puede ser larga (respuestas abiertas de entrevista).
            resp.Property(r => r.MyAnswer).HasColumnName("MiRespuesta").HasMaxLength(8000);
            // Auto-marcado opcional, como texto ("Saque"/"Falle").
            resp.Property(r => r.Result)
                .HasColumnName("Resultado")
                .HasConversion(new ValueConverter<RoundResult, string>(
                    v => v.ToDb(),
                    s => EnumPersistence.ParseRoundResult(s)))
                .HasMaxLength(10);
            resp.Property(r => r.QuestionFlagged).HasColumnName("PreguntaConProblema");
            resp.Property(r => r.MetaphorFlagged).HasColumnName("MetaforaConProblema");
            // Fase 11.2: la nota al vuelo de qué está mal. Corta a propósito.
            resp.Property(r => r.Remark).HasColumnName("Observacion").HasMaxLength(500);
            resp.Property(r => r.FlaggedAt).HasColumnName("MarcadaEn");
            // CardId OPCIONAL con SetNull: borrar la tarjeta no borra mi
            // respuesta histórica.
            resp.HasOne(r => r.Card)
                .WithMany()
                .HasForeignKey(r => r.CardId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // ---------------------------- Tarea 4.1 ----------------------------

        modelBuilder.Entity<ReviewMix>(mezcla =>
        {
            mezcla.ToTable("ReviewMixes");
            mezcla.Property(m => m.Name).IsRequired().HasMaxLength(100);
            // Cascada HACIA LA PUENTE: borrar la mezcla borra solo sus filas de materias.
            // Nunca toca Subject, Topic ni Card (la mezcla es solo un preset).
            mezcla.HasMany(m => m.Subjects)
                  .WithOne(ms => ms.ReviewMix)
                  .HasForeignKey(ms => ms.ReviewMixId)
                  .OnDelete(DeleteBehavior.Cascade);
            // A1b: temas de la mezcla, misma cascada hacia la puente al borrar la mezcla.
            mezcla.HasMany(m => m.Topics)
                  .WithOne(mt => mt.ReviewMix)
                  .HasForeignKey(mt => mt.ReviewMixId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReviewMixTopic>(puente =>
        {
            puente.ToTable("ReviewMixTopics");
            // Clave compuesta: el mismo tema no se repite dentro de una mezcla.
            puente.HasKey(mt => new { mt.ReviewMixId, mt.TopicId });
            // Cascada HACIA LA PUENTE desde Topic: al borrar un tema se borra su fila de la puente; la
            // mezcla sobrevive con un tema menos (spec scoped-review, "Tema borrado de una mezcla").
            puente.HasOne(mt => mt.Topic)
                  .WithMany()
                  .HasForeignKey(mt => mt.TopicId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReviewMixSubject>(puente =>
        {
            puente.ToTable("ReviewMixSubjects");
            // Clave compuesta: la misma materia no puede repetirse dentro de una mezcla.
            puente.HasKey(ms => new { ms.ReviewMixId, ms.SubjectId });
            // Cascada HACIA LA PUENTE desde Subject: al borrar una materia se borra su fila de
            // la puente, así no quedan ids colgados. La mezcla sobrevive con una materia menos.
            puente.HasOne(ms => ms.Subject)
                  .WithMany()
                  .HasForeignKey(ms => ms.SubjectId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }

    /// <summary>
    /// CONCEPTO: convenciones de modelo (pre-convention configuration) + ValueConverter.
    /// Una regla que aplica a TODAS las propiedades de un tipo se declara una sola vez
    /// aquí, en lugar de repetir <c>HasConversion</c> en cada entidad.
    ///
    /// POR QUÉ (polish-ui-and-ux, design D2): todas las entidades guardan instantes UTC
    /// (<c>DateTime.UtcNow</c>), pero SQLite no guarda la zona y EF los devolvía con
    /// <c>DateTimeKind.Unspecified</c>. Sin la marca, System.Text.Json los serializaba
    /// sin <c>Z</c> y el navegador los leía como hora LOCAL (una nota de las 20:30 en
    /// UTC-4 aparecía con la fecha del día siguiente). Marcar el Kind al LEER corrige el
    /// origen: el JSON sale con <c>Z</c> y las comparaciones del servidor también son UTC.
    /// La escritura queda igual, así que no cambian ni el esquema ni los datos guardados.
    /// Los DTOs del puente usan DateTimeOffset/DateOnly: este conversor no los toca.
    /// </summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcKindDateTimeConverter>();
        // EF no invoca el conversor con null: la misma clase sirve para DateTime?.
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcKindDateTimeConverter>();
    }

    /// <summary>
    /// Escribe el valor tal cual y, al leer, lo marca como UTC (sin desplazar la hora).
    /// </summary>
    private sealed class UtcKindDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcKindDateTimeConverter()
            : base(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc)) { }
    }
}
