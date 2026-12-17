# Projekt: Personalverwaltung (Schulprojekt, Abgabe 16.12.2026)

Die verbindliche Spezifikation liegt in `Dokumentation/Programmspezifikation_Personalverwaltung.docx`,
die Diagramm-Quellen in `Dokumentation/Diagramme/*.mmd`. Der Code muss zu diesen Diagrammen passen.
Wenn sich beim Programmieren etwas ändert, Diagramm (.mmd + PNG) und Spezifikation mit anpassen.

## Technik
- .NET 10 (LTS), C# 14, Visual Studio 2026, Windows
- Solution `src/Personalverwaltung.slnx` (neues Standardformat von .NET 10 / Visual Studio 2026) mit 4 Projekten:
  - `Personalverwaltung.Shared` – DTOs + Enum `UrlaubsStatus` (Beantragt=0, Genehmigt=1, Abgelehnt=2)
  - `Personalverwaltung.Api` – ASP.NET Core Web API (Controller), Services mit Interfaces, EF Core 10 + SQLite (`personal.db`), Migrationen, Seed (3 Abteilungen, 10 Mitarbeiter), OpenAPI + Swagger UI
  - `Personalverwaltung.Client` – WPF, MVVM ohne Fremd-Framework (eigene `ViewModelBase`, `RelayCommand`), `IApiClient`/`ApiClient` mit HttpClient, Basis-URL aus appsettings.json
  - `Personalverwaltung.Tests` – xUnit, SQLite In-Memory, WebApplicationFactory
- Code, Bezeichner und Oberfläche auf Deutsch (ohne Umlaute in Bezeichnern, z. B. `Urlaubsantraege`).
- Bewusst einfach halten: kein Login, keine Rollen, kein Repository-Pattern (DbContext reicht).

