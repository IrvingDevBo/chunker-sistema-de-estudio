using Chunker.Application.DTOs.Pomodoros;
using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CARACTERIZACIÓN de BitacoraMarkdownExporter: documentan la
/// estructura que `Generar` produce HOY a partir de una lista de
/// BitacoraEntradaDto en memoria (sin BD, sin HTTP), no una especificación de
/// lo que "debería" producir. Donde el valor sorprende, el comentario
/// "caracteriza:" explica por qué es ese y no otro, sin corregir la
/// implementación ni los DTOs.
///
/// ⚠️ DEPENDIENTE DE ZONA HORARIA: Generar usa Fecha.ToLocalTime(). Por eso
/// acá nunca se compara contra un literal de fecha/hora absoluto: el valor
/// esperado se recalcula en el propio test llamando a .ToLocalTime() sobre la
/// misma fecha de entrada, para que el test dé el mismo resultado sin
/// importar la zona horaria de la máquina que lo corre.
/// </summary>
public class BitacoraMarkdownExporterTests
{
    private static string Normalizar(string texto) => texto.Replace("\r\n", "\n");

    private static BitacoraEntradaDto CrearEntrada(
        DateTime fecha,
        string temaNombre = "Tema",
        int minutosFoco = 25,
        string contenido = "Contenido de la entrada",
        string? objetivo = null,
        bool? logrado = null)
    {
        return new BitacoraEntradaDto(
            SessionId: Guid.NewGuid(),
            Fecha: fecha,
            TemaNombre: temaNombre,
            MinutosFoco: minutosFoco,
            Contenido: contenido,
            Objetivo: objetivo,
            Logrado: logrado);
    }

    // ---------- Sin entradas ----------

    [Fact]
    public void Generar_Sin_Entradas_Muestra_Conteo_Cero_Y_No_Muestra_Periodo_Ni_Tiempo_De_Foco()
    {
        var resultado = Normalizar(BitacoraMarkdownExporter.Generar("Materia", new List<BitacoraEntradaDto>()).Markdown);

        Assert.Contains("# Bitácora — Materia", resultado);
        Assert.Contains("- **Entradas:** 0", resultado);
        Assert.DoesNotContain("**Periodo:**", resultado);
        Assert.DoesNotContain("**Tiempo de foco:**", resultado);
    }

    // ---------- Con entradas: cabecera ----------

    [Fact]
    public void Generar_Con_Entradas_Muestra_Conteo_Periodo_Y_Tiempo_De_Foco()
    {
        var fecha1 = new DateTime(2026, 1, 5, 10, 0, 0, DateTimeKind.Utc);
        var fecha2 = new DateTime(2026, 3, 20, 14, 30, 0, DateTimeKind.Utc);
        var entradas = new List<BitacoraEntradaDto>
        {
            CrearEntrada(fecha1, minutosFoco: 25),
            CrearEntrada(fecha2, minutosFoco: 40),
        };

        var resultado = Normalizar(BitacoraMarkdownExporter.Generar("Materia", entradas).Markdown);

        var desdeEsperado = fecha1.ToLocalTime();
        var hastaEsperado = fecha2.ToLocalTime();
        // Las fechas se recalculan acá con ToLocalTime() sobre las mismas
        // fechas de entrada: nunca un string de fecha fijo.
        var periodoEsperado = $"- **Periodo:** {desdeEsperado:yyyy-MM-dd} → {hastaEsperado:yyyy-MM-dd}";

        Assert.Contains("- **Entradas:** 2", resultado);
        Assert.Contains(periodoEsperado, resultado);
        Assert.Contains("- **Tiempo de foco:** 65 min", resultado);
    }

    [Fact]
    public void Generar_Periodo_Usa_Min_Y_Max_Sin_Importar_El_Orden_En_La_Lista()
    {
        var fechaTardia = new DateTime(2026, 6, 1, 8, 0, 0, DateTimeKind.Utc);
        var fechaTemprana = new DateTime(2026, 2, 1, 8, 0, 0, DateTimeKind.Utc);
        // Lista en orden inverso al cronológico: el exportador debe tomar
        // Min/Max, no el primero/último de la lista.
        var entradas = new List<BitacoraEntradaDto>
        {
            CrearEntrada(fechaTardia),
            CrearEntrada(fechaTemprana),
        };

        var resultado = Normalizar(BitacoraMarkdownExporter.Generar("Materia", entradas).Markdown);

        var desdeEsperado = fechaTemprana.ToLocalTime();
        var hastaEsperado = fechaTardia.ToLocalTime();
        var periodoEsperado = $"- **Periodo:** {desdeEsperado:yyyy-MM-dd} → {hastaEsperado:yyyy-MM-dd}";

        Assert.Contains(periodoEsperado, resultado);
    }

    // ---------- Encabezado de cada entrada ----------

    [Fact]
    public void Generar_Cada_Entrada_Tiene_Encabezado_Con_Fecha_Local_Y_Tema_Y_Linea_De_Foco()
    {
        var fecha = new DateTime(2026, 4, 15, 18, 45, 0, DateTimeKind.Utc);
        var entradas = new List<BitacoraEntradaDto>
        {
            CrearEntrada(fecha, temaNombre: "Derivadas", minutosFoco: 30),
        };

        var resultado = Normalizar(BitacoraMarkdownExporter.Generar("Materia", entradas).Markdown);

        var fechaEsperada = fecha.ToLocalTime();
        var encabezadoEsperado = $"## {fechaEsperada:yyyy-MM-dd HH:mm} — Derivadas";

        Assert.Contains(encabezadoEsperado, resultado);
        Assert.Contains("*30 min de foco*", resultado);
    }

