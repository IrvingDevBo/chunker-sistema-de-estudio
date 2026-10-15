using Chunker.Application.DTOs.ReviewMixes;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// Mezclas guardadas de materias (tarea 4.4, change datos-por-materia-y-mezcla-de-repaso):
/// crear (POST), listar (GET) y borrar (DELETE) una mezcla con nombre y su elección de materias.
///
/// CONCEPTO: la ruta se fija EXPLÍCITA en minúscula con guion (<c>api/review-mixes</c>) en vez de
/// <c>api/[controller]</c>, porque el nombre de la clase (<c>ReviewMixes</c>) daría <c>api/ReviewMixes</c>.
/// Es un valor congelado del contrato HTTP: el frontend lo usa tal cual.
///
/// CONCEPTO: [Authorize] a nivel de CLASE, igual que SubjectsController: ningún endpoint responde sin JWT.
/// Los errores no se capturan aquí: ValidationException (400) y NotFoundException (404) los traduce el
/// ExceptionHandlingMiddleware, así todos los controllers responden con el mismo criterio.
/// </summary>
[ApiController]
[Route("api/review-mixes")]
[Authorize]
public class ReviewMixesController : ControllerBase
{
    private readonly IReviewMixService _mixes;

    public ReviewMixesController(IReviewMixService mixes) => _mixes = mixes;

    [HttpGet]
    public async Task<ActionResult<List<ReviewMixDto>>> GetAll(CancellationToken ct) =>
        Ok(await _mixes.ListAsync(ct));

    [HttpPost]
    [ProducesResponseType(typeof(ReviewMixDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ReviewMixDto>> Create(CreateReviewMixDto dto, CancellationToken ct)
    {
        var creada = await _mixes.CreateAsync(dto, ct);
        // CONCEPTO: 201 Created con el recurso en el cuerpo. No se devuelve header Location porque en v1
        // no existe GET por id de mezcla (lean: solo lo que pide el plan); el listado ya la muestra.
        return StatusCode(StatusCodes.Status201Created, creada);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mixes.DeleteAsync(id, ct);
        return NoContent();
    }
}
