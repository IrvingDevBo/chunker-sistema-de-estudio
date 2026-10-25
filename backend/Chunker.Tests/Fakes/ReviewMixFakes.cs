using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;

namespace Chunker.Tests.Fakes;

/// <summary>
/// Repositorio de mezclas en memoria (tarea 4.2/4.3). Reutiliza el genérico en memoria y suma la
/// consulta con materias: devuelve las mezclas sembradas tal cual, con su lista de materias ya
/// armada en el propio objeto (en EF eso lo resuelve el Include, probado en el repositorio real).
/// </summary>
public class FakeReviewMixRepository : FakeRepository<ReviewMix>, IReviewMixRepository
{
    public Task<List<ReviewMix>> ListWithSubjectsAsync(CancellationToken ct = default)
        => Task.FromResult(Items.OrderBy(m => m.Name).ToList());

    // En memoria devuelve el objeto tal cual se guardó (sus materias/temas ya están en el objeto; en EF
    // eso lo resuelve el Include, probado contra la base real en los tests de endpoint de temas).
    public Task<ReviewMix?> GetWithDetailsAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(Items.FirstOrDefault(m => m.Id == id));
}
