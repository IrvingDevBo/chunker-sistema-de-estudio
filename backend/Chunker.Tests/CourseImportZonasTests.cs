using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Tests.Fakes;

namespace Chunker.Tests;

/// <summary>
/// Pasada de bordes (polish-ui-and-ux, tarea 1.5): el primer repaso de un curso importado cae
/// en la medianoche LOCAL de D+1 expresada en UTC, para zonas al este y al oeste de UTC y
/// con cambio de horario (DST). Las zonas se construyen a mano (no dependen del SO ni de la
/// zona de la máquina que corre la suite).
/// </summary>
public class CourseImportZonasTests
{
    private static TimeZoneInfo Zona(string id, double horas) =>
        TimeZoneInfo.CreateCustomTimeZone(id, TimeSpan.FromHours(horas), id, id);

    // Zona tipo "EE.UU. Este" de 2026: UTC-5 en invierno, UTC-4 desde el 8-mar 02:00 hasta el 1-nov 02:00.
    private static TimeZoneInfo ZonaConDst()
    {
        var regla = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            new DateTime(2024, 1, 1), new DateTime(2026, 12, 31), TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 8),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 2, 0, 0), 11, 1));
        return TimeZoneInfo.CreateCustomTimeZone("[TEST] DST", TimeSpan.FromHours(-5), "[TEST] DST", "[TEST] DST", "[TEST] DST DST", new[] { regla });
    }

    private static async Task<DateTime> PrimerRepasoAsync(TimeZoneInfo zona, string fechaEstudio)
    {
        var schedules = new FakeRepository<ReviewSchedule>();
        var servicio = new CourseImportService(
            new FakeRepository<Subject>(), new FakeRepository<Topic>(), new FakeRepository<Note>(),
            new FakeRepository<Card>(), schedules, new FakeUnitOfWork(), zona);
        var md =
            "---\nmateria: [TEST] Zonas\ntipo: Estudio\n" + $"fecha-estudio: {fechaEstudio}\n---\n" +
            "## Tema: Único\n### Nota: Única\nCuerpo.\n#flashcards\n¿Pregunta? :: Respuesta\n";
        await servicio.ImportCourseAsync(md);
        return Assert.Single(schedules.Items).NextReview;
    }

    [Theory]
    [InlineData(10.0, "2026-10-24", "2026-10-24T14:00:00")]   // UTC+10: medianoche local de D+1 = 14:00Z de D
    [InlineData(5.5, "2026-10-24", "2026-10-24T18:30:00")]    // UTC+5:30 (fracción de hora)
    [InlineData(-4.0, "2026-10-24", "2026-10-25T04:00:00")]   // UTC-4
    [InlineData(-12.0, "2026-10-24", "2026-10-25T12:00:00")]  // UTC-12 extremo
    [InlineData(14.0, "2026-10-24", "2026-10-24T10:00:00")]   // UTC+14 extremo
    [InlineData(0.0, "2026-10-24", "2026-10-25T00:00:00")]    // UTC
    public async Task Medianoche_Local_De_D_Mas_1_En_Utc_Para_Zonas_Fijas(double horas, string d, string esperadoUtc)
    {
        var r = await PrimerRepasoAsync(Zona("[TEST] fija", horas), d);

        Assert.Equal(DateTime.Parse(esperadoUtc), r);
        Assert.Equal(DateTimeKind.Utc, r.Kind);
    }

    [Fact]
    public async Task Fin_De_Mes_Y_De_Año_Avanzan_Bien_El_Dia_Siguiente()
    {
        Assert.Equal(new DateTime(2026, 1, 1, 4, 0, 0), await PrimerRepasoAsync(Zona("[TEST] -4", -4), "2025-12-31"));
        Assert.Equal(new DateTime(2024, 2, 29, 4, 0, 0), await PrimerRepasoAsync(Zona("[TEST] -4", -4), "2024-02-28")); // bisiesto
    }

    [Fact]
    public async Task Dst_Otono_Medianoche_Antes_Y_Despues_Del_Cambio_Usa_El_Desplazamiento_De_Ese_Dia()
    {
        var z = ZonaConDst();
        // D = 31-oct => D+1 = 1-nov 00:00 todavía en horario de verano (UTC-4) => 04:00Z.
        Assert.Equal(new DateTime(2025, 11, 1, 4, 0, 0), await PrimerRepasoAsync(z, "2025-10-31"));
        // D = 1-nov => D+1 = 2-nov 00:00 ya en invierno (UTC-5) => 05:00Z.
        Assert.Equal(new DateTime(2025, 11, 2, 5, 0, 0), await PrimerRepasoAsync(z, "2025-11-01"));
    }

    [Fact]
    public async Task Dst_Primavera_Medianoche_Antes_Y_Despues_Del_Cambio()
    {
        var z = ZonaConDst();
        // D = 7-mar => D+1 = 8-mar 00:00 aún invierno (UTC-5) => 05:00Z.
        Assert.Equal(new DateTime(2026, 3, 8, 5, 0, 0), await PrimerRepasoAsync(z, "2026-03-07"));
        // D = 8-mar => D+1 = 9-mar 00:00 ya verano (UTC-4) => 04:00Z.
        Assert.Equal(new DateTime(2026, 3, 9, 4, 0, 0), await PrimerRepasoAsync(z, "2026-03-08"));
    }

    [Fact]
    public async Task Zona_Donde_La_Medianoche_No_Existe_No_Rompe_La_Importacion()
    {
        // Algunas zonas (p. ej. Cuba, Chile) adelantan el reloj a las 00:00, así que la
        // medianoche local de ese día NO existe y TimeZoneInfo.ConvertTimeToUtc lanza
        // ArgumentException con una hora "inválida". Una importación no debe caerse por eso.
        var regla = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            new DateTime(2024, 1, 1), new DateTime(2026, 12, 31), TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 0, 0, 0), 10, 25),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 0, 0, 0), 12, 20));
        var zona = TimeZoneInfo.CreateCustomTimeZone("[TEST] salto", TimeSpan.FromHours(-5), "[TEST] salto", "[TEST] salto", "[TEST] salto DST", new[] { regla });
        Assert.True(zona.IsInvalidTime(new DateTime(2026, 10, 25, 0, 0, 0)), "precondición: la medianoche del 25-oct no existe");

        var r = await PrimerRepasoAsync(zona, "2026-10-24");

        // Cualquier instante dentro de la primera hora válida del 25-oct local (01:00 UTC-4 = 05:00Z) es aceptable.
        Assert.InRange(r, new DateTime(2026, 10, 25, 4, 0, 0), new DateTime(2026, 10, 25, 6, 0, 0));
    }
}
