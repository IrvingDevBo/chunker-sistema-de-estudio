namespace Chunker.Application.DTOs.Auth;

/// <summary>
/// CONCEPTO: DTO (Data Transfer Object) + record.
/// Los DTOs definen el CONTRATO de la API: qué entra y qué sale por HTTP.
/// Nunca se exponen las entidades de dominio directamente — User tiene
/// PasswordHash y jamás debe viajar al cliente. El DTO desacopla la forma
/// externa (JSON) de la forma interna (entidad).
/// "record" en vez de "class": inmutable, con igualdad por valor y sintaxis
/// posicional — ideal para objetos que solo transportan datos.
/// </summary>
public record RegisterRequestDto(string Email, string Password, string Nombre);
