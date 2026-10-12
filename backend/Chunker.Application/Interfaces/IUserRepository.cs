using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// CONCEPTO: Repositorio ESPECÍFICO que extiende el genérico.
/// Cuando una entidad necesita consultas propias (buscar usuario por email
/// para el login), se declara una interfaz que HEREDA de IRepository&lt;User&gt;
/// y agrega solo lo extra (Interface Segregation — la "I" de SOLID:
/// interfaces pequeñas y enfocadas en lugar de una gigante).
/// </summary>
public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
}
