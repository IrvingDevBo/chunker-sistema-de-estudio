namespace Chunker.Application.Common.Exceptions;

/// <summary>
/// Conflicto con el estado actual (ej. registrar un email ya usado).
/// El middleware de excepciones la traduce a HTTP 409 Conflict.
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string mensaje) : base(mensaje) { }
}
