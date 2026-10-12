namespace Chunker.Domain.Common;

/// <summary>
/// CONCEPTO: Clase base abstracta (herencia).
/// Todas las entidades del dominio comparten un Id de tipo Guid.
/// ¿Por qué Guid y no int autoincremental? Porque el PRD exige identificadores
/// ESTABLES que viajan dentro del frontmatter de los .md exportados a Obsidian
/// y permiten reconocer la nota/tarjeta al reimportarla (round-trip, PRD §5.9).
/// Un int generado por la BD no sobreviviría a una exportación/reimportación.
/// Además, tener una base común habilita el patrón Repository GENÉRICO
/// (Repository&lt;T&gt; where T : Entity) sin duplicar código por entidad.
/// </summary>
public abstract class Entity
{
    // Guid.NewGuid() se asigna en el constructor de cada entidad concreta o
    // por EF Core al insertar; nunca lo asigna el cliente HTTP.
    public Guid Id { get; set; }
}
