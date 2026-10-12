namespace Chunker.Application.Common.Exceptions;

/// <summary>
/// Credenciales inválidas en el login. Se traduce a HTTP 401 Unauthorized.
/// Nota de seguridad: el mensaje es genérico a propósito — no se revela si
/// el email existe o si falló la contraseña (evita enumeración de usuarios).
/// </summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string mensaje) : base(mensaje) { }
}
