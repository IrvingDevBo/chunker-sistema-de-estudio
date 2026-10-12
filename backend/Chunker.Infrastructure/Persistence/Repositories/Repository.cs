using Chunker.Application.Interfaces;
using Chunker.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// CONCEPTO: Implementación GENÉRICA del patrón Repository sobre EF Core.
/// Una sola clase sirve a todas las entidades gracias a Set&lt;T&gt;() de EF,
/// que devuelve el DbSet correcto según el tipo. Se registra "abierta"
/// (typeof(IRepository&lt;&gt;) → typeof(Repository&lt;&gt;)) en el contenedor
/// de DI: al pedir IRepository&lt;Subject&gt;, .NET construye Repository&lt;Subject&gt;.
/// Importante: Add/Update/Remove solo tocan el change tracker; nada llega a
/// SQLite hasta que IUnitOfWork.SaveChangesAsync confirma la transacción.
/// </summary>
public class Repository<T> : IRepository<T> where T : Entity
{
    // "protected" para que un repositorio específico (UserRepository) que
    // herede de esta clase pueda hacer sus propias consultas LINQ.
    protected readonly ChunkerDbContext Context;

    public Repository(ChunkerDbContext context) => Context = context;

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await Context.Set<T>().FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<List<T>> GetAllAsync(CancellationToken ct = default) =>
        // AsNoTracking: lectura pura, EF no gasta memoria en rastrear cambios
        // de entidades que no se van a editar (optimización estándar de lectura).
        await Context.Set<T>().AsNoTracking().ToListAsync(ct);

    public async Task<List<T>> ListAsync(
        System.Linq.Expressions.Expression<Func<T, bool>> predicate,
        CancellationToken ct = default,
        bool tracked = false)
    {
        // EF Core traduce el árbol de expresión a un WHERE de SQL: el filtro
        // corre en SQLite, no trayendo toda la tabla a memoria.
        IQueryable<T> query = Context.Set<T>().Where(predicate);
        if (!tracked)
            query = query.AsNoTracking();
        return await query.ToListAsync(ct);
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken ct = default) =>
        await Context.Set<T>().AnyAsync(e => e.Id == id, ct);

    public async Task AddAsync(T entity, CancellationToken ct = default) =>
        await Context.Set<T>().AddAsync(entity, ct);

    public void Update(T entity) => Context.Set<T>().Update(entity);

    public void Remove(T entity) => Context.Set<T>().Remove(entity);
}
