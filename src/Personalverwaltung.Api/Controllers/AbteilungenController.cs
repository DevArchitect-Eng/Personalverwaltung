using Microsoft.AspNetCore.Mvc;
using Personalverwaltung.Api.Services;
using Personalverwaltung.Shared.Dtos;

namespace Personalverwaltung.Api.Controllers;

/// <summary>
/// Endpunkte unter /api/abteilungen (Kapitel 8.2). Der Controller enthält keine Geschäftslogik:
/// Er ruft den Service auf und setzt das Ergebnis in HTTP-Statuscodes um.
/// </summary>
/// <remarks>
/// [ApiController] prüft die DataAnnotations der DTOs (Pflichtfeld, Länge) automatisch
/// und antwortet bei Fehlern selbst mit 400 und ProblemDetails.
/// </remarks>
[ApiController]
[Route("api/abteilungen")]
public class AbteilungenController(IAbteilungService service) : ControllerBase
{
    /// <summary>Alle Abteilungen mit Anzahl der Mitarbeiter.</summary>
    [HttpGet]
    [ProducesResponseType<List<AbteilungDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AbteilungDto>>> GetAll()
    {
        return await service.GetAllAsync();
    }

    /// <summary>Eine Abteilung.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<AbteilungDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AbteilungDto>> GetById(int id)
    {
        var abteilung = await service.GetByIdAsync(id);
        return abteilung is null ? NichtGefunden(id) : abteilung;
    }

    /// <summary>Legt eine Abteilung an (201 mit Location-Header).</summary>
    [HttpPost]
    [ProducesResponseType<AbteilungDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AbteilungDto>> Create(AbteilungSpeichernDto dto)
    {
        try
        {
            var neu = await service.CreateAsync(dto);
            // Location-Header zeigt auf GET /api/abteilungen/{id}.
            return CreatedAtAction(nameof(GetById), new { id = neu.Id }, neu);
        }
        catch (KonfliktException ex)
        {
            return Konflikt(ex);
        }
    }

    /// <summary>Benennt eine Abteilung um.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, AbteilungSpeichernDto dto)
    {
        try
        {
            var gefunden = await service.UpdateAsync(id, dto);
            return gefunden ? NoContent() : NichtGefunden(id);
        }
        catch (KonfliktException ex)
        {
            return Konflikt(ex);
        }
    }

    /// <summary>Löscht eine Abteilung, solange ihr keine Mitarbeiter zugeordnet sind.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var gefunden = await service.DeleteAsync(id);
            return gefunden ? NoContent() : NichtGefunden(id);
        }
        catch (KonfliktException ex)
        {
            return Konflikt(ex);
        }
    }

    // 404 als ProblemDetails mit deutschem Text.
    private ObjectResult NichtGefunden(int id) =>
        Problem(
            title: "Nicht gefunden",
            detail: $"Es gibt keine Abteilung mit der Id {id}.",
            statusCode: StatusCodes.Status404NotFound);

    // 409 als ProblemDetails; der Text kommt aus der Exception des Services.
    private ObjectResult Konflikt(KonfliktException ex) =>
        Problem(
            title: "Konflikt",
            detail: ex.Message,
            statusCode: StatusCodes.Status409Conflict);
}
