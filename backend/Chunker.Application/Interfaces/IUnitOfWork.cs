namespace Chunker.Application.Interfaces;

/// <summary>
/// CONCEPTO: Patrón Unit of Work.
/// Agrupa varios cambios (agregar, editar, borrar en distintos repositorios)
/// en UNA sola confirmación atómica contra la base de datos: o se guardan
/// todos o ninguno (transaccionalidad). Los repositorios modifican el
/// "change tracker"; nadie persiste hasta que se llama SaveChangesAsync.
/// En Infrastructure lo implementa el propio DbContext de EF Core, que ya
/// ES un Unit of Work — la interfaz solo lo expone sin filtrar EF hacia
/// las capas internas.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
