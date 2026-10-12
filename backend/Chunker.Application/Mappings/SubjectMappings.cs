using Chunker.Application.DTOs.Subjects;
using Chunker.Domain.Entities;

namespace Chunker.Application.Mappings;

/// <summary>
/// CONCEPTO: Mapeo entidad ↔ DTO con MÉTODOS DE EXTENSIÓN (mapeo manual).
/// Decisión de alcance: se eligió mapeo manual en vez de AutoMapper porque
/// (1) el proyecto es educativo y así el mapeo es explícito y depurable,
/// (2) son pocas propiedades, y (3) evita una dependencia externa no
/// contemplada en las especificaciones. Si el modelo crece mucho, se puede
/// reevaluar (queda registrado en CONCEPTOS.md).
/// "this Subject s" convierte el método en extensión: se invoca como
/// s.ToDto(), como si fuera un método de la propia entidad.
/// </summary>
public static class SubjectMappings
{
    public static SubjectDto ToDto(this Subject s) =>
        new(s.Id, s.Nombre, s.Descripcion, s.Color, s.CreatedAt, s.Tipo.ToString());

    public static Subject ToEntity(this CreateSubjectDto dto) => new()
    {
        Id = Guid.NewGuid(),
        Nombre = dto.Nombre.Trim(),
        Descripcion = dto.Descripcion?.Trim(),
        Color = dto.Color?.Trim(),
        // Fase 8.1: sin tipo explícito → Estudio (comportamiento de siempre).
        Tipo = Enum.TryParse<TipoMateria>(dto.Tipo, ignoreCase: true, out var tipo) ? tipo : TipoMateria.Estudio,
        CreatedAt = DateTime.UtcNow
    };

    /// <summary>Aplica los cambios de un update sobre la entidad ya cargada.</summary>
    public static void ApplyTo(this UpdateSubjectDto dto, Subject s)
    {
        s.Nombre = dto.Nombre.Trim();
        s.Descripcion = dto.Descripcion?.Trim();
        s.Color = dto.Color?.Trim();
        // Si no viene tipo, se conserva el actual (no se degrada a Estudio).
        if (Enum.TryParse<TipoMateria>(dto.Tipo, ignoreCase: true, out var tipo))
            s.Tipo = tipo;
    }
}
