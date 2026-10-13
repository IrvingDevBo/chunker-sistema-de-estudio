namespace Chunker.Application.DTOs.Videos;

/// <summary>Referencia de video completa (PRD §5.5).</summary>
public record VideoDto(
    Guid Id,
    string Url,
    string Title,
    string? Platform,
    string? Transcript,
    DateTime CreatedAt,
    int LinkedNotes);

public record CreateVideoDto(string Url, string Title, string? Platform, string? Transcript);

public record UpdateVideoDto(string Url, string Title, string? Platform, string? Transcript);

/// <summary>Versión resumida para mostrar dentro de una nota (sin transcripción).</summary>
public record VideoRefDto(Guid Id, string Title, string Url);
