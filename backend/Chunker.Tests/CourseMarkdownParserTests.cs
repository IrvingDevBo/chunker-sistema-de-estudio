using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CourseMarkdownParser: el parser NUEVO de un .md de curso jerárquico
/// (materia → temas → notas → tarjetas), separado del round-trip de una nota.
/// CONCEPTO: función pura texto → estructura, sin BD y sin excepciones de
/// control de flujo. El motivo de rechazo del frontmatter se expone como DATO
/// (campo RejectionReason), siguiendo el patrón del flag IdInvalido de ParsedNote.
/// POR QUÉ: que el servicio de carga decida qué hacer (crear / rechazar / avisar)
/// sin que el parser lance errores ni escriba nada.
///
/// DETERMINISMO: Parse recibe `today` como parámetro (igual que Sm2Scheduler.Apply
/// recibe `now`): nada de DateTime.Today oculto, para que el test de "fecha futura"
/// sea reproducible.
/// </summary>
public class CourseMarkdownParserTests
{
    // Fecha de referencia fija para todos los tests (hoy determinista).
    private static readonly DateOnly Hoy = new(2026, 10, 15);

    // ---------- 1.1 Caso completo: materia, dos temas, notas y tarjetas ----------

    [Fact]
    public void Curso_Con_Materia_Dos_Temas_Notas_Y_Tarjetas_Produce_La_Estructura()
    {
        var md = """
            ---
            materia: Programación en React
            tipo: Estudio
            fecha-estudio: 2026-10-13
            tags: [Frontend, JavaScript]
            ---

            ## Tema: Hooks

            ### Nota: Qué es useState
            useState te da una variable que React recuerda entre renders.
            La escribo con mis palabras.

            **Metáfora:** es como un casillero con nombre.

            #flashcards
            ¿Qué devuelve useState? :: Un par: valor y función para actualizarlo.
            ¿Qué pasa al actualizar? :: React re-renderiza el componente.

            ### Nota: useEffect en una frase
            useEffect corre código después del render.

            #flashcards
            ¿Cuándo corre useEffect? :: Después del render.

            ## Tema: Estado derivado

            ### Nota: No guardes lo que podés calcular
            Si un valor se deriva de otro, calculalo al vuelo.

            #flashcards
            ¿Por qué evitar estado duplicado? :: Porque se desincroniza y genera bugs.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        // Frontmatter de materia
        Assert.True(r.IsValid);
        Assert.Null(r.RejectionReason);
        Assert.Equal("Programación en React", r.Subject);
        Assert.Equal("Estudio", r.Type);
        Assert.Equal(new DateOnly(2026, 10, 13), r.StudyDate);
        Assert.Equal(new List<string> { "frontend", "javascript" }, r.Tags); // tags en minúscula, como el round-trip

        // Temas en orden
        Assert.Equal(2, r.Topics.Count);
        Assert.Equal("Hooks", r.Topics[0].Name);
        Assert.Equal("Estado derivado", r.Topics[1].Name);

        // Notas del primer tema, con cuerpo y metáfora
        var hooks = r.Topics[0];
        Assert.Equal(2, hooks.Notes.Count);

        var useState = hooks.Notes[0];
        Assert.Equal("Qué es useState", useState.Title);
        Assert.Equal(
            "useState te da una variable que React recuerda entre renders.\nLa escribo con mis palabras.",
            useState.Body);
        Assert.Equal("es como un casillero con nombre.", useState.Metaphor);
        Assert.Equal(2, useState.Cards.Count);
        Assert.Equal("¿Qué devuelve useState?", useState.Cards[0].Question);
        Assert.Equal("Un par: valor y función para actualizarlo.", useState.Cards[0].Answer);
        Assert.Null(useState.Cards[0].Marker); // contenido NUEVO: sin ^marker

        var useEffect = hooks.Notes[1];
        Assert.Equal("useEffect en una frase", useEffect.Title);
        Assert.Null(useEffect.Metaphor); // metáfora es opcional
        Assert.Single(useEffect.Cards);

        // Segundo tema
        var derivado = r.Topics[1];
        Assert.Single(derivado.Notes);
        Assert.Equal("No guardes lo que podés calcular", derivado.Notes[0].Title);
        Assert.Single(derivado.Notes[0].Cards);
    }

    [Fact]
    public void Tarjeta_Sin_Marker_Es_Contenido_Nuevo()
    {
        var md = """
            ---
            materia: M
            tipo: Estudio
            fecha-estudio: 2026-10-10
            ---
            ## Tema: T
            ### Nota: N
            Cuerpo.
            #flashcards
            pregunta :: respuesta
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        var card = r.Topics[0].Notes[0].Cards[0];
        Assert.Null(card.Marker); // no se exige ni se interpreta ^marker
        Assert.Equal("pregunta", card.Question);
        Assert.Equal("respuesta", card.Answer);
    }

