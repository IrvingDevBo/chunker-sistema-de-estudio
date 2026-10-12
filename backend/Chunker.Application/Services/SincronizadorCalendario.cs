using Chunker.Application.DTOs.Google;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

/// <summary>Caso de uso: empujar los repasos próximos al calendario (Fase 9.3).</summary>
public interface ISincronizadorCalendario
{
    /// <param name="ahora">
    /// Se recibe como PARÁMETRO (no se lee del reloj dentro) para que el
    /// resultado sea determinista y verificable, igual que <see cref="Sm2Scheduler"/>.
    /// </param>
    Task<ResumenSincronizacionDto> SincronizarAsync(DateTime ahora, CancellationToken ct = default);
}

/// <summary>
/// Empuja al calendario los repasos que YA calculó SM-2 (Fase 9.3).
///
/// QUÉ HACE Y QUÉ NO: Chunker sugiere el DÍA en que toca repasar algo; tú
/// decides en Google a qué hora lo pones. Es una vía única — aquí no se lee
/// nada de tu calendario ni se reacciona a lo que escribas en él.
///
/// LA PIEZA CLAVE ES LA IDEMPOTENCIA. Sincronizar es una operación que se va a
/// repetir (a mano, o cada noche), y sin memoria de lo ya enviado cada pasada
/// crearía otra vez los mismos eventos. La tabla EventoCalendario es esa
/// memoria: por cada tarjeta guarda el id del evento en Google, y el
/// sincronizador se limita a reconciliar dos conjuntos:
///
///   lo que DEBERÍA haber (repasos dentro de la ventana de 14 días)
///   contra lo que YA hay (filas EventoCalendario)
///
/// De esa comparación salen las tres únicas acciones posibles: crear lo que
/// falta, mover lo que cambió de fecha, borrar lo que sobra. Si nada cambió,
/// no se toca nada — correrlo dos veces seguidas da 0/0/0.
/// </summary>
public class SincronizadorCalendario : ISincronizadorCalendario
{
    /// <summary>
    /// Ventana de 14 días: se envía lo que vence pronto, no todo el futuro.
    /// SM-2 empuja repasos a meses vista; llenar el calendario de eventos
    /// lejanos que además van a moverse (cada repaso recalcula la fecha) sería
    /// ruido. Dos semanas es lo que cabe en una planeación real.
    /// </summary>
    public const int VentanaDias = 14;

    private readonly ICardRepository _cards;
    private readonly IRepository<EventoCalendario> _eventos;
    private readonly IProveedorCalendario _calendario;
    private readonly IUnitOfWork _unitOfWork;

    public SincronizadorCalendario(
        ICardRepository cards,
        IRepository<EventoCalendario> eventos,
        IProveedorCalendario calendario,
        IUnitOfWork unitOfWork)
    {
        _cards = cards;
        _eventos = eventos;
        _calendario = calendario;
        _unitOfWork = unitOfWork;
    }

    public async Task<ResumenSincronizacionDto> SincronizarAsync(
        DateTime ahora, CancellationToken ct = default)
    {
        var calendarioId = await _calendario.AsegurarCalendarioAsync(ct);

        // --- Lo que DEBERÍA haber: repasos que vencen dentro de la ventana.
        var hasta = ahora.AddDays(VentanaDias);
        var proximas = await _cards.ListParaCalendarioAsync(ahora, hasta, ct);

        var objetivo = proximas.ToDictionary(
            c => c.Id,
            c => (
                Fecha: DateOnly.FromDateTime(c.Schedule!.ProximoRepaso.ToLocalTime()),
                Titulo: Titulo(c)));

        // --- Lo que YA hay (rastreado: algunas filas se van a mutar o borrar).
        var existentes = await _eventos.ListAsync(_ => true, ct, tracked: true);

        int creados = 0, actualizados = 0, borrados = 0;

        // 1) BORRAR lo que sobra: la tarjeta salió de la ventana (o se repasó y
        //    su próxima fecha se fue lejos). El evento en Google ya no aplica.
        foreach (var evento in existentes)
        {
            if (objetivo.ContainsKey(evento.CardId)) continue;

            await _calendario.BorrarEventoAsync(calendarioId, evento.GoogleEventId, ct);
            _eventos.Remove(evento);
            borrados++;
        }

        // 2) CREAR lo que falta y MOVER lo que cambió de día.
        var porCard = existentes.ToDictionary(e => e.CardId);
        foreach (var (cardId, (fecha, titulo)) in objetivo)
        {
            if (!porCard.TryGetValue(cardId, out var evento))
            {
                var eventoId = await _calendario.CrearEventoAsync(calendarioId, titulo, fecha, cardId, ct);
                await _eventos.AddAsync(new EventoCalendario
                {
                    Id = Guid.NewGuid(),
                    CardId = cardId,
                    GoogleEventId = eventoId,
                    FechaObjetivo = fecha,
                    ActualizadoAt = ahora
                }, ct);
                creados++;
            }
            else if (evento.FechaObjetivo != fecha)
            {
                await _calendario.ActualizarFechaAsync(calendarioId, evento.GoogleEventId, fecha, ct);
                evento.FechaObjetivo = fecha;
                evento.ActualizadoAt = ahora;
                _eventos.Update(evento);
                actualizados++;
            }
            // Si la fecha coincide no se hace NADA: eso es lo que hace que
            // repetir la sincronización sea inofensivo.
        }

        await _unitOfWork.SaveChangesAsync(ct);
        return new ResumenSincronizacionDto(creados, actualizados, borrados);
    }

    /// <summary>
    /// "Repaso: Hooks (React)" — el tema y la materia bastan para reconocerlo
    /// de un vistazo en el calendario. La pregunta de la tarjeta NO se pone: el
    /// calendario es de todos tus dispositivos y no tiene por qué filtrar el
    /// contenido de lo que estudias.
    /// </summary>
    private static string Titulo(Card c)
    {
        var tema = c.Note?.Topic?.Nombre;
        var materia = c.Note?.Topic?.Subject?.Nombre;
        if (tema is null) return "Repaso en Chunker";
        return materia is null ? $"Repaso: {tema}" : $"Repaso: {tema} ({materia})";
    }
}
