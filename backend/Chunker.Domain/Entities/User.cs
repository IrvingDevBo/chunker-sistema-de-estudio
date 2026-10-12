using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Usuario del sistema (auth JWT de uso local, PRD §3.1).
/// CONCEPTO: Entidad de dominio "pura" (POCO — Plain Old CLR Object).
/// No tiene atributos de EF Core ni de ASP.NET: la capa Domain no depende
/// de ningún framework (regla de oro de Clean Architecture). La configuración
/// de persistencia vive en Infrastructure (ChunkerDbContext).
/// </summary>
public class User : Entity
{
    public string Email { get; set; } = string.Empty;

    // Nunca se guarda la contraseña en claro: aquí va el hash PBKDF2
    // (formato "iteraciones.salt.hash") que produce IPasswordHasher.
    public string PasswordHash { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
