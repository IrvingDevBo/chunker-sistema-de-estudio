namespace Chunker.Application.DTOs.Auth;

/// <summary>
/// Respuesta de registro/login: el token JWT que el frontend guardará y
/// adjuntará en cada request (header Authorization: Bearer ...), más datos
/// básicos del usuario para la UI. Nótese qué NO va aquí: el PasswordHash.
/// </summary>
public record AuthResponseDto(string Token, Guid UserId, string Email, string Nombre);
