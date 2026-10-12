using Chunker.Application.Interfaces;
using Google;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;
using Microsoft.Extensions.Options;
using System.Net;

namespace Chunker.Infrastructure.Google;

/// <summary>
/// Implementación con la API de Google Calendar del puerto
/// <see cref="IProveedorCalendario"/> (Fase 9).
///
/// TODA la dependencia de Google vive aquí: Application no conoce ni un tipo de
/// la librería. Eso es lo que permite verificar la lógica de sincronización con
/// un doble de prueba, sin cuenta ni internet.
///
/// Los eventos se crean de DÍA COMPLETO y con estado "tentative" a propósito:
/// son SUGERENCIAS ("este día toca repasar Hooks"), no compromisos con hora.
/// Tú los colocas en un bloque real durante tu planeación.
/// </summary>
public class GoogleCalendarProvider : IProveedorCalendario
{
    /// <summary>Clave con la que se marca cada evento como "creado por Chunker para esta tarjeta".</summary>
    private const string PropiedadCardId = "chunkerCardId";

    private readonly ConexionGoogle _conexion;
    private readonly GoogleSettings _settings;

    public GoogleCalendarProvider(ConexionGoogle conexion, IOptions<GoogleSettings> settings)
    {
        _conexion = conexion;
        _settings = settings.Value;
    }

    public async Task<string> AsegurarCalendarioAsync(CancellationToken ct = default)
    {
        var estado = await _conexion.LeerEstadoAsync(ct);

        // Ya se creó antes: se reutiliza (no se recrea en cada arranque).
        if (!string.IsNullOrWhiteSpace(estado.CalendarioId))
            return estado.CalendarioId;

        var servicio = await CrearServicioAsync(ct);
        var creado = await servicio.Calendars.Insert(new Calendar
        {
            Summary = _settings.NombreCalendario,
            Description = "Repasos sugeridos por Chunker. Chunker escribe aquí; no lee tu calendario.",
            TimeZone = TimeZoneInfo.Local.Id,
        }).ExecuteAsync(ct);

        estado.CalendarioId = creado.Id;
        await _conexion.GuardarEstadoAsync(estado, ct);
        return creado.Id;
    }

    public async Task<string> CrearEventoAsync(
        string calendarioId, string titulo, DateOnly fecha, Guid cardId, CancellationToken ct = default)
    {
        var servicio = await CrearServicioAsync(ct);
        var evento = new Event
        {
            Summary = titulo,
            Description = "Repaso sugerido por Chunker (espaciado SM-2). Muévelo al bloque que prefieras.",
            Status = "tentative",
            Start = FechaDiaCompleto(fecha),
            // En Google, el fin de un evento de día completo es EXCLUSIVO:
            // para que dure solo ese día, hay que poner el día siguiente.
            End = FechaDiaCompleto(fecha.AddDays(1)),
            Transparency = "transparent",   // no marca tu día como ocupado
            ExtendedProperties = new Event.ExtendedPropertiesData
            {
                Private__ = new Dictionary<string, string> { [PropiedadCardId] = cardId.ToString() },
            },
        };

        var creado = await servicio.Events.Insert(evento, calendarioId).ExecuteAsync(ct);
        return creado.Id;
    }

    public async Task ActualizarFechaAsync(
        string calendarioId, string eventoId, DateOnly fecha, CancellationToken ct = default)
    {
        var servicio = await CrearServicioAsync(ct);
        try
        {
            // PATCH y no UPDATE: solo se tocan las fechas, el resto del evento
            // (incluido lo que tú hayas editado) se queda como está.
            var parche = new Event
            {
                Start = FechaDiaCompleto(fecha),
                End = FechaDiaCompleto(fecha.AddDays(1)),
            };
            await servicio.Events.Patch(parche, calendarioId, eventoId).ExecuteAsync(ct);
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound ||
                                            ex.HttpStatusCode == HttpStatusCode.Gone)
        {
            // Lo borraste a mano en Google: no es un error que deba romper la
            // sincronización. La fila local se corregirá en la próxima pasada.
        }
    }

    public async Task BorrarEventoAsync(string calendarioId, string eventoId, CancellationToken ct = default)
    {
        var servicio = await CrearServicioAsync(ct);
        try
        {
            await servicio.Events.Delete(calendarioId, eventoId).ExecuteAsync(ct);
        }
        catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound ||
                                            ex.HttpStatusCode == HttpStatusCode.Gone)
        {
            // Ya no estaba: el objetivo (que no exista) ya se cumple.
        }
    }

    /// <summary>Fecha sin hora: así Google lo trata como evento de día completo.</summary>
    private static EventDateTime FechaDiaCompleto(DateOnly fecha) =>
        new() { Date = fecha.ToString("yyyy-MM-dd") };

    private async Task<CalendarService> CrearServicioAsync(CancellationToken ct)
    {
        var credencial = await _conexion.ObtenerCredencialAsync(ct)
            ?? throw new InvalidOperationException(
                "Google Calendar no está conectado. Conéctalo en Ajustes antes de sincronizar.");

        return new CalendarService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credencial,
            ApplicationName = "Chunker",
        });
    }
}
