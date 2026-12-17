# Personalverwaltung

Schulprojekt: Verteiltes System zur Verwaltung von Mitarbeitern, Abteilungen und Urlaubsanträgen.
WPF-Client (MVVM) · ASP.NET Core Web API · SQLite / Entity Framework Core · .NET 10

## Ordner
- `Dokumentation/` – Programmspezifikation und Diagramme (Mermaid-Quellen `.mmd` + PNG)
- `src/` – Visual-Studio-Solution `Personalverwaltung.slnx` mit den Projekten Shared, Api, Client (WPF) und Tests (xUnit)

## Voraussetzungen
- Windows 10/11
- Visual Studio 2026 mit den Workloads „ASP.NET und Webentwicklung“ und „.NET-Desktopentwicklung“
- .NET 10 SDK (prüfen mit `dotnet --list-sdks`)
- HTTPS-Entwicklerzertifikat, einmal pro Rechner einrichten:
  ```
  dotnet dev-certs https --trust
  ```
  Windows fragt dabei nach, ob dem Zertifikat vertraut werden soll: mit „Ja“ bestätigen. Visual Studio bietet das beim ersten Start der API auch selbst an. Ohne vertrautes Zertifikat kann der Client die API unter `https://localhost:7001` nicht erreichen.

## Starten
Der Client holt alle Daten über die API. **Deshalb immer zuerst die API starten, dann den Client.**

### API
- **Visual Studio:** `src/Personalverwaltung.slnx` öffnen, im Projektmappen-Explorer Rechtsklick auf `Personalverwaltung.Api` → „Als Startprojekt festlegen“, oben das Startprofil `https` wählen und mit F5 starten.
- **Kommandozeile** (im Hauptordner des Repositorys):
  ```
  dotnet run --project src/Personalverwaltung.Api
  ```
  Die API läuft, sobald `Now listening on: https://localhost:7001` erscheint. Beenden mit Strg+C.

Die API ist dann unter `https://localhost:7001` erreichbar (zusätzlich `http://localhost:5001`). Die Swagger UI mit allen Endpunkten und „Try it out“ liegt unter **https://localhost:7001/swagger**; Visual Studio öffnet sie beim Start automatisch im Browser.

### Client
- **Visual Studio:** Läuft die API schon aus Visual Studio, Rechtsklick auf `Personalverwaltung.Client` → „Debuggen“ → „Neue Instanz starten“.
- **Kommandozeile** (in einem zweiten Fenster, die API läuft weiter):
  ```
  dotnet run --project src/Personalverwaltung.Client
  ```

