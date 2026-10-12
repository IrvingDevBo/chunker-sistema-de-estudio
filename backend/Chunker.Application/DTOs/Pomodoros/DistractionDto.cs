namespace Chunker.Application.DTOs.Pomodoros;

/// <summary>Salida de una distracción anotada durante el foco.</summary>
public record DistractionDto(Guid Id, string Texto, DateTime CreatedAt);

/// <summary>Entrada: el pensamiento intruso, tal cual, para sacarlo de la cabeza rápido.</summary>
public record CreateDistractionDto(string Texto);
