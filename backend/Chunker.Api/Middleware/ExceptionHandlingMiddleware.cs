using Chunker.Application.Common.Exceptions;
using FluentValidation;

namespace Chunker.Api.Middleware;

/// <summary>
/// CONCEPTO: Middleware de manejo GLOBAL de excepciones.
/// Un middleware es un eslabón del pipeline HTTP de ASP.NET: cada request lo
/// atraviesa antes de llegar al controller y en su camino de vuelta. Este se
/// coloca PRIMERO en el pipeline (Program.cs) para envolver todo lo demás en
/// un try/catch único: los controllers y servicios lanzan excepciones
/// semánticas y AQUÍ se traducen a respuestas HTTP coherentes.
/// Beneficio: cero try/catch repetidos en los controllers (DRY) y un formato
/// de error uniforme para el frontend.
/// </summary>
public class ExceptionHandlingMiddleware
{
    // RequestDelegate = "el resto del pipeline". Llamar a _next(context)
    // continúa la cadena; si algo explota más adentro, cae en nuestro catch.
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        // FluentValidation: 400 con el detalle de cada campo inválido.
        catch (ValidationException ex)
        {
            var errores = ex.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

            await WriteProblemAsync(context, StatusCodes.Status400BadRequest,
                "Datos inválidos.", errores);
        }
        catch (NotFoundException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (ConflictException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status409Conflict, ex.Message);
        }
        catch (UnauthorizedException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status401Unauthorized, ex.Message);
        }
        // Cualquier otra excepción = bug o fallo de infraestructura: se loguea
        // COMPLETA en el servidor, pero al cliente solo va un mensaje genérico
        // (nunca filtrar stack traces ni detalles internos por HTTP).
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error no controlado en {Path}", context.Request.Path);
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError,
                "Ocurrió un error interno. Revisa los logs del servidor.");
        }
    }

    private static async Task WriteProblemAsync(
        HttpContext context, int statusCode, string mensaje,
        Dictionary<string, string[]>? errores = null)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        // Formato único de error para toda la API: el frontend siempre puede
        // leer "mensaje" (y "errores" cuando es validación).
        await context.Response.WriteAsJsonAsync(new { mensaje, errores });
    }
}
