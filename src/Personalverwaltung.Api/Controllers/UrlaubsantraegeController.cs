using Microsoft.AspNetCore.Mvc;
using Personalverwaltung.Api.Services;
using Personalverwaltung.Shared.Dtos;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Api.Controllers;

/// <summary>
/// Endpunkte unter /api/urlaubsantraege (Kapitel 8.2). Der Controller enthält keine Geschäftslogik:
/// Er ruft den Service auf und setzt das Ergebnis in HTTP-Statuscodes um.
/// </summary>
/// <remarks>
/// [ApiController] prüft die DataAnnotations der DTOs (Pflichtfeld, Länge) automatisch
/// und antwortet bei Fehlern selbst mit 400 und ProblemDetails (Feldname unter "errors").
/// </remarks>
[ApiController]
[Route("api/urlaubsantraege")]
public class UrlaubsantraegeController(IUrlaubsantragService service) : ControllerBase
{
    /// <summary>Anträge, optional gefiltert nach Mitarbeiter und Status (z. B. ?status=Beantragt).</summary>
    [HttpGet]
    [ProducesResponseType<List<UrlaubsantragDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<UrlaubsantragDto>>> GetAll(int? mitarbeiterId, UrlaubsStatus? status)
    {
        // In der URL nimmt ASP.NET für ein Enum auch Zahlen an, sogar ungültige wie ?status=7.
        // Die lehnen wir ab, wie es der UrlaubsStatusJsonConverter im JSON auch tut.
        if (status is not null && !Enum.IsDefined(status.Value))
        {
            ModelState.AddModelError(nameof(status), $"Den Status '{(int)status.Value}' gibt es nicht.");
            return ValidationProblem(ModelState);
        }

        return await service.GetAllAsync(mitarbeiterId, status);
    }

    /// <summary>Ein Antrag.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<UrlaubsantragDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UrlaubsantragDto>> GetById(int id)
    {
        var antrag = await service.GetByIdAsync(id);
        return antrag is null ? AntragNichtGefunden(id) : antrag;
    }

    /// <summary>Erfasst einen Antrag im Status Beantragt (201 mit Location-Header).</summary>
    [HttpPost]
    [ProducesResponseType<UrlaubsantragDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UrlaubsantragDto>> Create(UrlaubsantragErstellenDto dto)
    {
        try
        {
            var neu = await service.CreateAsync(dto);
            if (neu is null)
            {
                return NichtGefunden($"Es gibt keinen Mitarbeiter mit der Id {dto.MitarbeiterId}.");
            }

            // Location-Header zeigt auf GET /api/urlaubsantraege/{id}.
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

    /// <summary>Ändert Zeitraum und Kommentar eines beantragten Antrags.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, UrlaubsantragAendernDto dto)
    {
        try
        {
            var gefunden = await service.UpdateAsync(id, dto);
            return gefunden ? NoContent() : AntragNichtGefunden(id);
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

    /// <summary>Genehmigt einen beantragten Antrag.</summary>
    [HttpPut("{id:int}/genehmigen")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Genehmigen(int id)
    {
        try
        {
            var gefunden = await service.GenehmigenAsync(id);
            return gefunden ? NoContent() : AntragNichtGefunden(id);
        }
        catch (KonfliktException ex)
        {
            return Konflikt(ex);
        }
    }

    /// <summary>Lehnt einen beantragten Antrag ab.</summary>
    [HttpPut("{id:int}/ablehnen")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Ablehnen(int id)
    {
        try
        {
            var gefunden = await service.AblehnenAsync(id);
            return gefunden ? NoContent() : AntragNichtGefunden(id);
        }
        catch (KonfliktException ex)
        {
            return Konflikt(ex);
        }
    }

    /// <summary>Löscht einen Antrag (in jedem Status erlaubt).</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var gefunden = await service.DeleteAsync(id);
        return gefunden ? NoContent() : AntragNichtGefunden(id);
    }

    private ObjectResult AntragNichtGefunden(int id) =>
        NichtGefunden($"Es gibt keinen Urlaubsantrag mit der Id {id}.");

    // 404 als ProblemDetails mit deutschem Text.
    private ObjectResult NichtGefunden(string meldung) =>
        Problem(
            title: "Nicht gefunden",
            detail: meldung,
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
