using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Metricas;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

/// <summary>Casos de uso de las métricas estimado-vs-real (Fase 8.4).</summary>
public interface IMetricasService
{
    Task<MetricasDto> GetPorMateriaAsync(Guid subjectId, CancellationToken ct = default);
}

/// <summary>
/// Compone las métricas de una materia/proyecto. Los TOTALES son derivados
/// (suma de los temas): la estimación del curso/proyecto entero no se almacena
/// en ningún lado — mismo criterio que `Card.Marker`, lo derivable no se guarda.
///
/// FUNDAMENTO: comparar lo estimado con lo real es lo que convierte la
/// experiencia en calibración. Sin el contraste, uno repite la misma
/// subestimación indefinidamente; con él, la estimación mejora sola.
/// </summary>
public class MetricasService : IMetricasService
{
    private readonly IMetricasRepository _metricas;
    private readonly IRepository<Subject> _subjects;

    public MetricasService(IMetricasRepository metricas, IRepository<Subject> subjects)
    {
        _metricas = metricas;
        _subjects = subjects;
    }

    public async Task<MetricasDto> GetPorMateriaAsync(Guid subjectId, CancellationToken ct = default)
    {
        var subject = await _subjects.GetByIdAsync(subjectId, ct)
            ?? throw new NotFoundException("Materia", subjectId);

        var temas = await _metricas.GetPorTemaAsync(subjectId, ct);

        return new MetricasDto(
            subject.Id,
            subject.Nombre,
            subject.Tipo.ToString(),
            // El total estimado suma SOLO los temas que tienen estimación: sumar
            // ceros por los no estimados haría creer que el proyecto está mejor
            // de lo que está.
            temas.Sum(t => t.EstimadoMin ?? 0),
            temas.Sum(t => t.RealMin),
            temas.Sum(t => t.Bloques),
            temas.Sum(t => t.Logrados),
            temas);
    }
}
