using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 6.1 (spec ai-tutor-review): los prompts de "Revisar con IA" ponen a la IA como TUTOR
/// (valida contra el recurso, explica y pide reformular, no reescribe) y piden el resultado en el
/// formato del importador con su <c>^marcador</c>. El de NOTA además pide las preguntas faltantes de
/// una en una; el de SELECCIÓN pide <c>^nueva-de</c> para partir y NO pide preguntas faltantes.
/// </summary>
public class TutorPromptsTests
{
    private static string Norm(string s) => s.Replace("\r\n", "\n");

    private static readonly List<TutorCard> DosTarjetas = new()
    {
        new TutorCard("abc12345", "¿Qué es un índice?", "Acelera la búsqueda.", null),
        new TutorCard("def67890", "¿Qué es ACID?", "Atómico, consistente, aislado, durable.", "Como un cajero."),
    };

    // ---------- Protocolo de tutor (los dos prompts) ----------

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Ambos_Prompts_Describen_El_Protocolo_De_Tutor(bool esNota)
    {
        var texto = Norm(esNota
            ? TutorPrompts.NoteReview("Mi nota", "El recurso de la nota.", DosTarjetas)
            : TutorPrompts.SelectionReview(new[] { ("Mi nota", "El recurso de la nota.") }, DosTarjetas));

        Assert.Contains("tutor", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("recurso", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("reformul", texto, StringComparison.OrdinalIgnoreCase); // pide reformular
        // No redacta las respuestas por el usuario.
        Assert.Contains("no reescrib", texto, StringComparison.OrdinalIgnoreCase);
        // Pide el resultado en el formato del importador, con el marcador.
        Assert.Contains("^marcador", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("===", texto);
    }

    [Fact]
    public void El_Prompt_Incluye_Las_Tarjetas_Con_Su_Marcador()
    {
        var texto = Norm(TutorPrompts.NoteReview("Mi nota", "Recurso", DosTarjetas));

        Assert.Contains("^abc12345", texto);
        Assert.Contains("¿Qué es un índice?", texto);
        Assert.Contains("^def67890", texto);
    }

    // ---------- Prompt de NOTA ----------

    [Fact]
    public void El_Prompt_De_Nota_Incluye_El_Recurso()
    {
        var texto = Norm(TutorPrompts.NoteReview("Mi nota", "Este es el recurso de la nota.", DosTarjetas));

        Assert.Contains("Este es el recurso de la nota.", texto);
    }

    [Fact]
    public void El_Prompt_De_Nota_Pide_Las_Preguntas_Faltantes_De_Una_En_Una()
    {
        var texto = Norm(TutorPrompts.NoteReview("Mi nota", "Recurso", DosTarjetas));

        Assert.Contains("faltan", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("una en una", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("¿estás de acuerdo?", texto, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Prompt de SELECCIÓN ----------

    [Fact]
    public void El_Prompt_De_Seleccion_Pide_Nueva_De_Y_No_Pide_Preguntas_Faltantes()
    {
        var texto = Norm(TutorPrompts.SelectionReview(
            new[] { ("Nota A", "Recurso A") }, DosTarjetas));

        Assert.Contains("^nueva-de", texto);
        // NO pide sugerir preguntas que faltan (eso es solo del prompt de nota).
        Assert.DoesNotContain("faltan", texto, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void El_Prompt_De_Seleccion_Incluye_Solo_Los_Recursos_Dados()
    {
        var texto = Norm(TutorPrompts.SelectionReview(
            new[] { ("Nota A", "Recurso de A"), ("Nota B", "Recurso de B") }, DosTarjetas));

        Assert.Contains("Recurso de A", texto);
        Assert.Contains("Recurso de B", texto);
        Assert.Contains("## Nota A", texto);
    }

    // ---------- Conexión y búsqueda profunda (8.2) ----------

    [Fact]
    public void El_Prompt_De_Conexion_Nombra_Los_Temas_E_Invierte_El_Protocolo()
    {
        var texto = Norm(TutorPrompts.ConnectionReview("C#", new[] { "Concurrencia", "GC" }));

        Assert.Contains("Concurrencia", texto);
        Assert.Contains("GC", texto);
        // Invierte: el usuario responde primero.
        Assert.Contains("espera mi respuesta primero", texto, StringComparison.OrdinalIgnoreCase);
        // Pide título, fuentes y el formato del importador.
        Assert.Contains("# título", texto);
        Assert.Contains("## Fuentes", texto);
        Assert.Contains("===", texto);
    }

    [Fact]
    public void El_Prompt_De_Busqueda_Profunda_Pide_Escenarios_Y_Fuentes()
    {
        var texto = Norm(TutorPrompts.DeepSearchReview("Sistemas operativos"));

        Assert.Contains("escenarios reales", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("fuentes", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("espera mi respuesta primero", texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("## Fuentes", texto);
    }
}