    // ---------- Objetivo / Logrado: independientes ----------

    [Fact]
    public void Generar_Sin_Objetivo_Ni_Logrado_No_Muestra_Viñetas_Ni_Linea_En_Blanco_De_Mas()
    {
        var fecha = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        var entradas = new List<BitacoraEntradaDto>
        {
            CrearEntrada(fecha, objetivo: null, logrado: null, contenido: "Contenido X"),
        };

        var resultado = Normalizar(BitacoraMarkdownExporter.Generar("Materia", entradas).Markdown);

        Assert.DoesNotContain("**Objetivo:**", resultado);
        Assert.DoesNotContain("**¿Logrado?**", resultado);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Generar_Objetivo_Null_Vacio_O_Blanco_No_Muestra_La_Vineta_De_Objetivo(string? objetivo)
    {
        var fecha = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        var entradas = new List<BitacoraEntradaDto>
        {
            CrearEntrada(fecha, objetivo: objetivo, logrado: null),
        };

        var resultado = Normalizar(BitacoraMarkdownExporter.Generar("Materia", entradas).Markdown);

        Assert.DoesNotContain("**Objetivo:**", resultado);
    }

    [Fact]
    public void Generar_Con_Objetivo_No_Vacio_Muestra_Solo_La_Vineta_De_Objetivo()
    {
        var fecha = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        var entradas = new List<BitacoraEntradaDto>
        {
            CrearEntrada(fecha, objetivo: "Terminar la guía 3", logrado: null),
        };

        var resultado = Normalizar(BitacoraMarkdownExporter.Generar("Materia", entradas).Markdown);

        Assert.Contains("**Objetivo:** Terminar la guía 3", resultado);
        Assert.DoesNotContain("**¿Logrado?**", resultado);
    }

    [Fact]
    public void Generar_Con_Logrado_True_Muestra_Solo_La_Vineta_De_Logrado_Como_Si()
    {
        var fecha = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        var entradas = new List<BitacoraEntradaDto>
        {
            CrearEntrada(fecha, objetivo: null, logrado: true),
        };

        var resultado = Normalizar(BitacoraMarkdownExporter.Generar("Materia", entradas).Markdown);

        Assert.DoesNotContain("**Objetivo:**", resultado);
        Assert.Contains("**¿Logrado?** sí", resultado);
    }

    [Fact]
    public void Generar_Con_Logrado_False_Muestra_La_Vineta_De_Logrado_Como_No()
    {
        var fecha = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        var entradas = new List<BitacoraEntradaDto>
        {
            CrearEntrada(fecha, objetivo: null, logrado: false),
        };

        var resultado = Normalizar(BitacoraMarkdownExporter.Generar("Materia", entradas).Markdown);

        Assert.Contains("**¿Logrado?** no", resultado);
    }

    [Fact]
    public void Generar_Con_Objetivo_Y_Logrado_Muestra_Ambas_Vinetas()
    {
        var fecha = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        var entradas = new List<BitacoraEntradaDto>
        {
            CrearEntrada(fecha, objetivo: "Repasar integrales", logrado: true),
        };

        var resultado = Normalizar(BitacoraMarkdownExporter.Generar("Materia", entradas).Markdown);

        Assert.Contains("**Objetivo:** Repasar integrales", resultado);
        Assert.Contains("**¿Logrado?** sí", resultado);
    }

    // ---------- Contenido siempre presente ----------

    [Fact]
    public void Generar_Incluye_El_Contenido_De_La_Entrada()
    {
        var fecha = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        var entradas = new List<BitacoraEntradaDto>
        {
            CrearEntrada(fecha, contenido: "Lo que trabajé hoy fue esto."),
        };

        var resultado = Normalizar(BitacoraMarkdownExporter.Generar("Materia", entradas).Markdown);

        Assert.Contains("Lo que trabajé hoy fue esto.", resultado);
    }

    // ---------- Nombre de archivo saneado ----------

    [Fact]
    public void Generar_Archivo_Sanea_El_Nombre_De_Materia_Colapsando_Guiones_Y_Recortando_Bordes()
    {
        // "Cálculo II: Límites!!" -> todo char no alfanumérico pasa a '-',
        // se colapsan los '-' repetidos y se recortan los bordes.
        var dto = BitacoraMarkdownExporter.Generar("Cálculo II: Límites!!", new List<BitacoraEntradaDto>());

        // caracteriza: 'á', 'í' no son char.IsLetterOrDigit? En realidad sí lo
        // son (Unicode letters), así que se conservan en minúscula.
        Assert.Equal("bitacora-cálculo-ii-límites.md", dto.FileName);
    }

    [Fact]
    public void Generar_Archivo_Con_Nombre_Simple_No_Tiene_Guiones_De_Mas()
    {
        var dto = BitacoraMarkdownExporter.Generar("Matematica", new List<BitacoraEntradaDto>());

        Assert.Equal("bitacora-matematica.md", dto.FileName);
    }
}
