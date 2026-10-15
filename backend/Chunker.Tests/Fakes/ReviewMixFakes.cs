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
}
