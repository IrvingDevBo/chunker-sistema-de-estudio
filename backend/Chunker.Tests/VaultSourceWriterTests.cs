using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de <see cref="VaultSourceWriter"/> (Fase 1 del puente al vault). Se escriben ANTES del
/// código (SDD+TDD): nacen en rojo y pasan en verde con la rama recalled-chunk. Trabajan sobre una
/// Note en memoria: sin BD, sin HTTP, sin disco. Fuente de verdad del formato: CONTRATO-SECOND-BRAIN.md,
/// Parte 1 (sección 1.1).
/// </summary>
public class VaultSourceWriterRecalledChunkTests
{
    private static readonly Guid NoteId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    // Construye una nota "verificada" típica: materia Matemática / tema Álgebra, dos tags
    // y cuerpo dictado de memoria. Los parámetros opcionales cambian solo lo que cada test mira.
    private static Note CrearNota(string? courseUrl = null, string? metaphor = null)
    {
        var subject = new Subject { Id = Guid.NewGuid(), Name = "Matemática", CourseUrl = courseUrl };
        var topic = new Topic { Id = Guid.NewGuid(), Name = "Álgebra", Subject = subject };

        return new Note
        {
            Id = NoteId,
            Title = "Mi Nota",
            Body = "Contenido dictado de memoria.",
            Metaphor = metaphor,
            Topic = topic,
            CreatedAt = new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc),
            Tags = new List<Tag>
            {
                new() { Id = Guid.NewGuid(), Name = "zeta" },
                new() { Id = Guid.NewGuid(), Name = "alfa" },
            },
        };
    }

    private static Card CrearTarjeta(string guid, string pregunta, string respuesta) => new()
    {
        Id = Guid.Parse(guid),
        Question = pregunta,
        Answer = respuesta,
        CreatedAt = new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc),
    };

    [Fact]
    public void Frontmatter_Declara_Las_Constantes_Del_Contrato_Para_Recalled_Chunk()
    {
        // QUÉ: identidad estable y constantes (type, origin, origin_id, source_kind, lang, status).
        // POR QUÉ: el Second Brain identifica el artefacto solo por origin_id y lo ruta por source_kind.
        var md = VaultSourceWriter.Generate(CrearNota());

        Assert.StartsWith("---\n", md);
        Assert.Contains("type: source\n", md);
        Assert.Contains("origin: chunker\n", md);
        Assert.Contains($"origin_id: chunker-{NoteId}\n", md);
        Assert.Contains("source_kind: recalled-chunk\n", md);
        Assert.Contains("lang: und\n", md);
        Assert.Contains("status: undistilled\n", md);
    }

    [Fact]
    public void El_Cuerpo_Va_En_La_Seccion_Content_Bajo_El_Titulo()
    {
        var md = VaultSourceWriter.Generate(CrearNota());

        Assert.Contains("# Mi Nota\n", md);
        Assert.Contains("## Content\nContenido dictado de memoria.\n", md);
    }

    [Fact]
    public void Con_Metafora_Emite_La_Seccion_Metaphor()
    {
        var md = VaultSourceWriter.Generate(CrearNota(metaphor: "Es como un rompecabezas."));

        Assert.Contains("## Metaphor (from Chunker — archive only)\nEs como un rompecabezas.\n", md);
    }

    [Fact]
    public void Sin_Metafora_No_Emite_La_Seccion_Metaphor()
    {
        // POR QUÉ: el contrato dice "omite secciones que no apliquen"; nada de secciones vacías.
        var md = VaultSourceWriter.Generate(CrearNota());

        Assert.DoesNotContain("## Metaphor", md);
    }

    [Fact]
    public void Las_Tarjetas_Viajan_Como_Lista_Inerta_Con_Id_Completo_Pregunta_Y_Respuesta()
    {
        // QUÉ: Q&A como datos (id + Q + A), no como flashcards nativas del vault.
        // POR QUÉ: el contrato dice que el Q&A alimenta el existing_qa del Flujo B y nunca se convierte.
        var nota = CrearNota();
        nota.Cards.Add(CrearTarjeta("aaaaaaaa-0000-0000-0000-000000000000", "¿Pregunta uno?", "Respuesta uno"));

        var md = VaultSourceWriter.Generate(nota);

        Assert.Contains(
            "## Q&A (generated in Chunker — archive only, do not review here)\n" +
            "- id: chunker-aaaaaaaa-0000-0000-0000-000000000000\n" +
            "  Q: ¿Pregunta uno?\n" +
            "  A: Respuesta uno\n",
            md);
    }

    [Fact]
    public void La_Respuesta_Multilinea_Se_Aplana_A_Una_Sola_Linea()
    {
        // POR QUÉ: cada tarjeta debe ocupar exactamente su bloque de lista; un salto de línea
        // dentro de la respuesta rompería la estructura id/Q/A del artefacto.
        var nota = CrearNota();
        nota.Cards.Add(CrearTarjeta("bbbbbbbb-0000-0000-0000-000000000000", "¿Dos?", "Primera\nSegunda\r\nTercera"));

        var md = VaultSourceWriter.Generate(nota);

        Assert.Contains("  A: Primera Segunda Tercera\n", md);
    }

    [Fact]
    public void Sin_Tarjetas_No_Emite_La_Seccion_QA()
    {
        var md = VaultSourceWriter.Generate(CrearNota());

        Assert.DoesNotContain("## Q&A", md);
    }

    [Fact]
    public void El_Artefacto_Es_Texto_Inerte_Sin_flashcards_dobles_dospuntos_ni_marcadores()
    {
        // QUÉ: regla inviolable 2 del contrato. POR QUÉ: si el vault ve #flashcards, :: o ^, la nota
        // entra al motor de repaso del vault, algo que Chunker nunca debe provocar.
        var nota = CrearNota(metaphor: "Una metáfora.");
        nota.Cards.Add(CrearTarjeta("cccccccc-0000-0000-0000-000000000000", "¿Tres?", "Tres"));

        var md = VaultSourceWriter.Generate(nota);

        Assert.DoesNotContain("#flashcards", md);
        Assert.DoesNotContain("::", md);
        Assert.DoesNotContain("^", md);
    }

    [Fact]
    public void Course_url_aparece_solo_si_la_materia_la_tiene()
    {
        var md = VaultSourceWriter.Generate(CrearNota(courseUrl: "https://ej.com/curso"));

        Assert.Contains("course_url: \"https://ej.com/curso\"\n", md);
    }

    [Fact]
    public void Course_url_no_aparece_si_la_materia_no_la_tiene()
    {
        // POR QUÉ: un valor vacío o un marcador "no existe" en el .md sería ruido para el Second Brain.
        var md = VaultSourceWriter.Generate(CrearNota());

        Assert.DoesNotContain("course_url", md);
    }

    [Fact]
    public void La_Salida_Es_Determinista_Sin_importar_el_orden_de_tags_ni_tarjetas()
    {
        // QUÉ: orden fijo de tags (alfabético) y de tarjetas (por id).
        // POR QUÉ: el hash de exportación (4.3) compara el texto emitido; si el orden de las
        // colecciones de EF cambia entre corridas, el hash cambiaría sin que cambie el contenido.
        var a = CrearNota();
        a.Cards.Add(CrearTarjeta("aaaaaaaa-0000-0000-0000-000000000000", "¿Uno?", "Uno"));
        a.Cards.Add(CrearTarjeta("bbbbbbbb-0000-0000-0000-000000000000", "¿Dos?", "Dos"));

        var b = CrearNota();
        b.Tags = b.Tags.Reverse().ToList();
        b.Cards.Add(CrearTarjeta("bbbbbbbb-0000-0000-0000-000000000000", "¿Dos?", "Dos"));
        b.Cards.Add(CrearTarjeta("aaaaaaaa-0000-0000-0000-000000000000", "¿Uno?", "Uno"));

        var mdA = VaultSourceWriter.Generate(a);
        var mdB = VaultSourceWriter.Generate(b);

        Assert.Equal(mdA, mdB);
        Assert.Contains("tags: [\"alfa\", \"zeta\"]\n", mdA);
        Assert.True(mdA.IndexOf("aaaaaaaa", StringComparison.Ordinal) < mdA.IndexOf("bbbbbbbb", StringComparison.Ordinal));
    }

    [Fact]
    public void Se_Omite_el_tag_flashcards_del_frontmatter_y_conserva_los_demas()
    {
        // QUÉ: guarda del export (spec vault-export, "El artefacto nunca incluye un tag llamado
        // flashcards"). POR QUÉ: "flashcards" es el único tag que activa el motor de repaso del
        // vault; si sale en el frontmatter, la nota se convierte en tarjetas no deseadas.
        // El tag "python" debe seguir apareciendo porque es temático e inocuo.
        var nota = CrearNota();
        nota.Tags = new List<Tag>
        {
            new() { Id = Guid.NewGuid(), Name = "flashcards" },
            new() { Id = Guid.NewGuid(), Name = "python" },
        };

        var md = VaultSourceWriter.Generate(nota);

        Assert.Contains("tags: [\"python\"]\n", md);
        Assert.DoesNotContain("flashcards", md);
    }

    [Fact]
    public void Se_Omite_el_tag_Flashcards_con_mayusculas_porque_la_comparacion_es_insensible()
    {
        // QUÉ: la comparación del nombre del tag ignora mayúsculas. POR QUÉ: el vault interpreta
        // el tag sin distinguir caso, así que "Flashcards" activaría el mismo motor de repaso que
        // "flashcards" y también debe quedar fuera del artefacto.
        var nota = CrearNota();
        nota.Tags = new List<Tag>
        {
            new() { Id = Guid.NewGuid(), Name = "Flashcards" },
            new() { Id = Guid.NewGuid(), Name = "python" },
        };

        var md = VaultSourceWriter.Generate(nota);

        Assert.Contains("tags: [\"python\"]\n", md);
        Assert.DoesNotContain("Flashcards", md);
    }

    [Fact]
    public void El_Codigo_Del_Cuerpo_Viaja_Verbatim_En_Content_Sin_Alterarse()
    {
        // QUÉ: caracterización del escenario "El código del cuerpo viaja sin alterarse" (spec
        // vault-export). Un cuerpo con "std::vector" y un bloque mermaid con ":::" debe salir
        // tal cual en la sección ## Content.
        // POR QUÉ: "::" y ":::" parecen marcadores de repaso (separador de tarjeta nativa), pero
        // aquí son contenido legítimo. Si el export los tocara, el código del usuario quedaría
        // corrompido y el vault lo leería distinto de lo que se escribió en Chunker.
        // Nace en verde: el código de producción ya emite note.Body verbatim; este test solo
        // fija ese comportamiento para que no se rompa en el futuro.
        const string cuerpo =
            "Usa std::vector<int> para guardar los datos.\n" +
            "```mermaid\n" +
            "graph LR\n" +
            "    A[Inicio]:::paso --> B[Fin]:::paso\n" +
            "```";
        var nota = CrearNota();
        nota.Body = cuerpo;

        var md = VaultSourceWriter.Generate(nota);

        // Se comprueba el bloque completo, incluido el ":::" y "std::" intactos, justo tras el
        // encabezado de la sección.
        Assert.Contains("## Content\n" + cuerpo + "\n", md);
        Assert.Contains("std::vector<int>", md);
        Assert.Contains("A[Inicio]:::paso --> B[Fin]:::paso", md);
    }
}

