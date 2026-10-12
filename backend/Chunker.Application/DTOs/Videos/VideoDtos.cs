namespace Chunker.Application.DTOs.Videos;

/// <summary>Referencia de video completa (PRD §5.5).</summary>
public record VideoDto(
    Guid Id,
    string Url,
    string Titulo,
    string? Plataforma,
    string? Transcripcion,
    DateTime CreatedAt,
    int NotasAsociadas);

public record CreateVideoDto(string Url, string Titulo, string? Plataforma, string? Transcripcion);

public record UpdateVideoDto(string Url, string Titulo, string? Plataforma, string? Transcripcion);

/// <summary>Versión resumida para mostrar dentro de una nota (sin transcripción).</summary>
public record VideoRefDto(Guid Id, string Titulo, string Url);
