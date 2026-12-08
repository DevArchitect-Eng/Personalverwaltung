using Microsoft.AspNetCore.Mvc;
using Personalverwaltung.Api.Services;
using Personalverwaltung.Shared.Dtos;

namespace Personalverwaltung.Api.Controllers;

/// <summary>
/// Endpunkte unter /api/mitarbeiter (Kapitel 8.2). Der Controller enthält keine Geschäftslogik:
/// Er ruft den Service auf und setzt das Ergebnis in HTTP-Statuscodes um.
/// </summary>
/// <remarks>
/// [ApiController] prüft die DataAnnotations der DTOs (Pflichtfeld, Länge, E-Mail-Format) automatisch
/// und antwortet bei Fehlern selbst mit 400 und ProblemDetails (Feldname unter "errors").
/// </remarks>
[ApiController]
[Route("api/mitarbeiter")]
public class MitarbeiterController(IMitarbeiterService service) : ControllerBase
{
    /// <summary>Mitarbeiterliste, optional gefiltert nach Suchtext und Abteilung.</summary>
    [HttpGet]
    [ProducesResponseType<List<MitarbeiterDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<MitarbeiterDto>>> GetAll(string? suche, int? abteilungId)
    {
        return await service.GetAllAsync(suche, abteilungId);
    }

    /// <summary>Ein Mitarbeiter.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<MitarbeiterDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MitarbeiterDto>> GetById(int id)
    {
        var mitarbeiter = await service.GetByIdAsync(id);
        return mitarbeiter is null ? NichtGefunden(id) : mitarbeiter;
    }

    /// <summary>Legt einen Mitarbeiter an (201 mit Location-Header).</summary>
    [HttpPost]
    [ProducesResponseType<MitarbeiterDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MitarbeiterDto>> Create(MitarbeiterSpeichernDto dto)
    {
        try
        {
            var neu = await service.CreateAsync(dto);
            // Location-Header zeigt auf GET /api/mitarbeiter/{id}.
            return CreatedAtAction(nameof(GetById), new { id = neu.Id }, neu);
        }
        catch (KonfliktException ex)
        {
            return Konflikt(ex);
        }
        catch (EingabeFehlerException fehler)
        {
            return UngueltigeEingabe(fehler);
        }
    }

    /// <summary>Ändert einen Mitarbeiter.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, MitarbeiterSpeichernDto dto)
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
        catch (EingabeFehlerException fehler)
        {
            return UngueltigeEingabe(fehler);
        }
    }

    /// <summary>Löscht einen Mitarbeiter samt seiner Urlaubsanträge.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var gefunden = await service.DeleteAsync(id);
        return gefunden ? NoContent() : NichtGefunden(id);
    }

    // 404 als ProblemDetails mit deutschem Text.
    private ObjectResult NichtGefunden(int id) =>
        Problem(
            title: "Nicht gefunden",
            detail: $"Es gibt keinen Mitarbeiter mit der Id {id}.",
            statusCode: StatusCodes.Status404NotFound);

    // 409 als ProblemDetails; der Text kommt aus der Exception des Services.
    private ObjectResult Konflikt(KonfliktException ex) =>
        Problem(
            title: "Konflikt",
            detail: ex.Message,
            statusCode: StatusCodes.Status409Conflict);

    // 400 im selben Format wie die automatische DTO-Prüfung: Feldname -> Fehlermeldung unter "errors".
    private ActionResult UngueltigeEingabe(EingabeFehlerException fehler)
    {
        ModelState.AddModelError(fehler.Feld, fehler.Message);
        return ValidationProblem(ModelState);
    }
}
