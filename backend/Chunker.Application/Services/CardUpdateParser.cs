using System.Text.RegularExpressions;

namespace Chunker.Application.Services;

/// <summary>
/// Una tarjeta ya estructurada del texto de "Actualizar preguntas" (spec card-update-import, 5.1).
/// <paramref name="Index"/> es el número de tarjeta (1..n) para nombrarla en los errores.
/// <paramref name="Marker"/> (de <c>^xxxxxxxx</c>) pide actualizar esa tarjeta;
/// <paramref name="NewFromMarker"/> (de <c>^nueva-de xxxxxxxx</c>) pide crear una nueva en la
/// nota de esa tarjeta. Las dos son nulas en una tarjeta sin línea de metadatos.
/// </summary>
public record ParsedCardUpdate(
    int Index,
    string? Marker,
    string? NewFromMarker,
    string Question,
    string Answer,
    string? Metaphor);

/// <summary>Resultado del parseo: las tarjetas bien formadas y los errores (una tarjeta con error NO entra en <see cref="Cards"/>).</summary>
public record CardUpdateParseResult(
    IReadOnlyList<ParsedCardUpdate> Cards,
    IReadOnlyList<string> Errors);

/// <summary>
/// Parser PURO del importador "Actualizar preguntas" (spec card-update-import, design D4).
///
/// POR QUÉ vive en el backend y no reutiliza <c>parseBatch</c> del frontend: el importador aplica
/// reglas que tienen que ser verdad del servidor (marcador global, todo-o-nada). El parser de Bancos
/// sigue como está; este es el que entiende la PRIMERA línea de metadatos (<c>^marcador</c> /
/// <c>^nueva-de marcador</c>) que ancla el round-trip con la IA.
///
/// El marcador son los 8 hex del Id de la tarjeta (<see cref="Chunker.Domain.Entities.Card.Marker"/>).
/// </summary>
public static class CardUpdateParser
{
    // Líneas separadoras, igual que el parser de Bancos (banksService.parseBatch).
    private static readonly Regex CardSeparator = new(@"^===\s*$", RegexOptions.Multiline);
    private static readonly Regex SegmentSeparator = new(@"^---\s*$", RegexOptions.Multiline);

    // Marcador: 8 hex. nueva-de: la palabra clave + un marcador.
    private static readonly Regex MarkerLine = new(@"^\^([0-9a-fA-F]{8})$");
    private static readonly Regex NewFromLine = new(@"^\^nueva-de\s+([0-9a-fA-F]{8})$");

    public static CardUpdateParseResult Parse(string? text)
    {
        var cards = new List<ParsedCardUpdate>();
        var errors = new List<string>();

        var bloques = CardSeparator.Split(text ?? string.Empty)
            .Where(b => !string.IsNullOrWhiteSpace(b))
            .ToList();

        for (var i = 0; i < bloques.Count; i++)
        {
            var numero = i + 1;
            ParseBlock(bloques[i], numero, cards, errors);
        }

        return new CardUpdateParseResult(cards, errors);
    }

    private static void ParseBlock(string bloque, int numero, List<ParsedCardUpdate> cards, List<string> errors)
    {
        // Partimos en líneas para aislar la PRIMERA (posible metadato). El resto se
        // vuelve a unir y se parte por "---": así una respuesta multilínea con código
        // queda intacta (solo se recorta el espacio de los extremos de cada segmento).
        var lineas = bloque.Replace("\r\n", "\n").Split('\n');
        var primeraReal = Array.FindIndex(lineas, l => l.Trim().Length > 0);
        if (primeraReal < 0) return; // bloque en blanco: se ignora

        string? marker = null;
        string? newFrom = null;
        var inicioCuerpo = primeraReal;

        var primera = lineas[primeraReal].Trim();
        if (primera.StartsWith('^'))
        {
            var nueva = NewFromLine.Match(primera);
            var marca = MarkerLine.Match(primera);
            if (nueva.Success)
                newFrom = nueva.Groups[1].Value.ToLowerInvariant();
            else if (marca.Success)
                marker = marca.Groups[1].Value.ToLowerInvariant();
            else
            {
                errors.Add($"Tarjeta {numero}: la línea de metadatos está mal formada " +
                           "(usa \"^xxxxxxxx\" o \"^nueva-de xxxxxxxx\" con los 8 caracteres del marcador).");
                return;
            }
            inicioCuerpo = primeraReal + 1;
        }

        var cuerpo = string.Join('\n', lineas.Skip(inicioCuerpo));
        var partes = SegmentSeparator.Split(cuerpo);
        if (partes.Length < 2 || partes.Length > 3)
        {
            errors.Add(partes.Length < 2
                ? $"Tarjeta {numero}: falta el separador \"---\" entre pregunta y respuesta."
                : $"Tarjeta {numero}: demasiados separadores \"---\" (máximo: pregunta, respuesta y metáfora).");
            return;
        }

        var question = partes[0].Trim();
        var answer = partes[1].Trim();
        var metaphor = partes.Length == 3 ? partes[2].Trim() : null;
        if (question.Length == 0 || answer.Length == 0)
        {
            errors.Add($"Tarjeta {numero}: la pregunta o la respuesta está vacía.");
            return;
        }

        cards.Add(new ParsedCardUpdate(
            numero, marker, newFrom, question, answer,
            string.IsNullOrWhiteSpace(metaphor) ? null : metaphor));
    }
}
