using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Tests.Fakes;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Idempotencia del envío al vault (change add-vault-export, tarea 4.5). Se prueba
/// <see cref="VaultExportService.ExportAsync"/> contra dobles en memoria: el escritor de archivos,
/// el repositorio de filas <see cref="Domain.Entities.VaultExport"/> y las notas.
///
/// Reglas que cubren estos tests:
/// - El primer envío escribe el archivo y crea la fila de rastreo.
/// - Reexportar sin cambios NO reescribe (el hash coincide).
/// - Reexportar con cambios reescribe con el MISMO origin_id.
/// - Si el título cambia, escribe el nombre nuevo y limpia el archivo viejo; si el vault ya lo
///   había movido, no falla.
/// </summary>
public class VaultExportIdempotenciaTests
{
    private static readonly DateTime Ahora = new(2026, 10, 21, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Despues = new(2026, 10, 22, 10, 0, 0, DateTimeKind.Utc);

    private sealed class Escenario
    {
        public required FakeNoteRepository Notas { get; init; }
        public required FakeVaultExportRepository Exportaciones { get; init; }
        public required FakeVaultWriter Vault { get; init; }
        public required FakeUnitOfWork UnitOfWork { get; init; }
        public required VaultExportService Servicio { get; init; }
    }

    private static Escenario CrearEscenario()
    {
        var notas = new FakeNoteRepository();
        var exportaciones = new FakeVaultExportRepository();
        var vault = new FakeVaultWriter();
        var unitOfWork = new FakeUnitOfWork();
        return new Escenario
        {
            Notas = notas,
            Exportaciones = exportaciones,
            Vault = vault,
            UnitOfWork = unitOfWork,
            Servicio = new VaultExportService(notas, exportaciones, vault, unitOfWork),
        };
    }

    // Nota verificada (tarjeta aprobada) lista para exportar. El Id se fija para poder afirmar el origin_id.
    private static Note CrearNotaVerificada(Guid id, string titulo = "Hooks de React", string cuerpo = "Cuerpo original.")
    {
        var subject = new Subject { Id = Guid.NewGuid(), Name = "Frontend" };
        var topic = new Topic { Id = Guid.NewGuid(), Name = "React", Subject = subject };
        var nota = new Note
        {
            Id = id,
            Title = titulo,
            Body = cuerpo,
            Topic = topic,
            CreatedAt = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc),
        };
        nota.Cards.Add(new Card
        {
            Id = Guid.NewGuid(),
            Question = "¿Qué es un hook?",
            Answer = "Una función que engancha estado.",
            ApprovedAt = new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc),
        });
        return nota;
    }

    [Fact]
    public async Task Primer_Envio_Escribe_El_Archivo_Y_Crea_La_Fila_De_Rastreo()
    {
        // QUÉ: primer envío. POR QUÉ: sin fila, la siguiente reexportación no sabría qué se envió.
        var e = CrearEscenario();
        var id = Guid.NewGuid();
        var nota = CrearNotaVerificada(id);
        e.Notas.Items.Add(nota);

        var resultado = await e.Servicio.ExportAsync(id, Ahora);

        Assert.Equal(VaultExportOutcome.Written, resultado);
        Assert.Single(e.Vault.Escrituras);
        Assert.Equal(VaultSourceWriter.FileName(nota), e.Vault.Escrituras[0]);
        Assert.Equal(VaultSourceWriter.Generate(nota), e.Vault.Archivos[VaultSourceWriter.FileName(nota)]);

        var fila = Assert.Single(e.Exportaciones.Items);
        Assert.Equal("recalled-chunk", fila.SourceKind);
        Assert.Equal(id, fila.SourceId);
        Assert.Equal($"chunker-{id}", fila.OriginId);
        Assert.Equal(VaultExportService.ComputeExportHash(nota), fila.ExportHash);
        Assert.Equal(VaultSourceWriter.FileName(nota), fila.FileName);
        Assert.Equal(Ahora, fila.ExportedAt);
    }

    [Fact]
    public async Task Reexportar_Sin_Cambios_No_Reescribe_El_Archivo()
    {
        // QUÉ: idempotencia. POR QUÉ: reescribir un archivo idéntico gasta trabajo del vault y
        // ensucia su historial sin aportar nada.
        var e = CrearEscenario();
        var id = Guid.NewGuid();
        e.Notas.Items.Add(CrearNotaVerificada(id));
        await e.Servicio.ExportAsync(id, Ahora);

        var resultado = await e.Servicio.ExportAsync(id, Despues);

        Assert.Equal(VaultExportOutcome.Unchanged, resultado);
        Assert.Single(e.Vault.Escrituras);
        Assert.Empty(e.Vault.Borrados);
        Assert.Single(e.Exportaciones.Items);
        // La fecha del último envío NO avanza si no hubo envío.
        Assert.Equal(Ahora, e.Exportaciones.Items[0].ExportedAt);
    }

    [Fact]
    public async Task Reexportar_Con_Cambios_Reescribe_Con_El_Mismo_Origin_Id()
    {
        // QUÉ: contenido cambiado → reescritura. POR QUÉ: el vault debe ver la versión actual,
        // y el origin_id no cambia para que siga siendo el mismo artefacto.
        var e = CrearEscenario();
        var id = Guid.NewGuid();
        var nota = CrearNotaVerificada(id);
        e.Notas.Items.Add(nota);
        await e.Servicio.ExportAsync(id, Ahora);
        var hashAnterior = e.Exportaciones.Items[0].ExportHash;

        nota.Body = "Cuerpo corregido.";
        var resultado = await e.Servicio.ExportAsync(id, Despues);

        Assert.Equal(VaultExportOutcome.Written, resultado);
        Assert.Equal(2, e.Vault.Escrituras.Count);
        Assert.Contains("Cuerpo corregido.", e.Vault.Archivos[VaultSourceWriter.FileName(nota)]);
        Assert.Empty(e.Vault.Borrados);

        var fila = Assert.Single(e.Exportaciones.Items);
        Assert.Equal($"chunker-{id}", fila.OriginId);
        Assert.NotEqual(hashAnterior, fila.ExportHash);
        Assert.Equal(Despues, fila.ExportedAt);
    }

    [Fact]
    public async Task Cambiar_El_Titulo_Escribe_El_Nombre_Nuevo_Y_Limpia_El_Viejo()
    {
        // QUÉ: el nombre del archivo deriva del título. POR QUÉ: si no limpiáramos, quedarían dos
        // archivos con el mismo origin_id en la carpeta de entrada.
        var e = CrearEscenario();
        var id = Guid.NewGuid();
        var nota = CrearNotaVerificada(id, titulo: "Hooks de React");
        e.Notas.Items.Add(nota);
        await e.Servicio.ExportAsync(id, Ahora);
        var nombreViejo = VaultSourceWriter.FileName(nota);

        nota.Title = "Hooks en React";
        var resultado = await e.Servicio.ExportAsync(id, Despues);

        var nombreNuevo = VaultSourceWriter.FileName(nota);
        Assert.Equal(VaultExportOutcome.Written, resultado);
        Assert.NotEqual(nombreViejo, nombreNuevo);
        Assert.True(e.Vault.Archivos.ContainsKey(nombreNuevo));
        Assert.False(e.Vault.Archivos.ContainsKey(nombreViejo));
        Assert.Equal(new[] { nombreViejo }, e.Vault.Borrados);
        Assert.Equal(nombreNuevo, Assert.Single(e.Exportaciones.Items).FileName);
    }

    [Fact]
    public async Task Cambiar_El_Titulo_Tolera_Que_El_Archivo_Viejo_Ya_No_Exista()
    {
        // QUÉ: limpieza best-effort. POR QUÉ: el vault pudo haber procesado y movido el archivo
        // anterior; esa ausencia no es un error y no debe impedir depositar la versión nueva.
        var e = CrearEscenario();
        var id = Guid.NewGuid();
        var nota = CrearNotaVerificada(id, titulo: "Hooks de React");
        e.Notas.Items.Add(nota);
        await e.Servicio.ExportAsync(id, Ahora);
        var nombreViejo = VaultSourceWriter.FileName(nota);
        e.Vault.Archivos.Remove(nombreViejo); // el vault ya lo movió

        nota.Title = "Hooks en React";
        var resultado = await e.Servicio.ExportAsync(id, Despues);

        Assert.Equal(VaultExportOutcome.Written, resultado);
        Assert.True(e.Vault.Archivos.ContainsKey(VaultSourceWriter.FileName(nota)));
    }

    [Fact]
    public async Task Nota_No_Verificada_No_Escribe_Nada_Ni_Crea_Fila()
    {
        // QUÉ: la compuerta corta antes de tocar el vault. POR QUÉ: material sin verificar no debe
        // salir ni dejar rastro de envío.
        var e = CrearEscenario();
        var id = Guid.NewGuid();
        var nota = CrearNotaVerificada(id);
        nota.Cards.Add(new Card { Id = Guid.NewGuid(), Question = "¿Pendiente?", Answer = "Aún no." });
        e.Notas.Items.Add(nota);

        var resultado = await e.Servicio.ExportAsync(id, Ahora);

        Assert.Equal(VaultExportOutcome.NotExportable, resultado);
        Assert.Empty(e.Vault.Escrituras);
        Assert.Empty(e.Exportaciones.Items);
    }
}
