namespace Chunker.Application.DTOs.Auth;

/// <summary>Credenciales de entrada del login.</summary>
public record LoginRequestDto(string Email, string Password);