    // ---------- 1.3 Frontmatter obligatorio: motivo como dato ----------

    [Fact]
    public void Falta_Materia_Rechaza_Nombrando_El_Campo()
    {
        var md = """
            ---
            tipo: Estudio
            fecha-estudio: 2026-10-10
            ---
            ## Tema: T
            ### Nota: N
            Cuerpo.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        Assert.False(r.IsValid);
        Assert.NotNull(r.RejectionReason);
        Assert.Contains("materia", r.RejectionReason!);
    }

    [Fact]
    public void Falta_Tipo_Rechaza_Nombrando_El_Campo()
    {
        var md = """
            ---
            materia: M
            fecha-estudio: 2026-10-10
            ---
            ## Tema: T
            ### Nota: N
            Cuerpo.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        Assert.False(r.IsValid);
        Assert.Contains("tipo", r.RejectionReason!);
    }

    [Fact]
    public void Tipo_Distinto_De_Estudio_O_Trabajo_Rechaza()
    {
        var md = """
            ---
            materia: M
            tipo: Repaso
            fecha-estudio: 2026-10-10
            ---
            ## Tema: T
            ### Nota: N
            Cuerpo.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        Assert.False(r.IsValid);
        Assert.Contains("tipo", r.RejectionReason!);
    }

    [Fact]
    public void Estudio_Sin_Fecha_Estudio_Rechaza_Nombrando_La_Fecha()
    {
        var md = """
            ---
            materia: M
            tipo: Estudio
            ---
            ## Tema: T
            ### Nota: N
            Cuerpo.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        Assert.False(r.IsValid);
        Assert.Contains("fecha-estudio", r.RejectionReason!);
    }

    [Fact]
    public void Estudio_Con_Fecha_No_YYYYMMDD_Rechaza_Nombrando_La_Fecha()
    {
        var md = """
            ---
            materia: M
            tipo: Estudio
            fecha-estudio: 13/10/2026
            ---
            ## Tema: T
            ### Nota: N
            Cuerpo.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        Assert.False(r.IsValid);
        Assert.Contains("fecha-estudio", r.RejectionReason!);
    }

    [Fact]
    public void Estudio_Con_Fecha_En_El_Futuro_Rechaza()
    {
        // fecha-estudio posterior a Hoy (2026-10-15): no se puede retrodatar desde el futuro.
        var md = """
            ---
            materia: M
            tipo: Estudio
            fecha-estudio: 2026-10-20
            ---
            ## Tema: T
            ### Nota: N
            Cuerpo.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        Assert.False(r.IsValid);
        Assert.Contains("futuro", r.RejectionReason!);
    }

    [Fact]
    public void Trabajo_No_Exige_Fecha_Estudio()
    {
        // En Trabajo no hay repasos, así que fecha-estudio no es obligatoria.
        var md = """
            ---
            materia: Proyecto X
            tipo: Trabajo
            ---
            ## Tema: Tarea 1
            ### Nota: Bitácora
            Avance del día.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        Assert.True(r.IsValid);
        Assert.Equal("Trabajo", r.Type);
        Assert.Null(r.StudyDate);
    }

    // ================= REFUERZO (tester, pasada independiente) =================

    // ---------- Escenario spec "Metáfora opcional" (borde explícito) ----------

    [Fact]
    public void Metafora_Presente_Se_Separa_Del_Cuerpo()
    {
        // Escenario spec: una línea `**Metáfora:**` queda como metáfora, y su texto
        // NO debe quedar mezclado dentro del cuerpo de la nota.
        var md = """
            ---
            materia: M
            tipo: Estudio
            fecha-estudio: 2026-10-10
            ---
            ## Tema: T
            ### Nota: Con metáfora
            Primera línea del cuerpo.
            Segunda línea del cuerpo.

            **Metáfora:** como un mapa del tesoro.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        var nota = r.Topics[0].Notes[0];
        Assert.Equal("como un mapa del tesoro.", nota.Metaphor);
        // El cuerpo conserva sus líneas pero NO el texto de la metáfora.
        Assert.Equal("Primera línea del cuerpo.\nSegunda línea del cuerpo.", nota.Body);
        Assert.DoesNotContain("mapa del tesoro", nota.Body);
        Assert.DoesNotContain("Metáfora", nota.Body);
    }

