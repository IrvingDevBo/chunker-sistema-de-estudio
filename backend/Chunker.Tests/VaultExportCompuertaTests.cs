using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Compuerta de verificación del puente al vault (change add-vault-export, tarea 4.1).
/// Una nota solo es exportable cuando TODAS sus tarjetas están aprobadas (ApprovedAt con fecha).
/// Sin tarjetas también es exportable. Estos tests son puros: sin BD, sin disco, sin dobles.
/// </summary>
public class VaultExportCompuertaTests
{
    private static Note CrearNota(params DateTime?[] aprobaciones)
    {
        var nota = new Note
        {
            Id = Guid.NewGuid(),
            Title = "Hooks de React",
            Body = "Cuerpo dictado de memoria.",
            CreatedAt = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc),
        };

        foreach (var aprobadaEn in aprobaciones)
        {
            nota.Cards.Add(new Card
            {
                Id = Guid.NewGuid(),
                Question = "¿Pregunta?",
                Answer = "Respuesta",
                ApprovedAt = aprobadaEn,
            });
        }

        return nota;
    }

    [Fact]
    public void Todas_Las_Tarjetas_Aprobadas_Hace_La_Nota_Exportable()
    {
        // QUÉ: caso feliz de la compuerta. POR QUÉ: es la única vía para que el vault reciba
        // material verificado; si una nota aprobada quedara bloqueada, el puente no serviría.
        var nota = CrearNota(
            new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 10, 3, 0, 0, 0, DateTimeKind.Utc));

        Assert.True(VaultExportService.CanExport(nota));
    }

    [Fact]
    public void Nota_Sin_Tarjetas_Es_Exportable()
    {
        // QUÉ: "All" sobre una colección vacía es verdadero. POR QUÉ se fija en un test: una
        // nota de referencia suele no tener tarjetas y no debe quedar bloqueada por la compuerta.
        var nota = CrearNota();

        Assert.True(VaultExportService.CanExport(nota));
    }

    [Fact]
    public void Alguna_Tarjeta_Sin_Aprobar_Cierra_La_Compuerta()
    {
        // QUÉ: basta UNA tarjeta en práctica (ApprovedAt nulo) para no poder exportar.
        // POR QUÉ: material aún no verificado no debe salir hacia el Second Brain.
        var nota = CrearNota(
            new DateTime(2026, 10, 2, 0, 0, 0, DateTimeKind.Utc),
            null);

        Assert.False(VaultExportService.CanExport(nota));
    }
}
