using Chunker.Application.DTOs.Subjects;
using Chunker.Application.Interfaces;

namespace Chunker.Tests.Fakes;

/// <summary>
/// Repositorio de agregados por materia en memoria. Mismo criterio que los demás
/// fakes: el test siembra los agregados que quiere que devuelva la consulta GROUP BY
/// (el SQL en sí lo cubre SubjectRepositoryTests con SQLite real). El momento de
/// referencia se ignora: el fake devuelve lo sembrado, tal cual.
/// </summary>
public class FakeSubjectRepository : ISubjectRepository
{
    /// <summary>Agregados que devolverá GetAggregatesAsync (uno por materia).</summary>
    public List<SubjectAggregate> Agregados { get; } = new();

    public Task<IReadOnlyList<SubjectAggregate>> GetAggregatesAsync(DateTime nowUtc, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<SubjectAggregate>>(Agregados.ToList());
}