/// <summary>
/// Tests de la clase <c>reference</c> (nota con <c>IsReference = true</c>). Según el contrato
/// (sección 1.5) es material de consulta: SIN Q&amp;A y SIN metáfora, aunque la nota las tuviera.
/// </summary>
public class VaultSourceWriterReferenceTests
{
    private static readonly Guid NoteId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static Note CrearReferencia(string? courseUrl = null)
    {
        var subject = new Subject { Id = Guid.NewGuid(), Name = "Docker", CourseUrl = courseUrl };
        var topic = new Topic { Id = Guid.NewGuid(), Name = "Configuración", Subject = subject };

        return new Note
        {
            Id = NoteId,
            Title = "Variables de entorno",
            Body = "Se pasan con -e en docker run.",
            Topic = topic,
            IsReference = true,
            CreatedAt = new DateTime(2026, 4, 2, 0, 0, 0, DateTimeKind.Utc),
            Tags = new List<Tag> { new() { Id = Guid.NewGuid(), Name = "docker" } },
        };
    }

    [Fact]
    public void Frontmatter_Declara_source_kind_reference_y_no_recalled_chunk()
    {
        // POR QUÉ: source_kind decide el ruteo en el vault; una referencia etiquetada como
        // recalled-chunk se archivaría como recuerdo cuajado, lo que el contrato no permite.
        var md = VaultSourceWriter.Generate(CrearReferencia());

        Assert.Contains("type: source\n", md);
        Assert.Contains("origin: chunker\n", md);
        Assert.Contains($"origin_id: chunker-{NoteId}\n", md);
        Assert.Contains("source_kind: reference\n", md);
        Assert.DoesNotContain("recalled-chunk", md);
        Assert.Contains("lang: und\n", md);
        Assert.Contains("status: undistilled\n", md);
    }

