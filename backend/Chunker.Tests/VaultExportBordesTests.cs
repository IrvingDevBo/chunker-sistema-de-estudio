using Chunker.Application.Common.Exceptions;
using Chunker.Application.Interfaces;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Tests.Fakes;

namespace Chunker.Tests;

/// <summary>
/// Casos borde del envío al vault (change add-vault-export, refuerzo del tester sobre
/// <see cref="VaultExportService.ExportAsync"/>). Cubren: reexportación tras un fallo de borrado
/// (best-effort), cambio de título en varios pasos, nota de referencia que solo cambia en campos
/// no emitidos, nota inexistente y, como caso ROJO, el cambio de clase (marcar una nota como
/// referencia después de exportarla).
/// </summary>
public class VaultExportBordesTests
{
    private static readonly DateTime Ahora = new(2026, 10, 21, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Despues = new(2026, 10, 22, 10, 0, 0, DateTimeKind.Utc);

    private sealed class Escenario
    {
        public required FakeNoteRepository Notas { get; init; }
        public required FakeVaultExportRepository Exportaciones { get; init; }
        public required FakeVaultWriter Vault { get; init; }
        public required VaultExportService Servicio { get; init; }
    }

    private static Escenario CrearEscenario(IVaultWriter? vault = null, FakeVaultWriter? vaultFake = null)
    {
        var notas = new FakeNoteRepository();
        var exportaciones = new FakeVaultExportRepository();
        var fake = vaultFake ?? new FakeVaultWriter();
        var unitOfWork = new FakeUnitOfWork();
        return new Escenario
        {
            Notas = notas,
            Exportaciones = exportaciones,
            Vault = fake,
            Servicio = new VaultExportService(notas, exportaciones, vault ?? fake, unitOfWork),
        };
    }

    // Doble de IVaultWriter cuyo borrado SIEMPRE falla (devuelve false y no quita nada). Simula un
    // archivo bloqueado por el vault o sin permisos: la limpieza es best-effort y no debe romper el envío.
    private sealed class VaultQueNoPuedeBorrar : IVaultWriter
    {
        public FakeVaultWriter Interno { get; } = new();

        public Task WriteAtomicAsync(string fileName, string content, CancellationToken ct = default) =>
            Interno.WriteAtomicAsync(fileName, content, ct);

        public Task<bool> TryDeleteAsync(string fileName, CancellationToken ct = default)
        {
            Interno.Borrados.Add(fileName);
            return Task.FromResult(false);
        }
    }

    private static Note CrearNotaVerificada(Guid id, string titulo = "Hooks de React")
    {
        var subject = new Subject { Id = Guid.NewGuid(), Name = "Frontend" };
        var topic = new Topic { Id = Guid.NewGuid(), Name = "React", Subject = subject };
        var nota = new Note
        {
            Id = id,
            Title = titulo,
            Body = "Cuerpo original.",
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
    public async Task Si_Borrar_El_Archivo_Viejo_Falla_La_Reexportacion_Igual_Escribe_El_Nuevo()
    {
        // QUÉ: TryDelete devuelve false. POR QUÉ: la limpieza es best-effort; un fallo ahí no debe
        // impedir depositar la versión nueva ni dejar la fila a medias.
        var vaultQueFalla = new VaultQueNoPuedeBorrar();
        var e = CrearEscenario(vault: vaultQueFalla, vaultFake: vaultQueFalla.Interno);
        var id = Guid.NewGuid();
        var nota = CrearNotaVerificada(id, titulo: "Hooks de React");
        e.Notas.Items.Add(nota);
        await e.Servicio.ExportAsync(id, Ahora);

        nota.Title = "Hooks en React";
        var resultado = await e.Servicio.ExportAsync(id, Despues);

        Assert.Equal(VaultExportOutcome.Written, resultado);
        Assert.True(e.Vault.Archivos.ContainsKey("Hooks en React (source).md"));
    }

    [Fact]
    public async Task Tras_Un_Borrado_Fallido_La_Fila_Apunta_Al_Nombre_Nuevo()
    {
        // QUÉ: la fila de rastreo se actualiza aunque el borrado haya fallado. POR QUÉ: si la fila
        // siguiera apuntando al nombre viejo, la siguiente reexportación volvería a intentar borrarlo
        // para siempre y el estado de la nota quedaría ligado a un archivo que ya no es el suyo.
        var vaultQueFalla = new VaultQueNoPuedeBorrar();
        var e = CrearEscenario(vault: vaultQueFalla, vaultFake: vaultQueFalla.Interno);
        var id = Guid.NewGuid();
        var nota = CrearNotaVerificada(id, titulo: "Hooks de React");
        e.Notas.Items.Add(nota);
        await e.Servicio.ExportAsync(id, Ahora);

        nota.Title = "Hooks en React";
        await e.Servicio.ExportAsync(id, Despues);

        Assert.Equal("Hooks en React (source).md", Assert.Single(e.Exportaciones.Items).FileName);
    }

    [Fact]
    public async Task Reexportar_Sin_Cambios_Tras_Un_Borrado_Fallido_No_Vuelve_A_Borrar_Ni_Escribir()
    {
        // QUÉ: después del fallo, una reexportación sin cambios es Unchanged y NO toca el vault.
        // POR QUÉ: el duplicado que quedó es responsabilidad de Irving; Chunker no debe reintentar
        // ni reescribir en cada clic.
        var vaultQueFalla = new VaultQueNoPuedeBorrar();
        var e = CrearEscenario(vault: vaultQueFalla, vaultFake: vaultQueFalla.Interno);
        var id = Guid.NewGuid();
        var nota = CrearNotaVerificada(id, titulo: "Hooks de React");
        e.Notas.Items.Add(nota);
        await e.Servicio.ExportAsync(id, Ahora);
        nota.Title = "Hooks en React";
        await e.Servicio.ExportAsync(id, Despues);
        var escriturasAntes = e.Vault.Escrituras.Count;
        var borradosAntes = e.Vault.Borrados.Count;

        var resultado = await e.Servicio.ExportAsync(id, Despues.AddDays(1));

        Assert.Equal(VaultExportOutcome.Unchanged, resultado);
        Assert.Equal(escriturasAntes, e.Vault.Escrituras.Count);
        Assert.Equal(borradosAntes, e.Vault.Borrados.Count);
    }

    [Fact]
    public async Task Tres_Cambios_De_Titulo_Dejan_Solo_El_Ultimo_Archivo()
    {
        // QUÉ: "A" → "B" → "C". POR QUÉ: la fila debe seguir al nombre vigente en cada paso; si no,
        // el segundo cambio no encontraría "B" para limpiar y quedarían archivos huérfanos.
        var e = CrearEscenario();
        var id = Guid.NewGuid();
        var nota = CrearNotaVerificada(id, titulo: "Alfa");
        e.Notas.Items.Add(nota);
        await e.Servicio.ExportAsync(id, Ahora);
        nota.Title = "Beta";
        await e.Servicio.ExportAsync(id, Despues);
        nota.Title = "Gamma";

        await e.Servicio.ExportAsync(id, Despues.AddDays(1));

        Assert.Equal(new[] { "Gamma (source).md" }, e.Vault.Archivos.Keys.ToArray());
    }

    [Fact]
    public async Task Cambiar_Solo_El_Cuerpo_No_Toca_El_Nombre_Ni_Borra_Nada()
    {
        // QUÉ: mismo título, distinto cuerpo. POR QUÉ: si el nombre no cambió, no debe haber ningún
        // borrado; borrar el mismo nombre que acabamos de escribir dejaría el vault vacío.
        var e = CrearEscenario();
        var id = Guid.NewGuid();
        var nota = CrearNotaVerificada(id);
        e.Notas.Items.Add(nota);
        await e.Servicio.ExportAsync(id, Ahora);
        nota.Body = "Cuerpo editado.";

        var resultado = await e.Servicio.ExportAsync(id, Despues);

        Assert.Equal(VaultExportOutcome.Written, resultado);
        Assert.Empty(e.Vault.Borrados);
        Assert.Single(e.Vault.Archivos);
    }

    [Fact]
    public async Task Referencia_Con_Solo_Cambios_No_Emitidos_Responde_Sin_Cambios()
    {
        // QUÉ: una referencia exportada recibe una tarjeta APROBADA y una metáfora. POR QUÉ: como la
        // clase reference no emite Q&A ni metáfora, el envío no debe reescribir el archivo.
        var e = CrearEscenario();
        var id = Guid.NewGuid();
        var nota = CrearNotaVerificada(id);
        nota.IsReference = true;
        e.Notas.Items.Add(nota);
        await e.Servicio.ExportAsync(id, Ahora);
        nota.Metaphor = "Metáfora nueva.";
        nota.Cards.Add(new Card
        {
            Id = Guid.NewGuid(),
            Question = "¿Extra?",
            Answer = "Sí.",
            ApprovedAt = Ahora,
        });

        var resultado = await e.Servicio.ExportAsync(id, Despues);

        Assert.Equal(VaultExportOutcome.Unchanged, resultado);
        Assert.Single(e.Vault.Escrituras);
    }

    [Fact]
    public async Task Exportar_Nota_Inexistente_Lanza_NotFound_Y_No_Escribe()
    {
        // QUÉ: id que no existe. POR QUÉ: debe fallar explícitamente como "no encontrada", no
        // escribir un archivo vacío ni crear una fila de rastreo huérfana.
        var e = CrearEscenario();

        await Assert.ThrowsAsync<NotFoundException>(() => e.Servicio.ExportAsync(Guid.NewGuid(), Ahora));

        Assert.Empty(e.Vault.Escrituras);
        Assert.Empty(e.Exportaciones.Items);
    }

    [Fact]
    public async Task Nota_Sin_Materia_Se_Exporta_Como_Recalled_Chunk()
    {
        // QUÉ: nota sin Topic. POR QUÉ: la compuerta y la clase no dependen de la materia; la nota
        // debe exportarse igual, sin course_url.
        var e = CrearEscenario();
        var id = Guid.NewGuid();
        var nota = CrearNotaVerificada(id);
        nota.Topic = null;
        e.Notas.Items.Add(nota);

        var resultado = await e.Servicio.ExportAsync(id, Ahora);

        Assert.Equal(VaultExportOutcome.Written, resultado);
        var artefacto = Assert.Single(e.Vault.Archivos).Value;
        Assert.Contains("source_kind: recalled-chunk\n", artefacto);
        Assert.DoesNotContain("course_url:", artefacto);
    }

    [Fact]
    public async Task Marcar_Una_Nota_Ya_Exportada_Como_Referencia_Deja_Un_Solo_Archivo_Por_Origin_Id()
    {
        // QUÉ (CASO ROJO, posible BUG): una nota exportada como recalled-chunk se marca como
        // referencia y se reexporta. Hoy ExportAsync busca la fila con SourceKind = "reference", no la
        // encuentra, escribe "(reference).md" y crea una fila NUEVA; el "(source).md" anterior queda en
        // la carpeta con el mismo origin_id (chunker-<guid>). Expectativa de la spec: "un solo archivo
        // por origin_id" (Limpieza del depósito propio). Ver VaultExportService.cs (ExportAsync,
        // búsqueda por SourceKind y limpieza solo si fila is not null).
        var e = CrearEscenario();
        var id = Guid.NewGuid();
        var nota = CrearNotaVerificada(id, titulo: "Hooks de React");
        e.Notas.Items.Add(nota);
        await e.Servicio.ExportAsync(id, Ahora);

        nota.IsReference = true;
        await e.Servicio.ExportAsync(id, Despues);

        Assert.Single(e.Vault.Archivos);
        Assert.True(e.Vault.Archivos.ContainsKey("Hooks de React (reference).md"));
    }
}
