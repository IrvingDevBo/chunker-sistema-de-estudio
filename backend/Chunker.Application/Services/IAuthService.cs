using Chunker.Application.DTOs.Auth;

namespace Chunker.Application.Services;

/// <summary>
/// Caso de uso de autenticación. La interfaz existe para que el controller
/// dependa de una abstracción (DIP) y para poder sustituir la implementación
/// en tests.
/// </summary>
public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken ct = default);
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken ct = default);
}
