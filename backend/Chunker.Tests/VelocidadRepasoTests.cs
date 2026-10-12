using System;
using System.Collections.Generic;
using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CARACTERIZACIÓN de VelocidadRepasoService.Calcular: documentan lo
/// que el código produce HOY, no una especificación de lo que "debería"
/// producir. Solo se ejercita la parte pura (recibe fechas ya ordenadas, no
/// toca BD ni usa DateTime.UtcNow). Fecha base fija para que los tests sean
/// deterministas.
/// </summary>
public class VelocidadRepasoTests
{
    private static readonly DateTime Base = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Arma una lista de fechas ascendentes a partir de la fecha base,
    /// sumando cada hueco en segundos de forma acumulativa.</summary>
    private static List<DateTime> FechasDesdeHuecos(params double[] huecosSeg)
    {
        var resultado = new List<DateTime> { Base };
        var actual = Base;
        foreach (var seg in huecosSeg)
        {
            actual = actual.AddSeconds(seg);
            resultado.Add(actual);
        }
        return resultado;
    }

    // ---------- Sin intervalos (0 o 1 fecha) -> respaldo ----------

    [Fact]
    public void Fechas_Vacias_Da_Respaldo_Con_Cero_Muestras()
    {
        var dto = VelocidadRepasoService.Calcular(new List<DateTime>());

        Assert.Equal(30, dto.SegundosPorTarjeta);
        Assert.Equal(0, dto.Muestras);
        Assert.Equal("respaldo", dto.Origen);
    }

    [Fact]
    public void Fechas_Con_Un_Solo_Elemento_Da_Respaldo_Con_Cero_Muestras()
    {
        var dto = VelocidadRepasoService.Calcular(new List<DateTime> { Base });

        Assert.Equal(30, dto.SegundosPorTarjeta);
        Assert.Equal(0, dto.Muestras);
        Assert.Equal("respaldo", dto.Origen);
    }

    // ---------- Filtro de huecos ----------

    [Fact]
    public void Hueco_Menor_A_Dos_Segundos_Se_Descarta()
    {
        // Un solo intervalo de 1s: por debajo de HuecoMinimoSeg=2, se descarta.
        var fechas = FechasDesdeHuecos(1);

        var dto = VelocidadRepasoService.Calcular(fechas);

        Assert.Equal(0, dto.Muestras);
        Assert.Equal("respaldo", dto.Origen);
    }

    [Fact]
    public void Hueco_Mayor_A_Trescientos_Segundos_Se_Descarta()
    {
        // Un solo intervalo de 301s: por encima de HuecoMaximoSeg=300, se descarta.
        var fechas = FechasDesdeHuecos(301);

        var dto = VelocidadRepasoService.Calcular(fechas);

        Assert.Equal(0, dto.Muestras);
        Assert.Equal("respaldo", dto.Origen);
    }

    [Fact]
    public void Primer_Intervalo_De_Cada_Tanda_Cae_Por_Hueco_Largo()
    {
        // Tanda 1: tres intervalos válidos (10, 15, 20).
        // Hueco de 400s entre tandas (te levantaste) -> se descarta.
        // Tanda 2: dos intervalos válidos más (12, 18).
        // Total: 6 intervalos crudos, 1 descartado por hueco largo -> 5 válidos.
        var fechas = FechasDesdeHuecos(10, 15, 20, 400, 12, 18);

        var dto = VelocidadRepasoService.Calcular(fechas);

        Assert.Equal(5, dto.Muestras);
        Assert.Equal("respaldo", dto.Origen); // 5 < MinimoMuestras(20)
    }

    // ---------- Menos de MinimoMuestras(20) válidos -> respaldo con conteo correcto ----------

    [Fact]
    public void Menos_De_Veinte_Validos_Da_Respaldo_Con_Conteo_Correcto_No_Cero()
    {
        // 7 intervalos válidos, todos entre 2 y 300 segundos.
        var fechas = FechasDesdeHuecos(10, 20, 30, 40, 50, 60, 70);

        var dto = VelocidadRepasoService.Calcular(fechas);

        Assert.Equal(30, dto.SegundosPorTarjeta);
        Assert.Equal(7, dto.Muestras);
        Assert.Equal("respaldo", dto.Origen);
    }

    // ---------- 20+ válidos -> derivado, con mediana exacta ----------

    [Fact]
    public void Veintiun_Validos_Impar_Da_Derivado_Con_Mediana_Del_Medio()
    {
        // 21 intervalos válidos: 10, 12, 14, ..., 50 (step 2).
        // Ordenados ascendentemente (ya lo están por construcción).
        // Conteo impar -> mediana = elemento del medio (índice 10 de 0..20) = 30.
        var huecos = new double[21];
        for (int i = 0; i < 21; i++)
            huecos[i] = 10 + 2 * i;

        var fechas = FechasDesdeHuecos(huecos);

        var dto = VelocidadRepasoService.Calcular(fechas);

        Assert.Equal(21, dto.Muestras);
        Assert.Equal("derivado", dto.Origen);
        Assert.Equal(30, dto.SegundosPorTarjeta);
    }

    [Fact]
    public void Veinte_Validos_Par_Da_Derivado_Con_Mediana_Promedio_De_Los_Dos_Del_Medio()
    {
        // 20 intervalos válidos: 10, 12, 14, ..., 48 (step 2).
        // Conteo par -> mediana = promedio de índices 9 y 10 (0-based) = (28 + 30) / 2 = 29.
        var huecos = new double[20];
        for (int i = 0; i < 20; i++)
            huecos[i] = 10 + 2 * i;

        var fechas = FechasDesdeHuecos(huecos);

        var dto = VelocidadRepasoService.Calcular(fechas);

        Assert.Equal(20, dto.Muestras);
        Assert.Equal("derivado", dto.Origen);
        Assert.Equal(29, dto.SegundosPorTarjeta);
    }
}
