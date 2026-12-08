namespace Personalverwaltung.Api.Services;

/// <summary>
/// Wird von einem Service geworfen, wenn eine Geschäftsregel verletzt wird (z. B. doppelter
/// Abteilungsname, Abteilung mit Mitarbeitern löschen). Der Controller setzt sie in
/// HTTP 409 (Conflict) mit einem ProblemDetails-Text um. Die Meldung ist deshalb auf Deutsch
/// und für den Anwender lesbar.
/// </summary>
public class KonfliktException(string meldung) : Exception(meldung);
