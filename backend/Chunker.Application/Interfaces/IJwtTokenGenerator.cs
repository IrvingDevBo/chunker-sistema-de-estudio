using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Contrato para emitir tokens JWT. Igual que IPasswordHasher: la firma
/// criptográfica y la librería concreta (Microsoft.IdentityModel) quedan
/// en Infrastructure; Application solo sabe que "dado un usuario, existe
/// un token".
/// </summary>
public interface IJwtTokenGenerator
{
    string GenerateToken(User user);
}
