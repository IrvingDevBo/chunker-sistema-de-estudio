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

    // ---------- CreateInitial ----------

    [Fact]
    public void CreateInitial_Devuelve_Agenda_Con_Valores_Semilla()
    {
        var antes = DateTime.UtcNow;
        var cardId = Guid.NewGuid();

        var s = Sm2Scheduler.CreateInitial(cardId);

        var despues = DateTime.UtcNow;

        Assert.NotEqual(Guid.Empty, s.Id);
        Assert.Equal(cardId, s.CardId);
        Assert.Equal(0, s.Interval);
        Assert.Equal(2.5, s.EaseFactor, 2);
        Assert.Equal(0, s.Repetitions);
        Assert.Null(s.LastResult);
        // ProximoRepaso = DateTime.UtcNow en el momento de la llamada (tarjeta
        // nueva entra "para hoy"); se verifica el rango en vez de un literal.
        Assert.InRange(s.NextReview, antes, despues);
    }

    // ---------- CreateInitial con fecha (backdating) ----------

    // QUÉ: la sobrecarga CreateInitial(cardId, firstReview) crea una agenda
    // sembrada igual que la normal (Intervalo=0, Ease=2.5, Repeticiones=0, sin
    // LastResult) pero con NextReview anclado a la fecha recibida.
    // POR QUÉ (LHTL / backdating D2): la carga en bloque de un curso estudiado
    // offline necesita que el PRIMER repaso caiga en "fecha-estudio + 1 día" y no
    // "hoy". Sembrar Repeticiones=0 y LastResult=null preserva el anti-ilusión:
    // no se fabrica historial de aciertos; lo único retrodatado es cuándo asoma.
    [Fact]
    public void CreateInitial_Con_Fecha_Siembra_Valores_Y_Ancla_NextReview()
    {
        var cardId = Guid.NewGuid();
        var primerRepaso = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);

        var s = Sm2Scheduler.CreateInitial(cardId, primerRepaso);

        Assert.NotEqual(Guid.Empty, s.Id);
        Assert.Equal(cardId, s.CardId);
        Assert.Equal(0, s.Interval);
        Assert.Equal(2.5, s.EaseFactor, 2);
        Assert.Equal(0, s.Repetitions);
        Assert.Null(s.LastResult); // sin historial fabricado
        Assert.Equal(primerRepaso, s.NextReview);
    }

    // QUÉ: una fecha ancla en el pasado queda tal cual (la tarjeta nace vencida).
    // POR QUÉ: un curso estudiado hace días debe reflejar el atraso real en la
    // cola, sin fabricar urgencia ni recortar la fecha a "hoy".
    [Fact]
    public void CreateInitial_Con_Fecha_Pasada_Queda_Vencida()
    {
        var pasado = new DateTime(2020, 5, 10, 0, 0, 0, DateTimeKind.Utc);

        var s = Sm2Scheduler.CreateInitial(Guid.NewGuid(), pasado);

        Assert.Equal(pasado, s.NextReview);
        Assert.Equal(0, s.Repetitions);
        Assert.Null(s.LastResult);
    }

    // QUÉ: regresión del alta normal. CreateInitial(cardId) delega en la
    // sobrecarga con UtcNow, por lo que su NextReview sigue cayendo entre el
    // antes y el después de la llamada (idéntico al comportamiento histórico).
    // POR QUÉ: la delegación no debe cambiar el alta de una tarjeta nueva; este
    // test blinda que seguir el camino nuevo no altera el viejo.
    [Fact]
    public void CreateInitial_Sin_Fecha_Delega_En_UtcNow_Y_Entra_Para_Hoy()
    {
        var antes = DateTime.UtcNow;

        var s = Sm2Scheduler.CreateInitial(Guid.NewGuid());

        var despues = DateTime.UtcNow;
        Assert.InRange(s.NextReview, antes, despues);
    }

    // ---------- Aplicar: OtraVez ----------

    [Fact]
    public void Apply_OtraVez_Resetea_Repeticiones_E_Intervalo_Y_Vuelve_Hoy()
    {
        var s = Sm2Scheduler.CreateInitial(Guid.NewGuid());
        s.Repetitions = 3;
        s.Interval = 15;
        s.EaseFactor = 2.5;

        Sm2Scheduler.Apply(s, Grade.Again, Ahora);

        Assert.Equal(0, s.Repetitions);
        Assert.Equal(0, s.Interval);
        Assert.Equal(2.3, s.EaseFactor, 2); // 2.5 - 0.20
        Assert.Equal(Ahora, s.NextReview);
        Assert.Equal("otraVez", s.LastResult);
    }

    [Fact]
    public void Apply_OtraVez_Repetido_Tiene_Piso_De_Ease_1_3()
    {
        var s = Sm2Scheduler.CreateInitial(Guid.NewGuid()); // EaseFactor = 2.5

        // 2.5 -> 2.3 -> 2.1 -> 1.9 -> 1.7 -> 1.5 -> 1.3 (6ta vez ya toca el piso)
        for (var i = 0; i < 6; i++)
        {
            Sm2Scheduler.Apply(s, Grade.Again, Ahora);
        }

        Assert.Equal(1.3, s.EaseFactor, 2);

        // una 7ma falla intentaría bajar a 1.1, pero el piso lo retiene en 1.3
        Sm2Scheduler.Apply(s, Grade.Again, Ahora);

        Assert.Equal(1.3, s.EaseFactor, 2);
    }

    // ---------- Aplicar: Dificil ----------

    [Fact]
    public void Apply_Dificil_Desde_Intervalo_Cero_Da_Intervalo_1()
    {
        var s = Sm2Scheduler.CreateInitial(Guid.NewGuid()); // Intervalo = 0, Ease = 2.5

        Sm2Scheduler.Apply(s, Grade.Hard, Ahora);

        // A3: Max(Intervalo + 1, round(Intervalo × 1.2)) con piso de 1 = max(1, 0) = 1.
        Assert.Equal(1, s.Interval);
        Assert.Equal(1, s.Repetitions);
        Assert.Equal(2.35, s.EaseFactor, 2); // 2.5 - 0.15
        Assert.Equal(Ahora.AddDays(1), s.NextReview);
        Assert.Equal("dificil", s.LastResult);
    }

    // A3 (spec spaced-repetition-scheduling): "Difícil" crece ×1.2 pero SIEMPRE al menos +1 día.
    // Antes 1→1 y 2→2 (×1.2 redondeado no movía la tarjeta).
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    [InlineData(8, 10)]
    [InlineData(10, 12)]
    public void Apply_Dificil_Crece_Por_1_2_Pero_Al_Menos_Un_Dia_Mas(int intervaloPrevio, int esperado)
    {
        var s = Sm2Scheduler.CreateInitial(Guid.NewGuid());
        s.Interval = intervaloPrevio;

        Sm2Scheduler.Apply(s, Grade.Hard, Ahora);

        Assert.Equal(esperado, s.Interval);
        Assert.Equal(Ahora.AddDays(esperado), s.NextReview);
    }

    [Fact]
    public void Apply_Dificil_Desde_Intervalo_Mayor_Crece_Por_1_2()
    {
        var s = Sm2Scheduler.CreateInitial(Guid.NewGuid());
        s.Interval = 5;
        s.EaseFactor = 2.5;

        Sm2Scheduler.Apply(s, Grade.Hard, Ahora);

        // 5 * 1.2 = 6.0 -> round = 6
        Assert.Equal(6, s.Interval);
        Assert.Equal(2.35, s.EaseFactor, 2);
        Assert.Equal(Ahora.AddDays(6), s.NextReview);
    }

    // ---------- Aplicar: Bien ----------

    [Fact]
    public void Apply_Bien_Encadenado_Usa_1_6_Y_Luego_Intervalo_Por_Ease()
    {
        var s = Sm2Scheduler.CreateInitial(Guid.NewGuid()); // EaseFactor = 2.5

        Sm2Scheduler.Apply(s, Grade.Good, Ahora); // 1ra vez
        Assert.Equal(1, s.Interval);
        Assert.Equal(1, s.Repetitions);
        Assert.Equal(2.5, s.EaseFactor, 2); // "Bien" no toca el ease
        Assert.Equal("bien", s.LastResult);

        Sm2Scheduler.Apply(s, Grade.Good, Ahora); // 2da vez
        Assert.Equal(6, s.Interval);
        Assert.Equal(2, s.Repetitions);
        Assert.Equal(2.5, s.EaseFactor, 2);

        Sm2Scheduler.Apply(s, Grade.Good, Ahora); // 3ra vez: round(6 * 2.5)
        Assert.Equal(15, s.Interval);
        Assert.Equal(3, s.Repetitions);
        Assert.Equal(2.5, s.EaseFactor, 2);
        Assert.Equal(Ahora.AddDays(15), s.NextReview);
    }

    // ---------- Aplicar: Facil ----------

    [Fact]
    public void Apply_Facil_Encadenado_Usa_2_8_Y_Luego_Intervalo_Por_Ease_Por_1_3_Y_Sube_Ease()
    {
        var s = Sm2Scheduler.CreateInitial(Guid.NewGuid()); // EaseFactor = 2.5

        Sm2Scheduler.Apply(s, Grade.Easy, Ahora); // 1ra vez
        Assert.Equal(2, s.Interval);
        Assert.Equal(1, s.Repetitions);
        Assert.Equal(2.65, s.EaseFactor, 2); // 2.5 + 0.15
        Assert.Equal("facil", s.LastResult);

        Sm2Scheduler.Apply(s, Grade.Easy, Ahora); // 2da vez
        Assert.Equal(8, s.Interval);
        Assert.Equal(2, s.Repetitions);
        Assert.Equal(2.80, s.EaseFactor, 2); // 2.65 + 0.15

        Sm2Scheduler.Apply(s, Grade.Easy, Ahora); // 3ra vez: round(8 * 2.80 * 1.3)
        Assert.Equal(29, s.Interval); // 8 * 2.80 = 22.4; * 1.3 = 29.12 -> round = 29
        Assert.Equal(3, s.Repetitions);
        Assert.Equal(2.95, s.EaseFactor, 2); // 2.80 + 0.15
        Assert.Equal(Ahora.AddDays(29), s.NextReview);
    }

    // ---------- Serialize / Parse ----------

    [Theory]
    [InlineData(Grade.Again, "otraVez")]
    [InlineData(Grade.Hard, "dificil")]
    [InlineData(Grade.Good, "bien")]
    [InlineData(Grade.Easy, "facil")]
    public void Serialize_Mapea_Cada_Grade_A_Su_Texto(Grade c, string esperado)
    {
        Assert.Equal(esperado, Sm2Scheduler.Serialize(c));
    }

    // A4 (spec spaced-repetition-scheduling): Parse ignora mayúsculas y espacios de los bordes.
    [Theory]
    [InlineData("otraVez", Grade.Again)]
    [InlineData("dificil", Grade.Hard)]
    [InlineData("bien", Grade.Good)]
    [InlineData("facil", Grade.Easy)]
    [InlineData("Bien", Grade.Good)]
    [InlineData(" OTRAVEZ ", Grade.Again)]
    [InlineData("oTrAvEz", Grade.Again)]
    public void Parse_Mapea_Texto_Valido_A_Grade(string texto, Grade esperado)
    {
        Assert.Equal(esperado, Sm2Scheduler.Parse(texto));
    }

    [Theory]
    [InlineData("")]
    [InlineData("facilisimo")]
    [InlineData("regular")]
    public void Parse_Texto_Invalido_Devuelve_Null(string texto)
    {
        Assert.Null(Sm2Scheduler.Parse(texto));
    }
}
