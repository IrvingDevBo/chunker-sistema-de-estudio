using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CARACTERIZACIÓN de Sm2Scheduler: documentan lo que el código
/// produce HOY, no una especificación de lo que "debería" producir. Donde el
/// valor sorprende, el comentario "caracteriza:" explica por qué es ese y no
/// otro, sin corregir la implementación.
/// </summary>
public class Sm2SchedulerTests
{
    private static readonly DateTime Ahora = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    // ---------- CrearInicial ----------

    [Fact]
    public void CrearInicial_Devuelve_Agenda_Con_Valores_Semilla()
    {
        var antes = DateTime.UtcNow;
        var cardId = Guid.NewGuid();

        var s = Sm2Scheduler.CrearInicial(cardId);

        var despues = DateTime.UtcNow;

        Assert.NotEqual(Guid.Empty, s.Id);
        Assert.Equal(cardId, s.CardId);
        Assert.Equal(0, s.Intervalo);
        Assert.Equal(2.5, s.EaseFactor, 2);
        Assert.Equal(0, s.Repeticiones);
        Assert.Null(s.UltimoResultado);
        // ProximoRepaso = DateTime.UtcNow en el momento de la llamada (tarjeta
        // nueva entra "para hoy"); se verifica el rango en vez de un literal.
        Assert.InRange(s.ProximoRepaso, antes, despues);
    }

    // ---------- Aplicar: OtraVez ----------

    [Fact]
    public void Aplicar_OtraVez_Resetea_Repeticiones_E_Intervalo_Y_Vuelve_Hoy()
    {
        var s = Sm2Scheduler.CrearInicial(Guid.NewGuid());
        s.Repeticiones = 3;
        s.Intervalo = 15;
        s.EaseFactor = 2.5;

        Sm2Scheduler.Aplicar(s, Calificacion.OtraVez, Ahora);

        Assert.Equal(0, s.Repeticiones);
        Assert.Equal(0, s.Intervalo);
        Assert.Equal(2.3, s.EaseFactor, 2); // 2.5 - 0.20
        Assert.Equal(Ahora, s.ProximoRepaso);
        Assert.Equal("otraVez", s.UltimoResultado);
    }

    [Fact]
    public void Aplicar_OtraVez_Repetido_Tiene_Piso_De_Ease_1_3()
    {
        var s = Sm2Scheduler.CrearInicial(Guid.NewGuid()); // EaseFactor = 2.5

        // 2.5 -> 2.3 -> 2.1 -> 1.9 -> 1.7 -> 1.5 -> 1.3 (6ta vez ya toca el piso)
        for (var i = 0; i < 6; i++)
        {
            Sm2Scheduler.Aplicar(s, Calificacion.OtraVez, Ahora);
        }

        Assert.Equal(1.3, s.EaseFactor, 2);

        // una 7ma falla intentaría bajar a 1.1, pero el piso lo retiene en 1.3
        Sm2Scheduler.Aplicar(s, Calificacion.OtraVez, Ahora);

        Assert.Equal(1.3, s.EaseFactor, 2);
    }

    // ---------- Aplicar: Dificil ----------

    [Fact]
    public void Aplicar_Dificil_Desde_Intervalo_Cero_Da_Intervalo_1()
    {
        var s = Sm2Scheduler.CrearInicial(Guid.NewGuid()); // Intervalo = 0, Ease = 2.5

        Sm2Scheduler.Aplicar(s, Calificacion.Dificil, Ahora);

        // caracteriza: Max(1, Intervalo=0) = 1; 1 * 1.2 = 1.2; round(1.2) = 1;
        // Max(1,1) = 1. Con intervalo inicial 0, "difícil" no lo mueve más
        // allá de 1 día pese a multiplicar por 1.2.
        Assert.Equal(1, s.Intervalo);
        Assert.Equal(1, s.Repeticiones);
        Assert.Equal(2.35, s.EaseFactor, 2); // 2.5 - 0.15
        Assert.Equal(Ahora.AddDays(1), s.ProximoRepaso);
        Assert.Equal("dificil", s.UltimoResultado);
    }

    [Fact]
    public void Aplicar_Dificil_Desde_Intervalo_Mayor_Crece_Por_1_2()
    {
        var s = Sm2Scheduler.CrearInicial(Guid.NewGuid());
        s.Intervalo = 5;
        s.EaseFactor = 2.5;

        Sm2Scheduler.Aplicar(s, Calificacion.Dificil, Ahora);

        // 5 * 1.2 = 6.0 -> round = 6
        Assert.Equal(6, s.Intervalo);
        Assert.Equal(2.35, s.EaseFactor, 2);
        Assert.Equal(Ahora.AddDays(6), s.ProximoRepaso);
    }

