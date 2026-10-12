using System.Linq.Expressions;
using Chunker.Domain.Common;

namespace Chunker.Application.Interfaces;

/// <summary>
/// CONCEPTO: Patrón Repository + GENERICS.
/// Abstrae el acceso a datos detrás de una interfaz: la capa Application
/// trabaja contra "un lugar donde hay Subjects" sin saber si detrás hay
/// EF Core, SQLite u otra cosa (Dependency Inversion Principle — la "D" de
/// SOLID: las capas internas definen el contrato, Infrastructure lo cumple).
///
/// Es GENÉRICO (&lt;T&gt;) con la restricción "where T : Entity": un solo
/// contrato sirve para todas las entidades porque todas heredan de Entity.
/// Sin generics habría que escribir ISubjectRepository, ITopicRepository...
/// con los mismos 5 métodos repetidos (violaría DRY).
/// </summary>
public interface IRepository<T> where T : Entity
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<T>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// CONCEPTO: Expression&lt;Func&lt;T,bool&gt;&gt; (árboles de expresión).
    /// No es una función compilada: es la DESCRIPCIÓN de la condición como
    /// datos, que EF Core lee y traduce a SQL (WHERE ...). Por eso el filtro
    /// se ejecuta en la base de datos y no en memoria. Nota: Expression viene
    /// de la BCL (System.Linq.Expressions), no de EF — la capa Application
    /// sigue sin depender de ningún ORM.
    ///
    /// "tracked": por defecto la lectura es sin rastreo (más barata). Pero si
    /// las entidades leídas se van a ASOCIAR a otra (p. ej. tags → nota),
    /// deben venir RASTREADAS: una entidad sin rastrear agregada a una
    /// navegación se interpreta como NUEVA y EF intenta insertarla otra vez
    /// (bug real encontrado en la Fase 2 — ver COMANDOS.md).
    /// </summary>
    Task<List<T>> ListAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default, bool tracked = false);

    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(T entity, CancellationToken ct = default);
    void Update(T entity);
    void Remove(T entity);
}
