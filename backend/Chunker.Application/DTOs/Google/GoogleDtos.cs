namespace Chunker.Application.DTOs.Google;

/// <summary>
/// Estado del puente con Google (Fase 9).
/// - <paramref name="Configured"/>: hay credenciales de OAuth puestas en la
///   configuración del servidor. Si es false, la integración simplemente NO
///   está disponible — y eso NO debe romper el arranque (criterio de 9.1).
/// - <paramref name="Connected"/>: además ya autorizaste la cuenta.
/// </summary>
public record GoogleStatusDto(
    bool Configured,
    bool Connected,
    string? Email,
    bool NightlyDispatch);

/// <summary>Resumen de una sincronización: qué cambió de verdad en el calendario.</summary>
public record SyncSummaryDto(int Created, int Updated, int Deleted);

/// <summary>Cambiar la casilla del envío automático nocturno.</summary>
public record NightlyDispatchDto(bool IsActive);