## Datenmodell
- Abteilung(Id, Name unique max 100)
- Mitarbeiter(Id, Vorname max 50, Nachname max 50, Email unique max 100, Position? max 100, Eintrittsdatum DateOnly, Urlaubstage int 0–100, AbteilungId FK RESTRICT)
  - `Resturlaub` wird nicht gespeichert, sondern berechnet: Urlaubstage − Werktage aller genehmigten Anträge (`Mitarbeiter.BerechneResturlaub()`, in C#). Gilt insgesamt, ohne Kalenderjahr.
- Urlaubsantrag(Id, MitarbeiterId FK CASCADE, Startdatum, Enddatum, Kommentar? max 250, Status, ErstelltAm in UTC)
- Datumswerte (`DateOnly`) werden in SQLite als Text im Format dd-MM-yyyy gespeichert (Value Converter in EF Core, Kapitel 6.2).
  Dieses Format lässt sich als Text nicht chronologisch sortieren oder vergleichen. Sortieren nach Datum und die
  Überschneidungsprüfung deshalb im Service nach dem Laden in C# machen, nicht in der SQL-Abfrage (kein `OrderBy`/`<=` auf Datumsspalten in LINQ-to-SQL).

## Geschäftsregeln (HTTP-Codes)
- Doppelte E-Mail / doppelter Abteilungsname → 409
- Abteilung mit Mitarbeitern löschen → 409
- Enddatum < Startdatum → 400
- Überschneidung mit beantragtem/genehmigtem Antrag desselben Mitarbeiters → 409
- Ändern (Zeitraum, Kommentar), Genehmigen und Ablehnen nur im Status Beantragt, sonst 409; beim Ändern zählt der Antrag selbst bei der Überschneidung nicht mit
- Werktage = Mo–Fr zwischen Start und Ende inkl., ohne Feiertage
- R7 Urlaubskonto: Antrag mit mehr Werktagen als Resturlaub → 409 beim Erfassen, Ändern und Genehmigen (Status bleibt dann Beantragt); beantragte und abgelehnte Anträge zählen nicht, beim Ändern zählt der Antrag selbst nicht mit. Urlaubstage unter die genehmigten Tage senken → 409. Fehlende Urlaubstage → 400
- Urlaubsantrag löschen ist in jedem Status erlaubt (204/404, Sicherheitsabfrage im Client)
- Fehler als ProblemDetails
- Datumsformat in Datenbank, JSON und Oberfläche: dd-MM-yyyy (eigener JsonConverter für DateOnly in API und Client)

## Endpunkte
Siehe Kapitel 8 der Spezifikation: `/api/abteilungen`, `/api/mitarbeiter?suche=&abteilungId=`,
`/api/urlaubsantraege?mitarbeiterId=&status=`, `GET /api/urlaubsantraege/{id}`, `PUT /api/urlaubsantraege/{id}` (ändern),
`PUT /api/urlaubsantraege/{id}/genehmigen|ablehnen`, `DELETE /api/urlaubsantraege/{id}`.

## Tests
Testfälle TF-01 bis TF-16 sowie TF-19 bis TF-29 aus Kapitel 11.2 als automatisierte xUnit-Tests umsetzen
(Testnamen mit TF-Nummer beginnen, z. B. `TF04_DoppelteEmail_Liefert409`). TF-17/18 sind manuell.
Unit- **und** Integrationstests entstehen in Sprint 1 zusammen mit der API und laufen bei jedem Pull Request in der Pipeline.

## Vorgehen
Laut Doku: Sprint 1 (16.–20.11.): API komplett inkl. Unit- und Integrationstests und Pipeline · Sprint 2 (23.–27.11.): WPF für Mitarbeiter/Abteilungen ·
Sprint 3 (30.11.–04.12.): WPF Urlaub, manuelle Tests/Testprotokoll, README. (Die Sprint-Daten sind nur für die Dokumentation;
tatsächliche Abgabe ist am 16.12.2026.)
Der Schüler muss den Code erklären können: verständlich kommentieren, keine unnötigen Abstraktionen.

## Workflow: Branch, Pull Request, Pipeline
- Jedes Ticket wird in einem eigenen Branch umgesetzt, Name `<issue-nr>-<kurzbeschreibung>` (z. B. `17-api-integration-tests`).
- Kein direkter Push auf `main`. Fertige Arbeit kommt per Pull Request nach `main`; im PR-Text `Closes #<nr>`, damit das Ticket beim Merge schließt.
- Bei jedem Pull Request läuft die Pipeline `.github/workflows/ci.yml` (GitHub Actions, `windows-latest`, .NET 10): restore, build ohne Warnungen, `dotnet test`.
- Gemergt wird nur bei grüner Pipeline. Abgesichert durch eine Branch-Schutzregel auf `main` (Pull Request und erfolgreicher Status-Check erforderlich).
- Schlägt die Pipeline fehl, wird im selben Branch nachgebessert, nicht in `main`.
- Die Pipeline (`.github/`) ist nur für die Entwicklung und gehört nicht ins Abgabe-ZIP (ebenso wenig `CLAUDE.md`, `.claude/` und `.gitignore`).
- Tickets werden mit dem Skill `/do-ticket <nr>` umgesetzt (`.claude/skills/do-ticket/`): Branch, Umsetzung, Tests, Review, PR, Pipeline. Gemergt wird nur vom Nutzer.

## Tickets (GitHub Issues)
Aufbau wie im Projekt PeakHabit. Gilt für jedes neue Issue, auch für Folge-Tickets.

Titel: Englisch, Imperativ, wie eine Commit-Betreffzeile ohne Prefix
(z. B. `Return 409 when vacation requests overlap`). Body auf Deutsch.

Body – Format nach der tatsächlichen Größe wählen (ein Einzeiler-Bug bekommt keine Funktionsumfang-Überschrift):

Kleiner/klarer Bug:
```markdown
**Problem**
<was ist kaputt oder fehlt, so konkret wie möglich, mit Datei/Zeile>

**Vorschlag**
<falls schon eine Lösungsidee erkennbar ist>
```

Größeres Feature oder Aufgabe:
```markdown
## Ziel
<worum geht es; Bezug zur Spezifikation, z. B. US-05, TF-07>

## Funktionsumfang
- <konkrete Punkte>

## Offene Fragen / zu klären bei Umsetzung
- <Unklarheiten, die erst bei der Umsetzung geklärt werden>

## Akzeptanzkriterien
- [ ] ...
```
Akzeptanzkriterien sind optional, aber empfohlen: Sie sagen eindeutig, wann das Ticket fertig ist.
Beim Abschließen die erledigten Kriterien abhaken.

Labels:
- Pflicht: `bug` **oder** `enhancement`.
- Dazu passende Bereichs-Labels: `api`, `client`, `tests`, `doku`, `user-story`, `technisch`.
  Keine neuen Labels erfinden.

Meilenstein: der passende Sprint bzw. `Abschluss`. Jedes Issue kommt aufs
[Sprint-Board](https://github.com/users/DevArchitect-Eng/projects/4), neue Tickets starten im ersten Status.

Abhängigkeiten: Das Board hat kein Blocker-Feld. Abhängigkeiten deshalb als Text in den Body schreiben
(„braucht #12", „nach #12", „blockiert durch #12", „siehe #12"). Ohne so eine Formulierung gilt ein Ticket als unabhängig.

Ausreichend spezifiziert ist ein Ticket, wenn man direkt mit der Umsetzung anfangen kann,
ohne sofort nachfragen zu müssen. Spätere Präzisierungen gehören in die Issue-Kommentare – die werden beim Umsetzen mitgelesen.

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
