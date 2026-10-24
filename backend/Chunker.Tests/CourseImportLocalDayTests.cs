using Chunker.Application.DTOs.Import;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Tests.Fakes;

namespace Chunker.Tests;

/// <summary>
/// Spec course-bulk-import (G3): "hoy" para decidir si `fecha-estudio` es futura es el
/// día LOCAL del usuario. Caso de la spec: en UTC-4, a las 21:00 locales, ya es mañana
/// en UTC; la fecha de HOY local se acepta y la de MAÑANA local se rechaza.
/// El reloj es fijo para que el caso sea determinista.
/// </summary>
public class CourseImportLocalDayTests
{
    private static readonly TimeZoneInfo UtcMenos4 =
        TimeZoneInfo.CreateCustomTimeZone("UTC-4", TimeSpan.FromHours(-4), "UTC-4", "UTC-4");

    // 21:00 locales del 24 de octubre = 01:00 UTC del 25.
    private static readonly DateTimeOffset Ahora = new(2026, 10, 25, 1, 0, 0, TimeSpan.Zero);

    private sealed class RelojFijo : TimeProvider
    {
        private readonly DateTimeOffset _ahora;
        public RelojFijo(DateTimeOffset ahora) => _ahora = ahora;
        public override DateTimeOffset GetUtcNow() => _ahora;
    }

    private static async Task<CourseImportSummaryDto> ImportarAsync(string fechaEstudio)
    {
        var servicio = new CourseImportService(
            new FakeRepository<Subject>(),
            new FakeRepository<Topic>(),
            new FakeRepository<Note>(),
            new FakeRepository<Card>(),
            new FakeRepository<ReviewSchedule>(),
            new FakeUnitOfWork(),
            UtcMenos4,
            new RelojFijo(Ahora));
        var md =
            "---\nmateria: [TEST] Fecha local\ntipo: Estudio\n" + $"fecha-estudio: {fechaEstudio}\n---\n" +
            "## Tema: Único\n### Nota: Única\nCuerpo.\n#flashcards\n¿Pregunta? :: Respuesta\n";
        return await servicio.ImportCourseAsync(md);
    }

    [Fact]
    public async Task Fecha_de_hoy_local_se_acepta_aunque_en_UTC_ya_sea_manana()
    {
        var resumen = await ImportarAsync("2026-10-24");

        Assert.Null(resumen.RejectionReason);
    }

    [Fact]
    public async Task Fecha_de_manana_local_se_rechaza_aunque_en_UTC_ya_sea_ese_mismo_dia()
    {
        var resumen = await ImportarAsync("2026-10-25");

        Assert.NotNull(resumen.RejectionReason);
        Assert.Equal(0, resumen.CardsCreated);
    }
}