    // ---------- Aplicar: Bien ----------

    [Fact]
    public void Aplicar_Bien_Encadenado_Usa_1_6_Y_Luego_Intervalo_Por_Ease()
    {
        var s = Sm2Scheduler.CrearInicial(Guid.NewGuid()); // EaseFactor = 2.5

        Sm2Scheduler.Aplicar(s, Calificacion.Bien, Ahora); // 1ra vez
        Assert.Equal(1, s.Intervalo);
        Assert.Equal(1, s.Repeticiones);
        Assert.Equal(2.5, s.EaseFactor, 2); // "Bien" no toca el ease
        Assert.Equal("bien", s.UltimoResultado);

        Sm2Scheduler.Aplicar(s, Calificacion.Bien, Ahora); // 2da vez
        Assert.Equal(6, s.Intervalo);
        Assert.Equal(2, s.Repeticiones);
        Assert.Equal(2.5, s.EaseFactor, 2);

        Sm2Scheduler.Aplicar(s, Calificacion.Bien, Ahora); // 3ra vez: round(6 * 2.5)
        Assert.Equal(15, s.Intervalo);
        Assert.Equal(3, s.Repeticiones);
        Assert.Equal(2.5, s.EaseFactor, 2);
        Assert.Equal(Ahora.AddDays(15), s.ProximoRepaso);
    }

    // ---------- Aplicar: Facil ----------

    [Fact]
    public void Aplicar_Facil_Encadenado_Usa_2_8_Y_Luego_Intervalo_Por_Ease_Por_1_3_Y_Sube_Ease()
    {
        var s = Sm2Scheduler.CrearInicial(Guid.NewGuid()); // EaseFactor = 2.5

        Sm2Scheduler.Aplicar(s, Calificacion.Facil, Ahora); // 1ra vez
        Assert.Equal(2, s.Intervalo);
        Assert.Equal(1, s.Repeticiones);
        Assert.Equal(2.65, s.EaseFactor, 2); // 2.5 + 0.15
        Assert.Equal("facil", s.UltimoResultado);

        Sm2Scheduler.Aplicar(s, Calificacion.Facil, Ahora); // 2da vez
        Assert.Equal(8, s.Intervalo);
        Assert.Equal(2, s.Repeticiones);
        Assert.Equal(2.80, s.EaseFactor, 2); // 2.65 + 0.15

        Sm2Scheduler.Aplicar(s, Calificacion.Facil, Ahora); // 3ra vez: round(8 * 2.80 * 1.3)
        Assert.Equal(29, s.Intervalo); // 8 * 2.80 = 22.4; * 1.3 = 29.12 -> round = 29
        Assert.Equal(3, s.Repeticiones);
        Assert.Equal(2.95, s.EaseFactor, 2); // 2.80 + 0.15
        Assert.Equal(Ahora.AddDays(29), s.ProximoRepaso);
    }

    // ---------- ACadena / Parsear ----------

    [Theory]
    [InlineData(Calificacion.OtraVez, "otraVez")]
    [InlineData(Calificacion.Dificil, "dificil")]
    [InlineData(Calificacion.Bien, "bien")]
    [InlineData(Calificacion.Facil, "facil")]
    public void ACadena_Mapea_Cada_Calificacion_A_Su_Texto(Calificacion c, string esperado)
    {
        Assert.Equal(esperado, Sm2Scheduler.ACadena(c));
    }

    [Theory]
    [InlineData("otraVez", Calificacion.OtraVez)]
    [InlineData("dificil", Calificacion.Dificil)]
    [InlineData("bien", Calificacion.Bien)]
    [InlineData("facil", Calificacion.Facil)]
    public void Parsear_Mapea_Texto_Valido_A_Calificacion(string texto, Calificacion esperado)
    {
        Assert.Equal(esperado, Sm2Scheduler.Parsear(texto));
    }

    [Theory]
    [InlineData("")]
    [InlineData("otravez")] // caracteriza: el parseo es sensible a mayúsculas/minúsculas
    [InlineData("OTRAVEZ")]
    [InlineData("facilisimo")]
    [InlineData(" bien")]
    public void Parsear_Texto_Invalido_Devuelve_Null(string texto)
    {
        Assert.Null(Sm2Scheduler.Parsear(texto));
    }
}
