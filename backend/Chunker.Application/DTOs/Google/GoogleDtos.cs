namespace Chunker.Application.DTOs.Google;

/// <summary>
/// Estado del puente con Google (Fase 9).
/// - <paramref name="Configurado"/>: hay credenciales de OAuth puestas en la
///   configuración del servidor. Si es false, la integración simplemente NO
///   está disponible — y eso NO debe romper el arranque (criterio de 9.1).
/// - <paramref name="Conectado"/>: además ya autorizaste la cuenta.
/// </summary>
public record EstadoGoogleDto(
    bool Configurado,
    bool Conectado,
    string? Email,
    bool EnvioNocturno);

/// <summary>Resumen de una sincronización: qué cambió de verdad en el calendario.</summary>
public record ResumenSincronizacionDto(int Creados, int Actualizados, int Borrados);

/// <summary>Cambiar la casilla del envío automático nocturno.</summary>
public record EnvioNocturnoDto(bool Activo);
