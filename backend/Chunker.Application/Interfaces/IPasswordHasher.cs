namespace Chunker.Application.Interfaces;

/// <summary>
/// Contrato para el hash seguro de contraseñas. La implementación (PBKDF2)
/// vive en Infrastructure: Application define QUÉ necesita, no CÓMO se hace
/// (Dependency Inversion). Esto también facilita testear AuthService con un
/// hasher falso.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}