    [Fact]
    public void El_Cuerpo_Va_En_Content()
    {
        var md = VaultSourceWriter.Generate(CrearReferencia());

        Assert.Contains("# Variables de entorno\n", md);
        Assert.Contains("## Content\nSe pasan con -e en docker run.\n", md);
    }

    [Fact]
    public void No_Emite_Qa_Ni_Metaphor_aunque_la_nota_los_tenga()
    {
        // QUÉ: la referencia NUNCA lleva Q&A ni metáfora. POR QUÉ: el contrato (1.5) dice
        // "SIN ## Q&A y SIN metáfora"; si la nota trae datos de estudio, no deben salir aquí.
        var nota = CrearReferencia();
        nota.Metaphor = "Una metáfora que no debe salir.";
        nota.Cards.Add(new Card
        {
            Id = Guid.Parse("dddddddd-0000-0000-0000-000000000000"),
            Question = "¿No debe salir?",
            Answer = "No",
            CreatedAt = new DateTime(2026, 4, 2, 0, 0, 0, DateTimeKind.Utc),
        });

        var md = VaultSourceWriter.Generate(nota);

        Assert.DoesNotContain("## Q&A", md);
        Assert.DoesNotContain("## Metaphor", md);
        Assert.DoesNotContain("chunker-dddddddd", md);
    }