    [Fact]
    public void Nota_Sin_Metafora_Deja_Metaphor_Null()
    {
        // Borde explícito: sin línea `**Metáfora:**`, Metaphor queda null (opcional).
        var md = """
            ---
            materia: M
            tipo: Estudio
            fecha-estudio: 2026-10-10
            ---
            ## Tema: T
            ### Nota: Sin metáfora
            Solo cuerpo, nada de metáfora.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        Assert.Null(r.Topics[0].Notes[0].Metaphor);
    }

    // ---------- Escenario spec "Tarjeta en una sola línea con ::" ----------

    [Fact]
    public void Varias_Tarjetas_En_Una_Linea_No_Exigen_Marker_Aunque_El_Texto_Traiga_Uno()
    {
        // Escenario spec: cada línea `pregunta :: respuesta` es una tarjeta, y por
        // esta vía (contenido nuevo) el Marker SIEMPRE es null. Aunque la pregunta
        // traiga algo con pinta de `^marker`, NO se interpreta: queda como texto.
        var md = """
            ---
            materia: M
            tipo: Estudio
            fecha-estudio: 2026-10-10
            ---
            ## Tema: T
            ### Nota: N
            Cuerpo.
            #flashcards
            ¿Uno? :: Respuesta uno
            ¿Dos con ^abc123 al final? :: Respuesta dos
            ¿Tres? :: Respuesta tres
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        var cards = r.Topics[0].Notes[0].Cards;
        Assert.Equal(3, cards.Count);
        Assert.All(cards, c => Assert.Null(c.Marker)); // NUNCA se parsea ^marker
        // El texto con pinta de marcador queda DENTRO de la pregunta, no como Marker.
        Assert.Equal("¿Dos con ^abc123 al final?", cards[1].Question);
        Assert.Equal("Respuesta dos", cards[1].Answer);
    }

    // ---------- Bordes de parseo ----------

    [Fact]
    public void Tags_Ausente_Deja_Lista_Vacia()
    {
        var md = """
            ---
            materia: M
            tipo: Estudio
            fecha-estudio: 2026-10-10
            ---
            ## Tema: T
            ### Nota: N
            Cuerpo.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        Assert.NotNull(r.Tags);
        Assert.Empty(r.Tags);
    }

    [Fact]
    public void Nota_Sin_Bloque_Flashcards_Deja_Cards_Vacio()
    {
        var md = """
            ---
            materia: M
            tipo: Estudio
            fecha-estudio: 2026-10-10
            ---
            ## Tema: T
            ### Nota: Solo texto
            Esta nota no tiene bloque de flashcards.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        Assert.Empty(r.Topics[0].Notes[0].Cards);
    }

    [Fact]
    public void Linea_De_Flashcards_Sin_Dos_Puntos_Se_Ignora()
    {
        // Dentro de #flashcards, una línea sin `::` no es una tarjeta: se descarta
        // sin romper las tarjetas bien formadas que la rodean.
        var md = """
            ---
            materia: M
            tipo: Estudio
            fecha-estudio: 2026-10-10
            ---
            ## Tema: T
            ### Nota: N
            Cuerpo.
            #flashcards
            ¿Válida? :: Sí
            esta línea no tiene separador y se ignora
            ¿Otra válida? :: También
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        var cards = r.Topics[0].Notes[0].Cards;
        Assert.Equal(2, cards.Count);
        Assert.Equal("¿Válida?", cards[0].Question);
        Assert.Equal("¿Otra válida?", cards[1].Question);
    }

    [Fact]
    public void Tema_Sin_Notas_Produce_Tema_Con_Lista_Vacia()
    {
        var md = """
            ---
            materia: M
            tipo: Estudio
            fecha-estudio: 2026-10-10
            ---
            ## Tema: Vacío
            ## Tema: Con nota
            ### Nota: N
            Cuerpo.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        Assert.Equal(2, r.Topics.Count);
        Assert.Equal("Vacío", r.Topics[0].Name);
        Assert.Empty(r.Topics[0].Notes);
        Assert.Single(r.Topics[1].Notes);
    }

    [Fact]
    public void Comentario_Inline_Tras_Hash_No_Rompe_El_Valor_Del_Frontmatter()
    {
        // FORMATO-CARGA-IA.md permite comentarios inline tras '#'. El parser debe
        // quedarse con el valor y descartar el comentario, sin invalidar el campo.
        var md = """
            ---
            materia: Biología   # materia estudiada en el curso
            tipo: Estudio       # Estudio o Trabajo
            fecha-estudio: 2026-10-10  # día real de estudio
            ---
            ## Tema: T
            ### Nota: N
            Cuerpo.
            """;

        var r = CourseMarkdownParser.Parse(md, Hoy);

        Assert.True(r.IsValid);
        Assert.Equal("Biología", r.Subject);
        Assert.Equal("Estudio", r.Type);
        Assert.Equal(new DateOnly(2026, 10, 10), r.StudyDate);
    }
}
