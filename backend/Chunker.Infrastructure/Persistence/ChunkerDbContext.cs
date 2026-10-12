using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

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
    public DbSet<PlanDiario> PlanDiarios => Set<PlanDiario>();
    public DbSet<PlanItem> PlanItems => Set<PlanItem>();
    public DbSet<Recordatorio> Recordatorios => Set<Recordatorio>();
    public DbSet<Pendiente> Pendientes => Set<Pendiente>();
    public DbSet<EventoCalendario> EventosCalendario => Set<EventoCalendario>();
    public DbSet<RondaPractica> RondasPractica => Set<RondaPractica>();
    public DbSet<RondaTema> RondaTemas => Set<RondaTema>();
    public DbSet<RespuestaRonda> RespuestasRonda => Set<RespuestaRonda>();

    /// <summary>
    /// CONCEPTO: Fluent API de EF Core.
    /// La configuración del esquema (longitudes, índices, relaciones, borrado
    /// en cascada) se declara AQUÍ y no con atributos sobre las entidades,
    /// para mantener el Domain libre de dependencias de EF (Clean Architecture).
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Email).IsRequired().HasMaxLength(200);
            user.Property(u => u.PasswordHash).IsRequired();
            user.Property(u => u.Nombre).IsRequired().HasMaxLength(100);
            // Índice ÚNICO: la BD misma impide dos cuentas con el mismo email,
            // incluso si la validación de la capa Application fallara (defensa
            // en profundidad).
            user.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Subject>(subject =>
        {
            subject.Property(s => s.Nombre).IsRequired().HasMaxLength(100);
            subject.Property(s => s.Descripcion).HasMaxLength(500);
            subject.Property(s => s.Color).HasMaxLength(7); // "#rrggbb"
            // Fase 8.1: enum como TEXTO (misma técnica que ModoSesion). Las
            // materias creadas antes de esta fase quedan en "Estudio" — que es
            // lo que realmente eran (ver el default de la migración).
            subject.Property(s => s.Tipo)
                   .HasConversion<string>()
                   .HasMaxLength(20);
        });

        modelBuilder.Entity<Topic>(topic =>
        {
            topic.Property(t => t.Nombre).IsRequired().HasMaxLength(100);
            // Relación 1:N con borrado en cascada: si se elimina la materia,
            // caen sus temas (y por cascada, las notas de esos temas).
            topic.HasOne(t => t.Subject)
                 .WithMany(s => s.Topics)
                 .HasForeignKey(t => t.SubjectId)
                 .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Note>(note =>
        {
            note.Property(n => n.Titulo).IsRequired().HasMaxLength(200);
            note.Property(n => n.Cuerpo).IsRequired();
            note.Property(n => n.ContentHash).HasMaxLength(64); // SHA-256 hex
            note.HasOne(n => n.Topic)
                .WithMany(t => t.Notes)
                .HasForeignKey(n => n.TopicId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EventoCalendario>(evento =>
        {
            evento.Property(e => e.GoogleEventId).IsRequired().HasMaxLength(200);
            // Índice ÚNICO: una tarjeta no puede tener dos eventos. Es la
            // garantía a nivel BD de que la sincronización no duplica.
            evento.HasIndex(e => e.CardId).IsUnique();
            evento.HasOne(e => e.Card)
                  .WithMany()
                  .HasForeignKey(e => e.CardId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Pendiente>(pendiente =>
        {
            pendiente.Property(p => p.Texto).IsRequired().HasMaxLength(300);
            // CASCADA con el tema: el pendiente PERTENECE a la tarea (no es una
            // referencia como las anclas de PlanItem/RondaTema).
            pendiente.HasOne(p => p.Topic)
                     .WithMany(t => t.Pendientes)
                     .HasForeignKey(p => p.TopicId)
                     .OnDelete(DeleteBehavior.Cascade);
            // SetNull con la sesión: es solo la TRAZA de en qué bloque nació.
            pendiente.HasOne(p => p.CreadoEnSesion)
                     .WithMany()
                     .HasForeignKey(p => p.CreadoEnSesionId)
                     .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PomodoroSession>(session =>
        {
            // Fase 8: campos del modo trabajo (nullable; estudio no los usa).
            session.Property(p => p.Objetivo).HasMaxLength(300);
            // Fase 12.1: sube de 2000 a 8000 porque ahora una sesión de ESTUDIO puede
            // cerrarse pegando una guía procedimental completa, no solo una línea de
            // cierre de Trabajo. Mismo tope que Card.Respuesta y RespuestaRonda.MiRespuesta.
            // En SQLite TEXT no tiene límite físico: esto es metadato + validación.
            session.Property(p => p.Bitacora).HasMaxLength(8000);

            // Fase 7.1: el modo se guarda como TEXTO ("Temporizador"/"Cronometro"),
            // misma técnica que los demás enums. Las filas históricas quedan en
            // el default del enum (Temporizador), que es lo que realmente eran.
            session.Property(p => p.Modo)
                   .HasConversion<string>()
                   .HasMaxLength(20);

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
            distraction.Property(d => d.Texto).IsRequired().HasMaxLength(300);
            distraction.HasOne(d => d.PomodoroSession)
                       .WithMany(p => p.Distractions)
                       .HasForeignKey(d => d.PomodoroSessionId)
                       .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Tag>(tag =>
        {
            tag.Property(t => t.Nombre).IsRequired().HasMaxLength(50);
            // Único: los tags se comparten entre notas, nunca se duplican.
            tag.HasIndex(t => t.Nombre).IsUnique();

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
                .WithMany(n => n.LinksSalientes)
                .HasForeignKey(l => l.FromNoteId)
                .OnDelete(DeleteBehavior.Cascade);
            link.HasOne(l => l.To)
                .WithMany(n => n.LinksEntrantes)
                .HasForeignKey(l => l.ToNoteId)
                .OnDelete(DeleteBehavior.Cascade);
            // No repetir el mismo enlace A→B dos veces (índice compuesto único).
            link.HasIndex(l => new { l.FromNoteId, l.ToNoteId }).IsUnique();
        });

        modelBuilder.Entity<Card>(card =>
        {
            card.Property(c => c.Pregunta).IsRequired().HasMaxLength(500);
            // Fase 6: subido de 2000 → 8000. Las respuestas "oficiales" de
            // bancos de entrevista pueden traer bloques de código y ser largas.
            // (SQLite no aplica el límite a nivel de columna; es metadato/validación.)
            card.Property(c => c.Respuesta).IsRequired().HasMaxLength(8000);
            // Fase 7.5: metáfora opcional (analogía corta, no un ensayo).
            card.Property(c => c.Metafora).HasMaxLength(2000);
            // Marker es propiedad CALCULADA (derivada del Id): se excluye del
            // esquema — no se guarda lo que se puede derivar.
            card.Ignore(c => c.Marker);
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
            schedule.Property(s => s.UltimoResultado).HasMaxLength(10);
            schedule.HasOne(s => s.Card)
                    .WithOne(c => c.Schedule)
                    .HasForeignKey<ReviewSchedule>(s => s.CardId)
                    .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReviewLog>(log =>
        {
            log.Property(l => l.Calificacion).IsRequired().HasMaxLength(10);
            log.HasOne(l => l.Card)
               .WithMany(c => c.Logs)
               .HasForeignKey(l => l.CardId)
               .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VideoReference>(video =>
        {
            video.Property(v => v.Url).IsRequired().HasMaxLength(500);
            video.Property(v => v.Titulo).IsRequired().HasMaxLength(200);
            video.Property(v => v.Plataforma).HasMaxLength(50);
            // N:N gestionada por EF (misma técnica que NoteTags).
            video.HasMany(v => v.Notes)
                 .WithMany(n => n.Videos)
                 .UsingEntity("NoteVideoReferences");
        });

        modelBuilder.Entity<ImportLog>(import =>
        {
            import.Property(i => i.ArchivoNombre).IsRequired().HasMaxLength(300);
        });

        modelBuilder.Entity<PlanDiario>(plan =>
        {
            // 1 plan por día: el índice único sobre Fecha lo garantiza a nivel BD
            // (misma técnica que el email único de User).
            plan.HasIndex(p => p.Fecha).IsUnique();
            plan.HasMany(p => p.Items)
                .WithOne(i => i.PlanDiario)
                .HasForeignKey(i => i.PlanDiarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Recordatorio>(rec =>
        {
            // El enum se guarda como TEXTO ("RepasoNocturno") en vez de int:
            // legible en la BD y robusto si se reordena el enum (misma idea que
            // guardar la calificación de repaso como string).
            rec.Property(r => r.Tipo)
               .HasConversion<string>()
               .HasMaxLength(20);
            // A lo sumo un recordatorio por tipo.
            rec.HasIndex(r => r.Tipo).IsUnique();
        });

        modelBuilder.Entity<PlanItem>(item =>
        {
            item.Property(i => i.Texto).IsRequired().HasMaxLength(200);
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

        modelBuilder.Entity<RondaPractica>(ronda =>
        {
            // El enum se guarda como TEXTO ("PorTema"/"Intercalada"/"Turbo"):
            // legible en la BD y robusto si se reordena el enum (misma técnica
            // que Recordatorio.Tipo).
            ronda.Property(r => r.Modo)
                 .HasConversion<string>()
                 .HasMaxLength(20);

            // Cascada: borrar la ronda borra sus anclas de tema y sus respuestas.
            ronda.HasMany(r => r.Temas)
                 .WithOne(t => t.RondaPractica)
                 .HasForeignKey(t => t.RondaPracticaId)
                 .OnDelete(DeleteBehavior.Cascade);
            ronda.HasMany(r => r.Respuestas)
                 .WithOne(x => x.RondaPractica)
                 .HasForeignKey(x => x.RondaPracticaId)
                 .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RondaTema>(tema =>
        {
            // Ancla OPCIONAL con SetNull: borrar el tema no destruye la ronda
            // histórica (mismo criterio que PlanItem).
            tema.HasOne(t => t.Topic)
                .WithMany()
                .HasForeignKey(t => t.TopicId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<RespuestaRonda>(resp =>
        {
            // Mi respuesta puede ser larga (respuestas abiertas de entrevista).
            resp.Property(r => r.MiRespuesta).HasMaxLength(8000);
            // Auto-marcado opcional, como texto ("Saque"/"Falle").
            resp.Property(r => r.Resultado)
                .HasConversion<string>()
                .HasMaxLength(10);
            // Fase 11.2: la nota al vuelo de qué está mal. Corta a propósito.
            resp.Property(r => r.Observacion).HasMaxLength(500);
            // CardId OPCIONAL con SetNull: borrar la tarjeta no borra mi
            // respuesta histórica.
            resp.HasOne(r => r.Card)
                .WithMany()
                .HasForeignKey(r => r.CardId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
