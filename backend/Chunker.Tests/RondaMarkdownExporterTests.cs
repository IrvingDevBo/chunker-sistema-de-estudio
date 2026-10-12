using Chunker.Application.DTOs.Rondas;
using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CARACTERIZACIÓN de RondaMarkdownExporter: documentan la estructura
/// que `Generar` produce HOY a partir de un RondaDetalleDto en memoria (sin BD,
/// sin HTTP), no una especificación de lo que "debería" producir. Donde el
/// valor sorprende, el comentario "caracteriza:" explica por qué es ese y no
/// otro, sin corregir la implementación ni los DTOs.
/// </summary>
public class RondaMarkdownExporterTests
{
    private static string Normalizar(string texto) => texto.Replace("\r\n", "\n");

    private static RondaItemDto CrearItem(
        int orden,
        string pregunta = "¿Pregunta?",
        string respuesta = "Respuesta oficial",
        string temaNombre = "Tema",
        string? miRespuesta = "Mi respuesta",
        string? resultado = null,
        bool preguntaConProblema = false,
        bool metaforaConProblema = false,
        string? observacion = null,
        string? marker = null)
    {
        return new RondaItemDto(
            RespuestaId: Guid.NewGuid(),
            Orden: orden,
            CardId: Guid.NewGuid(),
            Pregunta: pregunta,
            Respuesta: respuesta,
            TemaNombre: temaNombre,
            MateriaNombre: "Materia",
            MateriaColor: null,
            MiRespuesta: miRespuesta,
            Resultado: resultado,
            PreguntaConProblema: preguntaConProblema,
            MetaforaConProblema: metaforaConProblema,
            Observacion: observacion,
            Marker: marker);
    }

    private static RondaDetalleDto CrearRonda(List<RondaItemDto> items, List<string>? temas = null)
    {
        return new RondaDetalleDto(
            Id: Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Fecha: new DateOnly(2026, 3, 10),
            Modo: "Intercalada",
            CreatedAt: new DateTime(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc),
            CerradaAt: null,
            Temas: temas ?? new List<string> { "Álgebra", "Geometría" },
            Items: items);
    }

    // ---------- Cabecera ----------

    [Fact]
    public void Generar_Cabecera_Incluye_Fecha_Temas_Modo_Y_Conteo()
    {
        var ronda = CrearRonda(new List<RondaItemDto> { CrearItem(1), CrearItem(2) });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        Assert.Contains("# Ronda de práctica — 2026-03-10", resultado);
        Assert.Contains("- **Temas:** Álgebra, Geometría", resultado);
        Assert.Contains("- **Modo:** Intercalada", resultado);
        Assert.Contains("- **Preguntas:** 2", resultado);
    }

    // ---------- Auto-marcado ----------

    [Fact]
    public void Generar_Sin_Items_Con_Resultado_No_Muestra_Linea_De_Auto_Marcado()
    {
        var ronda = CrearRonda(new List<RondaItemDto>
        {
            CrearItem(1, resultado: null),
            CrearItem(2, resultado: null),
        });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        Assert.DoesNotContain("**Mi auto-marcado:**", resultado);
    }

    [Fact]
    public void Generar_Con_Items_Con_Resultado_Muestra_Conteo_De_Saque_Vs_Resto()
    {
        var ronda = CrearRonda(new List<RondaItemDto>
        {
            CrearItem(1, resultado: "Saque"),
            CrearItem(2, resultado: "Falle"),
            CrearItem(3, resultado: "Saque"),
            CrearItem(4, resultado: null), // no cuenta: sin marcar
        });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        // conMarca.Count = 3 (items 1,2,3); saque = 2 -> "2 la saqué / 1 la fallé"
        Assert.Contains("- **Mi auto-marcado:** 2 la saqué / 1 la fallé", resultado);
    }

    // ---------- Orden por Orden, no por posición en la lista ----------

    [Fact]
    public void Generar_Ordena_Items_Por_Orden_No_Por_Posicion_En_Memoria()
    {
        var itemC = CrearItem(3, pregunta: "Pregunta C");
        var itemA = CrearItem(1, pregunta: "Pregunta A");
        var itemB = CrearItem(2, pregunta: "Pregunta B");

        // Lista desordenada en memoria: C, A, B.
        var ronda = CrearRonda(new List<RondaItemDto> { itemC, itemA, itemB });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        var idxA = resultado.IndexOf("Pregunta A", StringComparison.Ordinal);
        var idxB = resultado.IndexOf("Pregunta B", StringComparison.Ordinal);
        var idxC = resultado.IndexOf("Pregunta C", StringComparison.Ordinal);

        Assert.True(idxA < idxB);
        Assert.True(idxB < idxC);
    }