Meldet der Client, dass die API nicht erreichbar ist, läuft sie noch nicht (oder unter einer anderen Adresse, siehe [Basis-URL](#basis-url-des-clients)). Dann die API starten, den Client schließen und neu starten.

### API und Client gemeinsam aus Visual Studio starten
Einmal einrichten, danach starten beide mit F5:
1. Im Projektmappen-Explorer Rechtsklick auf die Projektmappe → „Startprojekte konfigurieren…“.
2. „Mehrere Startprojekte“ wählen.
3. Bei `Personalverwaltung.Api` und `Personalverwaltung.Client` die Aktion „Starten“ einstellen, `Shared` und `Tests` bleiben auf „Keine“. Bei der Api als Startprofil `https` wählen, falls die Spalte angezeigt wird.
4. `Personalverwaltung.Api` mit den Pfeiltasten über den Client schieben, damit die API zuerst startet. Mit „OK“ bestätigen.

Die Einstellung speichert Visual Studio nur lokal im Ordner `.vs` (nicht im Repository), sie muss also nach jedem neuen Klonen einmal gemacht werden.
Visual Studio startet beide Programme gleichzeitig und wartet nicht, bis die API bereit ist. Ist der Client schneller und meldet „nicht erreichbar“, den Client schließen und über Rechtsklick → „Debuggen“ → „Neue Instanz starten“ erneut öffnen.

## Basis-URL des Clients
Die Adresse der API steht in `src/Personalverwaltung.Client/appsettings.json`:
```json
{
  "ApiBasisUrl": "https://localhost:7001/"
}
```
Sie passt zum Startprofil `https` der API. Läuft die API unter einer anderen Adresse (z. B. mit dem Startprofil `http` unter `http://localhost:5001/` oder auf einem anderen Rechner), hier die Adresse eintragen und den Client neu bauen und starten. Der Build kopiert die Datei in den Programmordner (`bin/Debug/net10.0-windows`). Dort lässt sie sich auch direkt ändern, ohne neu zu bauen; der nächste Build überschreibt sie dann aber wieder.

## Datenbank
- Die API legt die SQLite-Datenbank `personal.db` beim Start selbst an (im Projektordner `src/Personalverwaltung.Api`) und spielt dabei alle Migrationen aus `Data/Migrations` ein.
- Eine neue Datenbank enthält Testdaten: 3 Abteilungen (Vertrieb, Personal, IT) und 10 Mitarbeiter.
- **Datenbank zurücksetzen:** API beenden, `personal.db` im Ordner `src/Personalverwaltung.Api` löschen (falls vorhanden auch `personal.db-shm` und `personal.db-wal`), API neu starten. Danach sind wieder genau die Testdaten vorhanden.
- `personal.db` ist nicht eingecheckt (`.gitignore`), die Migrationen schon.

## Tests
Die Unit- und Integrationstests (xUnit) brauchen keine laufende API und verändern `personal.db` nicht: Sie arbeiten mit einer SQLite-Datenbank im Arbeitsspeicher.
- **Visual Studio:** Menü „Test“ → „Test-Explorer“ → „Alle Tests ausführen“.
- **Kommandozeile** (im Hauptordner des Repositorys):
  ```
  dotnet test src/Personalverwaltung.slnx
  ```

Die manuellen Testfälle TF-17 und TF-18 und das Testprotokoll stehen in der Programmspezifikation (Kapitel 11).

## Diagramme
Die Diagramme in `Dokumentation/Diagramme` sind als Text in Mermaid geschrieben (`.mmd`). Die PNG-Bilder erzeugt das Kommandozeilenwerkzeug `mmdc` aus dem npm-Paket `@mermaid-js/mermaid-cli` (dafür wird Node.js benötigt), zum Beispiel im Hauptordner des Repositorys:
```
npx -y @mermaid-js/mermaid-cli -i Dokumentation/Diagramme/04_ER_Modell.mmd -o Dokumentation/Diagramme/04_ER_Modell.png -b white -s 2
```
Nach einer Änderung an einer `.mmd`-Datei das PNG neu erzeugen, das Bild in der Programmspezifikation ersetzen und die PDF neu exportieren.

## Arbeitsweise
- Jedes Ticket wird in einem eigenen Branch umgesetzt: `<issue-nr>-<kurzbeschreibung>`, z. B. `17-api-integration-tests`.
- Fertige Arbeit kommt per Pull Request nach `main`; im PR-Text steht `Closes #<nr>`, damit das Ticket beim Merge geschlossen wird.
- Bei jedem Pull Request baut die Pipeline (GitHub Actions, `.github/workflows/ci.yml`) die Solution ohne Warnungen und führt alle Tests aus. Die Testergebnisse hängen als Artefakt `testergebnisse` am Lauf.
- Gemergt wird nur bei grüner Pipeline; eine Branch-Schutzregel auf `main` erzwingt das (kein direkter Push auf `main`).
- Die Pipeline gibt es nur im [Repository auf GitHub](https://github.com/DevArchitect-Eng/Personalverwaltung); der Ordner `.github` ist nicht Teil des Abgabe-ZIPs.

## Planung
- [Sprint-Board (GitHub Projects)](https://github.com/users/DevArchitect-Eng/projects/4) – Taskboard mit den Tickets aller Sprints
- [Tickets und Meilensteine](https://github.com/DevArchitect-Eng/Personalverwaltung/milestones) – Sprint 1 bis 3 und Abschluss