    [Fact]
    public void Course_url_aparece_solo_si_la_materia_la_tiene()
    {
        var conUrl = VaultSourceWriter.Generate(CrearReferencia(courseUrl: "https://ej.com/docker"));
        var sinUrl = VaultSourceWriter.Generate(CrearReferencia());

        Assert.Contains("course_url: \"https://ej.com/docker\"\n", conUrl);
        Assert.DoesNotContain("course_url", sinUrl);
    }

    [Fact]
    public void No_Emite_chunker_links_porque_el_contrato_no_lo_define_para_reference()
    {
        // POR QUÉ: el frontmatter de reference del contrato (1.5) no lista chunker_links; solo
        // recalled-chunk lo lleva. Este test fija esa frontera.
        var nota = CrearReferencia();
        nota.OutgoingLinks.Add(new NoteLink { Id = Guid.NewGuid(), ToNoteId = Guid.NewGuid() });

        var md = VaultSourceWriter.Generate(nota);

        Assert.DoesNotContain("chunker_links", md);
    }
}

/// <summary>
/// Tests del nombre de archivo del artefacto: título saneado + sufijo por clase, según el
/// contrato (1.1 y 1.5): <c>(source)</c> para recalled-chunk y <c>(reference)</c> para reference.
/// </summary>
public class VaultSourceWriterFileNameTests
{
    private static Note CrearNota(string titulo, bool esReferencia = false) => new()
    {
        Id = Guid.NewGuid(),
        Title = titulo,
        Body = "cuerpo",
        IsReference = esReferencia,
    };

    [Fact]
    public void Recalled_chunk_se_nombra_con_sufijo_source()
    {
        // Ejemplo literal de la spec (vault-export, requisito de nombre de archivo).
        Assert.Equal("Hooks de React (source).md", VaultSourceWriter.FileName(CrearNota("Hooks de React")));
    }

    [Fact]
    public void Reference_se_nombra_con_sufijo_reference()
    {
        Assert.Equal("Variables de entorno (reference).md",
            VaultSourceWriter.FileName(CrearNota("Variables de entorno", esReferencia: true)));
    }

    [Fact]
    public void Caracteres_prohibidos_del_titulo_se_reemplazan()
    {
        // Los nueve caracteres prohibidos: / \ : * ? " < > |  (cada uno pasa a "-").
        var nota = CrearNota("a/b\\c:d*e?f\"g<h>i|j");

        Assert.Equal("a-b-c-d-e-f-g-h-i-j (source).md", VaultSourceWriter.FileName(nota));
    }

    [Fact]
    public void Titulo_con_dos_puntos_no_rompe_el_nombre()
    {
        // ":" es carácter prohibido en Windows: sale del nombre (se sustituye por "-", como
        // NoteMarkdownExporter) y el sufijo de la clase se mantiene intacto.
        Assert.Equal("React- Hooks (reference).md",
            VaultSourceWriter.FileName(CrearNota("React: Hooks", esReferencia: true)));
    }
}

