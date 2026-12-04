# Projekt: Personalverwaltung (Schulprojekt, Abgabe 16.12.2026)

Die verbindliche Spezifikation liegt in `Dokumentation/Programmspezifikation_Personalverwaltung.docx`,
die Diagramm-Quellen in `Dokumentation/Diagramme/*.mmd`. Der Code muss zu diesen Diagrammen passen.
Wenn sich beim Programmieren etwas ändert, Diagramm (.mmd + PNG) und Spezifikation mit anpassen.

## Technik
- .NET 10 (LTS), C# 14, Visual Studio 2026, Windows
- Solution `src/Personalverwaltung.sln` mit 4 Projekten:
  - `Personalverwaltung.Shared` – DTOs + Enum `UrlaubsStatus` (Beantragt=0, Genehmigt=1, Abgelehnt=2)
  - `Personalverwaltung.Api` – ASP.NET Core Web API (Controller), Services mit Interfaces, EF Core 10 + SQLite (`personal.db`), Migrationen, Seed (3 Abteilungen, 10 Mitarbeiter), OpenAPI + Swagger UI
  - `Personalverwaltung.Client` – WPF, MVVM ohne Fremd-Framework (eigene `ViewModelBase`, `RelayCommand`), `IApiClient`/`ApiClient` mit HttpClient, Basis-URL aus appsettings.json
  - `Personalverwaltung.Tests` – xUnit, SQLite In-Memory, WebApplicationFactory
- Code, Bezeichner und Oberfläche auf Deutsch (ohne Umlaute in Bezeichnern, z. B. `Urlaubsantraege`).
- Bewusst einfach halten: kein Login, keine Rollen, kein Repository-Pattern (DbContext reicht).

## Datenmodell
- Abteilung(Id, Name unique max 100)
- Mitarbeiter(Id, Vorname max 50, Nachname max 50, Email unique max 100, Position? max 100, Eintrittsdatum DateOnly, AbteilungId FK RESTRICT)
- Urlaubsantrag(Id, MitarbeiterId FK CASCADE, Startdatum, Enddatum, Kommentar? max 250, Status, ErstelltAm)

## Geschäftsregeln (HTTP-Codes)
- Doppelte E-Mail / doppelter Abteilungsname → 409
- Abteilung mit Mitarbeitern löschen → 409
- Enddatum < Startdatum → 400
- Überschneidung mit beantragtem/genehmigtem Antrag desselben Mitarbeiters → 409
- Ändern (Zeitraum, Kommentar), Genehmigen und Ablehnen nur im Status Beantragt, sonst 409; beim Ändern zählt der Antrag selbst bei der Überschneidung nicht mit
- Werktage = Mo–Fr zwischen Start und Ende inkl., ohne Feiertage
- Fehler als ProblemDetails
- Datumsformat in JSON und Oberfläche: dd-MM-yyyy (eigener JsonConverter für DateOnly in API und Client)

## Endpunkte
Siehe Kapitel 8 der Spezifikation: `/api/abteilungen`, `/api/mitarbeiter?suche=&abteilungId=`,
`/api/urlaubsantraege?mitarbeiterId=&status=`, `PUT /api/urlaubsantraege/{id}` (ändern),
`PUT /api/urlaubsantraege/{id}/genehmigen|ablehnen`.

## Tests
Testfälle TF-01 bis TF-16 sowie TF-19 und TF-20 aus Kapitel 11.2 als automatisierte xUnit-Tests umsetzen
(Testnamen mit TF-Nummer beginnen, z. B. `TF04_DoppelteEmail_Liefert409`). TF-17/18 sind manuell.

## Vorgehen
Laut Doku: Sprint 1 (16.–20.11.): API komplett · Sprint 2 (23.–27.11.): WPF für Mitarbeiter/Abteilungen ·
Sprint 3 (30.11.–04.12.): WPF Urlaub, Tests, README. (Die Sprint-Daten sind nur für die Dokumentation;
tatsächliche Abgabe ist am 16.12.2026.)
Der Schüler muss den Code erklären können: verständlich kommentieren, keine unnötigen Abstraktionen.

## Commits
Format:
```
<prefix>: <kurz, worum es geht>

- einzelne Änderung
- noch eine, wenn sie eigenständig erklärungswürdig ist

Optionaler Absatz mit dem Warum, wenn es nicht offensichtlich ist.
```
- Erlaubte Prefixe: `feature`, `fix`, `refactor`, `test`, `doc`, `ci`, `chore`
- Betreffzeile: Englisch, Imperativ, nach dem Doppelpunkt kleingeschrieben, kein Punkt am Ende, möglichst unter 72 Zeichen.
- Die `-`-Punkte sind optional: Bei einem Einzeiler-Commit weglassen, statt Selbstverständliches aufzuzählen.
- Wo das Warum nicht offensichtlich ist, gehört es in einen Absatz unter die Liste.

Beispiele:
```
fix: return 409 when vacation requests overlap
```
```
feature: add vacation request approval to wpf client

- add approve/reject buttons to UrlaubsantraegeView
- refresh list after status change

Buttons are only enabled for status Beantragt, so the user never
runs into the 409 from the API in normal use.
```
