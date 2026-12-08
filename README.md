# Personalverwaltung

Schulprojekt: Verteiltes System zur Verwaltung von Mitarbeitern, Abteilungen und Urlaubsanträgen.
WPF-Client (MVVM) · ASP.NET Core Web API · SQLite / Entity Framework Core · .NET 10

## Ordner
- `Dokumentation/` – Programmspezifikation (Word, später PDF) und Diagramme (Mermaid-Quellen + PNG)
- `src/` – Visual-Studio-Solution `Personalverwaltung.slnx` mit den Projekten Shared, Api, Client (WPF) und Tests (xUnit)

## Planung
- [Sprint-Board (GitHub Projects)](https://github.com/users/DevArchitect-Eng/projects/4) – Taskboard mit den Tickets aller Sprints
- [Tickets und Meilensteine](https://github.com/DevArchitect-Eng/Personalverwaltung/milestones) – Sprint 1 bis 3 und Abschluss

## Arbeitsweise
- Jedes Ticket wird in einem eigenen Branch umgesetzt: `<issue-nr>-<kurzbeschreibung>`, z. B. `17-api-integration-tests`.
- Fertige Arbeit kommt per Pull Request nach `main`; im PR-Text steht `Closes #<nr>`, damit das Ticket beim Merge geschlossen wird.
- Bei jedem Pull Request baut die Pipeline (GitHub Actions, `.github/workflows/ci.yml`) die Solution ohne Warnungen und führt alle Tests aus. Die Testergebnisse hängen als Artefakt `testergebnisse` am Lauf.
- Gemergt wird nur bei grüner Pipeline; eine Branch-Schutzregel auf `main` erzwingt das (kein direkter Push auf `main`).

## Voraussetzungen
- Windows 10/11
- Visual Studio 2026 mit den Workloads „ASP.NET und Webentwicklung“ und „.NET-Desktopentwicklung“
- .NET 10 SDK (prüfen mit `dotnet --list-sdks`)

## Starten
_Wird nach Sprint 2 ergänzt (zuerst API starten, dann Client)._

## Datenbank
- Die API legt die SQLite-Datenbank `personal.db` beim Start selbst an (im Projektordner `src/Personalverwaltung.Api`) und spielt dabei alle Migrationen aus `Data/Migrations` ein.
- Eine neue Datenbank enthält Testdaten: 3 Abteilungen (Vertrieb, Personal, IT) und 10 Mitarbeiter.
- **Datenbank zurücksetzen:** API beenden, `personal.db` löschen, API neu starten. Danach sind wieder genau die Testdaten vorhanden.
- `personal.db` ist nicht eingecheckt (`.gitignore`), die Migrationen schon.