/// <summary>
/// Refuerzo (pasada independiente del tester, modo B): casos borde de la guarda del tag
/// <c>flashcards</c> y del contenido verbatim del cuerpo. Solo fijan comportamiento que el
/// código actual ya cumple; no sustituyen a los tests del coder.
/// </summary>
public class VaultSourceWriterRefuerzoTests
{
    private static Note CrearNota(params string[] tags) => new()
    {
        Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
        Title = "Nota de refuerzo",
        Body = "cuerpo",
        CreatedAt = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc),
        Tags = tags.Select(n => new Tag { Id = Guid.NewGuid(), Name = n }).ToList(),
    };

    [Fact]
    public void Si_flashcards_es_el_unico_tag_no_se_emite_la_linea_tags()
    {
        // QUÉ: con un único tag y filtrado, la lista queda vacía y NO debe aparecer "tags: []".
        // POR QUÉ: una línea tags vacía sería ruido en el frontmatter; el contrato omite campos sin dato.
        var md = VaultSourceWriter.Generate(CrearNota("flashcards"));

        Assert.DoesNotContain("tags:", md);
        Assert.DoesNotContain("flashcards", md);
    }

    [Fact]
    public void Solo_se_filtra_el_nombre_exacto_flashcards_no_los_que_lo_contienen()
    {
        // QUÉ: "flashcards-extra" y "mis-flashcards" son tags temáticos distintos.
        // POR QUÉ: el motor del vault solo se activa con el tag exacto; filtrar por subcadena
        // ocultaría etiquetas legítimas del usuario sin motivo.
        var md = VaultSourceWriter.Generate(CrearNota("flashcards-extra", "mis-flashcards"));

        Assert.Contains("tags: [\"flashcards-extra\", \"mis-flashcards\"]\n", md);
    }

    [Fact]
    public void Tag_con_espacios_se_emite_entre_comillas_sin_alterarlo()
    {
        // POR QUÉ: un tag multipalabra con espacio rompería el YAML sin comillas; con comillas
        // el valor se lee como texto literal.
        var md = VaultSourceWriter.Generate(CrearNota("machine learning"));

        Assert.Contains("tags: [\"machine learning\"]\n", md);
    }

    [Fact]
    public void Tag_con_comillas_se_escapa_para_no_romper_el_frontmatter()
    {
        // POR QUÉ: una comilla doble sin escapar cerraría la cadena YAML antes de tiempo.
        var md = VaultSourceWriter.Generate(CrearNota("a\"b"));

        Assert.Contains("tags: [\"a\\\"b\"]\n", md);
    }

    [Fact]
    public void Bloque_sin_cerrar_y_codigo_inline_pegado_viajan_verbatim_en_content()
    {
        // QUÉ: el export no interpreta Markdown; el cuerpo tal cual va a ## Content.
        // POR QUÉ: un fence sin cerrar no debe provocar pérdida de contenido en el artefacto.
        const string cuerpo = "Antes de todo`x`y\n```python\nprint(1)";
        var nota = CrearNota();
        nota.Body = cuerpo;

        var md = VaultSourceWriter.Generate(nota);

        Assert.Contains("## Content\n" + cuerpo + "\n", md);
    }

    [Fact]
    public void Bloque_mermaid_vacio_viaja_verbatim_en_content()
    {
        // POR QUÉ: un bloque vacío no debe colapsar ni eliminar sus delimitadores.
        const string cuerpo = "```mermaid\n```";
        var nota = CrearNota();
        nota.Body = cuerpo;

        var md = VaultSourceWriter.Generate(nota);

        Assert.Contains("## Content\n" + cuerpo + "\n", md);
    }

    [Fact]
    public void Tag_flashcards_con_almohadilla_se_filtra_y_conserva_los_demas()
    {
        // QUÉ: un tag escrito como "#flashcards" (con '#') debe tratarse igual que "flashcards".
        // POR QUÉ: NoteService solo normaliza espacios y mayúsculas; el '#' inicial llega intacto.
        // Si pasara al frontmatter, el vault lo leería como el tag que activa el motor de repaso,
        // y el contrato prohíbe que el artefacto contenga "#flashcards".
        var md = VaultSourceWriter.Generate(CrearNota("#flashcards", "python"));

        Assert.DoesNotContain("#flashcards", md);
        Assert.Contains("tags: [\"python\"]\n", md);
    }
}