    [Fact]
    public void Generar_Numera_Items_Segun_Orden_De_Salida_No_Segun_Orden_Crudo()
    {
        // Orden crudo: 10, 20, 30 (no empieza en 1 ni es consecutivo).
        var ronda = CrearRonda(new List<RondaItemDto>
        {
            CrearItem(30, pregunta: "Pregunta Tercera"),
            CrearItem(10, pregunta: "Pregunta Primera"),
            CrearItem(20, pregunta: "Pregunta Segunda"),
        });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        Assert.Contains("## Pregunta 1 — [Tema]", resultado);
        Assert.Contains("## Pregunta 2 — [Tema]", resultado);
        Assert.Contains("## Pregunta 3 — [Tema]", resultado);

        var idxPrimera = resultado.IndexOf("Pregunta Primera", StringComparison.Ordinal);
        var idxSegunda = resultado.IndexOf("Pregunta Segunda", StringComparison.Ordinal);
        var idxTercera = resultado.IndexOf("Pregunta Tercera", StringComparison.Ordinal);
        var idxNumero1 = resultado.IndexOf("## Pregunta 1", StringComparison.Ordinal);

        // La cabecera "## Pregunta 1" precede inmediatamente a "Pregunta Primera"
        // (el ítem con Orden=10, que es el menor, va primero y se numera 1).
        Assert.True(idxNumero1 < idxPrimera);
        Assert.True(idxPrimera < idxSegunda);
        Assert.True(idxSegunda < idxTercera);
    }

    // ---------- Marker en la cabecera de la pregunta ----------

    [Fact]
    public void Generar_Con_Marker_Agrega_Marker_En_Cabecera_De_Pregunta()
    {
        var ronda = CrearRonda(new List<RondaItemDto> { CrearItem(1, marker: "a3f9c201") });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        Assert.Contains("## Pregunta 1 — [Tema] `^a3f9c201`", resultado);
    }

    [Fact]
    public void Generar_Sin_Marker_No_Agrega_Espacio_Ni_Marker_En_Cabecera()
    {
        var ronda = CrearRonda(new List<RondaItemDto> { CrearItem(1, marker: null) });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        Assert.Contains("## Pregunta 1 — [Tema]\n", resultado);
        Assert.DoesNotContain("## Pregunta 1 — [Tema] ", resultado);
    }

    // ---------- "(sin responder)" ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Generar_MiRespuesta_Vacia_O_Blanco_Muestra_Sin_Responder(string? miRespuesta)
    {
        var ronda = CrearRonda(new List<RondaItemDto> { CrearItem(1, miRespuesta: miRespuesta) });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        Assert.Contains("**Mi respuesta:**\n_(sin responder)_", resultado);
    }

    [Fact]
    public void Generar_MiRespuesta_Con_Contenido_La_Muestra_Tal_Cual()
    {
        var ronda = CrearRonda(new List<RondaItemDto> { CrearItem(1, miRespuesta: "Mi respuesta real") });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        Assert.Contains("**Mi respuesta:**\nMi respuesta real", resultado);
        Assert.DoesNotContain("_(sin responder)_", resultado);
    }

    // ---------- Marcas condicionales ----------

    [Fact]
    public void Generar_Sin_Marcas_No_Muestra_Ninguna_Advertencia_Ni_Observacion()
    {
        var ronda = CrearRonda(new List<RondaItemDto>
        {
            CrearItem(1, preguntaConProblema: false, metaforaConProblema: false, observacion: null),
        });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        Assert.DoesNotContain("⚠️ Pregunta marcada", resultado);
        Assert.DoesNotContain("⚠️ Metáfora marcada", resultado);
        Assert.DoesNotContain("📌 Observación:", resultado);
    }

    [Fact]
    public void Generar_Con_PreguntaConProblema_Muestra_Solo_Esa_Advertencia()
    {
        var ronda = CrearRonda(new List<RondaItemDto>
        {
            CrearItem(1, preguntaConProblema: true, metaforaConProblema: false, observacion: null),
        });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        Assert.Contains("⚠️ Pregunta marcada como problemática por el usuario", resultado);
        Assert.DoesNotContain("⚠️ Metáfora marcada", resultado);
        Assert.DoesNotContain("📌 Observación:", resultado);
    }

