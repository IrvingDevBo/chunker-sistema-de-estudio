using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Google;
using Chunker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Api.Notifications;

/// <summary>
/// CONCEPTO (Fase 5.6c): BackgroundService que dispara los recordatorios
/// SIN navegador — la otra mitad de la Fase 5.2.
///
/// FUNDAMENTO: la "señal (cue)" del hábito (ficha 13) solo sirve si suena
/// aunque no tengas Chunker abierto. Con el backend corriendo 24/7 como
/// Servicio de Windows, este servicio en segundo plano revisa cada minuto la
/// tabla Recordatorios y, a la hora fijada, muestra un toast del sistema.
///
/// CONCEPTOS TÉCNICOS:
/// - IHostedService/BackgroundService: tarea de larga vida gestionada por el
///   host de .NET (arranca con la app, se detiene con ella).
/// - PeriodicTimer: espera asíncrona de 1 minuto sin bloquear un hilo.
/// - SCOPE manual: este servicio es SINGLETON, pero el DbContext es SCOPED;
///   por eso se crea un scope por tick para resolverlo (no se puede inyectar
///   un scoped en un singleton directamente).
/// - Idempotencia: un HashSet recuerda lo ya disparado (id+día+hora) para no
///   repetir dentro del mismo minuto.
///
/// En desarrollo corre igual dentro del proceso del backend; es inofensivo
/// (solo dispara si hay recordatorios activos a la hora exacta).
/// </summary>
public class RecordatorioBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RecordatorioBackgroundService> _logger;
    private readonly HashSet<string> _disparados = new();

    public RecordatorioBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<RecordatorioBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("RecordatorioBackgroundService iniciado: revisando cada minuto.");

        // Chequeo inmediato al arrancar y luego cada minuto.
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                await RevisarAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error revisando recordatorios.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RevisarAsync(CancellationToken ct)
    {
        var ahora = DateTime.Now; // hora LOCAL (los recordatorios se fijan en local)
        var horaActual = new TimeOnly(ahora.Hour, ahora.Minute);
        var claveDia = $"{ahora:yyyy-MM-dd HH:mm}";

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();

        var activos = await db.Recordatorios
            .Where(r => r.Activo)
            .ToListAsync(ct);

        foreach (var r in activos)
        {
            if (r.Hora.Hour != horaActual.Hour || r.Hora.Minute != horaActual.Minute)
                continue;

            var clave = $"{r.Id}:{claveDia}";
            if (!_disparados.Add(clave))
                continue; // ya disparado este minuto

            var (titulo, mensaje) = Mensaje(r.Tipo);
            _logger.LogInformation("Disparando recordatorio {Tipo} a las {Hora}.", r.Tipo, r.Hora);
            WindowsToast.Mostrar(titulo, mensaje);
        }

        // Limpieza simple del set para que no crezca sin fin: si tiene muchas
        // claves viejas, se vacía (las de hoy se volverán a poblar al tocar).
        if (_disparados.Count > 500)
            _disparados.Clear();

        await RevisarEnvioCalendarioAsync(scope, ahora, ct);
    }

    /// <summary>
    /// Fase 9.4 (opcional, POR DEFECTO APAGADO): empuja los repasos a Google
    /// una vez al día, aprovechando que este servicio ya está vivo.
    ///
    /// Se dispara a la misma hora del recordatorio nocturno, que es cuando
    /// planificas: los eventos ya están puestos cuando te sientas a decidir el
    /// día siguiente. "Una vez al día" se garantiza guardando la fecha del
    /// último envío junto al token — así ni el reinicio del servicio ni los
    /// chequeos de cada minuto lo repiten.
    /// </summary>
    private async Task RevisarEnvioCalendarioAsync(IServiceScope scope, DateTime ahora, CancellationToken ct)
    {
        var conexion = scope.ServiceProvider.GetRequiredService<ConexionGoogle>();
        if (!conexion.EstaConfigurado) return;

        var estadoGoogle = await conexion.LeerEstadoAsync(ct);
        if (!estadoGoogle.EnvioNocturno || !estadoGoogle.Conectado) return;

        var hoy = DateOnly.FromDateTime(ahora);
        if (estadoGoogle.UltimoEnvioAuto == hoy) return;

        // Se envía a la hora del repaso nocturno; si no hay uno configurado, a
        // las 22:00 (misma hora sugerida en Ajustes).
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        var nocturno = await db.Recordatorios
            .FirstOrDefaultAsync(r => r.Tipo == TipoRecordatorio.RepasoNocturno, ct);
        var horaEnvio = nocturno?.Hora ?? new TimeOnly(22, 0);
        if (ahora.Hour != horaEnvio.Hour || ahora.Minute != horaEnvio.Minute) return;

        try
        {
            var sincronizador = scope.ServiceProvider.GetRequiredService<ISincronizadorCalendario>();
            var resumen = await sincronizador.SincronizarAsync(DateTime.UtcNow, ct);

            estadoGoogle.UltimoEnvioAuto = hoy;
            await conexion.GuardarEstadoAsync(estadoGoogle, ct);

            _logger.LogInformation(
                "Envío automático a Google Calendar: {Creados} creados, {Actualizados} actualizados, {Borrados} borrados.",
                resumen.Creados, resumen.Actualizados, resumen.Borrados);
        }
        catch (Exception ex)
        {
            // Que falle el puente NO debe tumbar los recordatorios: se registra
            // y se reintentará mañana (o a mano desde Ajustes).
            _logger.LogError(ex, "Fallo el envío automático a Google Calendar.");
        }
    }

    private static (string, string) Mensaje(TipoRecordatorio tipo) => tipo switch
    {
        TipoRecordatorio.RepasoNocturno =>
            ("Chunker · Repaso nocturno", "Haz un repaso antes de dormir: consolida mientras duermes."),
        _ =>
            ("Chunker · Hora de estudiar", "Es tu hora de estudiar. Pon el timer y empieza."),
    };
}
