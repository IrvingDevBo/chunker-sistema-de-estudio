using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repositorio específico de User: HEREDA el CRUD genérico de Repository&lt;User&gt;
/// y solo agrega las consultas propias del login/registro. Reutilización por
/// herencia + contrato por interfaz (IUserRepository).
/// </summary>
public class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(ChunkerDbContext context) : base(context) { }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        await Context.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

    public async Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        // AnyAsync genera un "SELECT EXISTS(...)": más barato que traer la fila.
        await Context.Users.AnyAsync(u => u.Email == email, ct);
}