    [Fact]
    public void Generar_Con_MetaforaConProblema_Muestra_Solo_Esa_Advertencia()
    {
        var ronda = CrearRonda(new List<RondaItemDto>
        {
            CrearItem(1, preguntaConProblema: false, metaforaConProblema: true, observacion: null),
        });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        Assert.DoesNotContain("⚠️ Pregunta marcada", resultado);
        Assert.Contains("⚠️ Metáfora marcada como problemática por el usuario", resultado);
        Assert.DoesNotContain("📌 Observación:", resultado);
    }

    [Fact]
    public void Generar_Con_Observacion_No_Vacia_Muestra_Solo_El_Marcador_De_Observacion()
    {
        var ronda = CrearRonda(new List<RondaItemDto>
        {
            CrearItem(1, preguntaConProblema: false, metaforaConProblema: false, observacion: "Esto está raro"),
        });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        Assert.DoesNotContain("⚠️ Pregunta marcada", resultado);
        Assert.DoesNotContain("⚠️ Metáfora marcada", resultado);
        Assert.Contains("📌 Observación: Esto está raro", resultado);
    }

    [Fact]
    public void Generar_Con_Observacion_En_Blanco_No_Muestra_El_Marcador_De_Observacion()
    {
        var ronda = CrearRonda(new List<RondaItemDto>
        {
            CrearItem(1, observacion: "   "),
        });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        Assert.DoesNotContain("📌 Observación:", resultado);
    }

    [Fact]
    public void Generar_Con_Las_Tres_Marcas_Las_Muestra_Todas()
    {
        var ronda = CrearRonda(new List<RondaItemDto>
        {
            CrearItem(1, preguntaConProblema: true, metaforaConProblema: true, observacion: "Nota"),
        });

        var resultado = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);

        Assert.Contains("⚠️ Pregunta marcada como problemática por el usuario", resultado);
        Assert.Contains("⚠️ Metáfora marcada como problemática por el usuario", resultado);
        Assert.Contains("📌 Observación: Nota", resultado);
    }

    // ---------- Nombre de archivo ----------

    [Fact]
    public void Generar_Archivo_Usa_Fecha_Y_Primeros_8_Hex_Del_Id()
    {
        var ronda = CrearRonda(new List<RondaItemDto> { CrearItem(1) });

        var dto = RondaMarkdownExporter.Generar(ronda);

        // ronda.Id = 22222222-2222-2222-2222-222222222222 -> "N" = 22222222222222222222222222222222
        // primeros 8 hex: "22222222"
        Assert.Equal("ronda-2026-03-10-22222222.md", dto.Archivo);
    }

    // ---------- Generar(ronda, conPrompt: true/false) ----------

    [Fact]
    public void Generar_ConPrompt_True_Antepone_El_Prompt_Seguido_De_Salto_De_Linea_Y_Contenido_Normal()
    {
        var ronda = CrearRonda(new List<RondaItemDto> { CrearItem(1) });

        var sinPrompt = Normalizar(RondaMarkdownExporter.Generar(ronda).Contenido);
        var conPrompt = Normalizar(RondaMarkdownExporter.Generar(ronda, conPrompt: true).Contenido);
        var promptEsperado = Normalizar(PromptEvaluacionRonda.Componer(ronda.Temas));

        Assert.Equal(promptEsperado + "\n" + sinPrompt, conPrompt);
        Assert.StartsWith(promptEsperado, conPrompt);
    }

    [Fact]
    public void Generar_ConPrompt_False_Da_Exactamente_Lo_Mismo_Que_Generar_Sin_Parametro()
    {
        var ronda = CrearRonda(new List<RondaItemDto> { CrearItem(1) });

        var sinParametro = RondaMarkdownExporter.Generar(ronda);
        var conPromptFalse = RondaMarkdownExporter.Generar(ronda, conPrompt: false);

        Assert.Equal(sinParametro.Contenido, conPromptFalse.Contenido);
        Assert.Equal(sinParametro.Archivo, conPromptFalse.Archivo);
    }

    [Fact]
    public void Generar_ConPrompt_True_Conserva_El_Mismo_Nombre_De_Archivo()
    {
        var ronda = CrearRonda(new List<RondaItemDto> { CrearItem(1) });

        var sinPrompt = RondaMarkdownExporter.Generar(ronda);
        var conPrompt = RondaMarkdownExporter.Generar(ronda, conPrompt: true);

        Assert.Equal(sinPrompt.Archivo, conPrompt.Archivo);
    }
}
