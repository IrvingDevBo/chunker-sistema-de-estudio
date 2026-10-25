using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 5.5: el ejemplo LITERAL de FORMATO-ACTUALIZAR-PREGUNTAS.md pasa por el parser del importador
/// sin errores de formato. Si alguien cambia el ejemplo del documento, este test obliga a revisarlo
/// (el bloque del .md lleva una nota que apunta aquí).
/// </summary>
public class CardUpdateFormatoDocTests
{
    // Copia EXACTA del bloque de ejemplo del documento (FORMATO-ACTUALIZAR-PREGUNTAS.md, "Ejemplo").
    private const string EjemploDelDocumento =
        """
        ^a1b2c3d4
        ¿Qué es un índice en una base de datos?
        ---
        Una estructura que acelera las búsquedas a costa de espacio y de escrituras más lentas.
        ===
        ^nueva-de a1b2c3d4
        ¿Y un índice compuesto?
        ---
        Cubre varias columnas en un orden; sirve para las consultas que filtran por ese prefijo.
        ===
        ¿Qué es una transacción ACID?
        ---
        Un conjunto de operaciones que es atómico, consistente, aislado y durable.
        ---
        Como mover dinero entre dos cuentas: o pasa todo, o no pasa nada.
        """;

    [Fact]
    public void El_Ejemplo_Del_Documento_No_Tiene_Errores_De_Formato()
    {
        var r = CardUpdateParser.Parse(EjemploDelDocumento);

        Assert.Empty(r.Errors);
        Assert.Equal(3, r.Cards.Count);
        Assert.Equal("a1b2c3d4", r.Cards[0].Marker);
        Assert.Equal("a1b2c3d4", r.Cards[1].NewFromMarker);
        Assert.Null(r.Cards[2].Marker);
        Assert.Null(r.Cards[2].NewFromMarker);
        Assert.Equal("Como mover dinero entre dos cuentas: o pasa todo, o no pasa nada.", r.Cards[2].Metaphor);
    }
}
