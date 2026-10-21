using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Estado de exportación por nota (change add-vault-export, tarea 4.7). Tres estados:
/// nunca exportada, exportada y al día, exportada con cambios pendientes. Se deriva de comparar el
/// hash ACTUAL de la nota contra el <see cref="VaultExport.ExportHash"/> del último envío.
///
/// POR QUÉ derivado y no guardado: el estado no es un dato que haya que mantener sincronizado a mano;
/// se calcula cada vez a partir de lo que de verdad cambió. Así no puede quedar desfasado.
/// </summary>
public class VaultExportEstadoTests
{
    private static Note CrearNota()
    {
        var nota = new Note
        {
            Id = Guid.Parse("66666666-0000-0000-0000-000000000001"),
            Title = "Hooks de React",
            Body = "Cuerpo original.",
            CreatedAt = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc),
        };
        nota.Cards.Add(new Card
        {
            Id = Guid.Parse("77777777-0000-0000-0000-000000000001"),
            Question = "¿Qué es un hook?",
            Answer = "Una función que engancha estado.",
            ApprovedAt = new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc),
        });
        return nota;
    }

    // Fila de rastreo como la dejaría un envío previo de esta nota.
    private static VaultExport FilaDeEnvio(Note nota) => new()
    {
        Id = Guid.NewGuid(),
        SourceKind = "recalled-chunk",
        SourceId = nota.Id,
        OriginId = $"chunker-{nota.Id}",
        ExportHash = VaultExportService.ComputeExportHash(nota),
        FileName = VaultSourceWriter.FileName(nota),
        ExportedAt = new DateTime(2026, 10, 21, 10, 0, 0, DateTimeKind.Utc),
    };

    [Fact]
    public void Sin_Fila_De_Envio_La_Nota_Esta_Nunca_Exportada()
    {
        var status = VaultExportService.GetStatus(CrearNota(), ultimoEnvio: null);

        Assert.Equal(VaultExportStatus.NeverExported, status);
    }

    [Fact]
    public void Con_Hash_Igual_Al_Ultimo_Envio_La_Nota_Esta_Al_Dia()
    {
        var nota = CrearNota();

        var status = VaultExportService.GetStatus(nota, FilaDeEnvio(nota));

        Assert.Equal(VaultExportStatus.UpToDate, status);
    }

    [Fact]
    public void Si_Cambio_El_Contenido_Desde_El_Ultimo_Envio_Hay_Cambios_Pendientes()
    {
        var nota = CrearNota();
        var fila = FilaDeEnvio(nota);
        nota.Body = "Cuerpo corregido después del envío.";

        var status = VaultExportService.GetStatus(nota, fila);

        Assert.Equal(VaultExportStatus.Changed, status);
    }

    [Fact]
    public void Editar_Una_Tarjeta_Despues_del_Envio_Deja_La_Nota_Con_Cambios_Pendientes()
    {
        // POR QUÉ: el hash cubre las tarjetas (tarea 4.3); una edición de respuesta debe verse
        // como "con cambios" en la lista, no pasar desapercibida.
        var nota = CrearNota();
        var fila = FilaDeEnvio(nota);
        nota.Cards.First().Answer = "Respuesta corregida.";

        var status = VaultExportService.GetStatus(nota, fila);

        Assert.Equal(VaultExportStatus.Changed, status);
    }
}
