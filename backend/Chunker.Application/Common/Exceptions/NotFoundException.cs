namespace Chunker.Application.Common.Exceptions;

/// <summary>
/// CONCEPTO: Excepciones semánticas de la capa Application.
/// En vez de devolver códigos HTTP desde los servicios (eso acoplaría
/// Application a ASP.NET), los servicios lanzan excepciones con SIGNIFICADO
/// de negocio ("no existe", "ya existe", "credenciales inválidas") y el
/// middleware de la capa API las TRADUCE a códigos HTTP (404, 409, 401).
/// Así cada capa habla su propio idioma (Separation of Concerns).
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string entidad, Guid id)
        : base($"{entidad} con id '{id}' no existe.") { }

    public NotFoundException(string mensaje) : base(mensaje) { }
}
