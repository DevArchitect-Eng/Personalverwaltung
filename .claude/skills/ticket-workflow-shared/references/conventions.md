# Konventionen

Gilt für alle Ticket-Workflow-Skills. Projektregeln in `CLAUDE.md` haben Vorrang und werden
hier nicht dupliziert.

Weitere Referenzen in diesem Ordner:

- `board.md` — Project- und Feld-IDs, Meilensteine, Labels
- `ticket-format.md` — Folge-Tickets anlegen

## Branches

Schema: `<nummer>-<inhaltlicher-slug>`, z. B. `17-api-integration-tests`.

Immer vom aktuellen `main` abzweigen. Kein direkter Push auf `main`. Ist ein Branch falsch
benannt, vor dem ersten Push umbenennen.

## Commits

Format und Prefixe stehen in `CLAUDE.md` § Commits — sie gelten für **jeden** Commit im
Projekt. Kurzform: `<prefix>: <betreff>` (Englisch, Imperativ, klein, kein Punkt), darunter
optional `-`-Punkte und ein Absatz mit dem Warum. Lieber mehrere kleine Commits als einen
großen.

Für Ticket-Arbeit zusätzlich: Der erste Commit auf einem Ticket-Branch nennt die Ticketnummer
im Body (`Ticket: #17`), damit die Zuordnung auch ohne PR erkennbar bleibt.

## Verifikationskette

Nach jeder inhaltlichen Änderung lokal ausführen — dieselben Schritte wie die Pipeline:

```bash
dotnet restore src/Personalverwaltung.slnx
dotnet build src/Personalverwaltung.slnx --no-restore -warnaserror
dotnet test src/Personalverwaltung.slnx --no-build
```

Hinweise:

- Auf macOS lässt sich das WPF-Projekt nur mit `-p:EnableWindowsTargeting=true` bauen
  (an restore und build anhängen); starten lässt sich der Client dort nicht. Maßgeblich ist
  der Pipeline-Lauf auf `windows-latest`.
- Ist das .NET-10-SDK lokal nicht installiert (`dotnet --list-sdks`), **anhalten und fragen**,
  ob es installiert werden soll oder ob die Pipeline als einziger Nachweis reicht. Nicht
  stillschweigend überspringen.
- Gibt es die Solution noch nicht (vor #1), entfällt die Kette; das im Bericht sagen.
- Bei API-Änderungen, wo sinnvoll, die API starten und die betroffenen Endpunkte über
  Swagger UI bzw. `curl` prüfen. Bei Client-Änderungen sagen, dass die Oberfläche nur unter
  Windows manuell geprüft werden kann (TF-17/18 sind manuell).

## Dokumentation aktuell halten

Nach dem Umsetzen, **vor** der lokalen Verifikation: prüfen, ob das Ticket etwas verändert, das
beschrieben ist, und die Beschreibung bei Bedarf im selben PR mitziehen — nicht als Nachtrag
und nicht als eigenes Ticket.

Konkret zu prüfen:

- **Diagramme `Dokumentation/Diagramme/*.mmd`:** Klassen, Methoden, Beziehungen,
  ER-Modell, Komponenten. Weicht der Code ab, `.mmd` anpassen **und** das PNG neu erzeugen:
  ```bash
  npx -y @mermaid-js/mermaid-cli -i Dokumentation/Diagramme/<name>.mmd -o Dokumentation/Diagramme/<name>.png -b white -s 2
  ```
- **Spezifikation `Programmspezifikation_Personalverwaltung.docx`:** Endpunkte (Kap. 8),
  Datenmodell, Geschäftsregeln, Testfälle (Kap. 11.2). Bearbeiten mit dem `docx`-Skill.
  Weil die Spezifikation verbindlich ist: Änderungen daran **vorher kurz ankündigen und
  bestätigen lassen** (Rückfrage), dann umsetzen.
- **CLAUDE.md:** Datenmodell, Geschäftsregeln, Endpunkte, Technik.
- **README.md:** Voraussetzungen, Starten (ab Sprint 2), Ordner.

Maßstab: Stimmt die Beschreibung nach der Änderung noch? Wenn nein, aktualisieren; wenn ja,
nichts anfassen. Kein pauschales Update „zur Sicherheit".

## Akzeptanzkriterien abhaken

Sobald Umsetzung, lokale Verifikation und Review abgeschlossen sind — in `/do-ticket` also
nach Schritt „Review", vor dem PR —, das Issue erneut lesen und jedes Akzeptanzkriterium
**einzeln** gegen das tatsächliche Ergebnis prüfen: bestandener Test, beobachtetes Verhalten,
tatsächlich vorhandener Code. Nicht raten und nicht pauschal alles abhaken.

- Nachweislich erfüllte Kriterien im Issue-Body von `- [ ]` auf `- [x]` setzen:
  ```bash
  gh issue view <nummer> --json body --jq .body > /tmp/body.md   # bearbeiten
  gh issue edit <nummer> --body-file /tmp/body.md
  ```
  Nur die betroffenen Checkbox-Zeilen ändern sich, alles andere bleibt wortgleich.
- Kriterien, die nur unter Windows/Visual Studio prüfbar sind (z. B. „öffnet in Visual Studio
  2026"), nicht abhaken, wenn sie nicht geprüft wurden — im PR-Body nennen.
- Nicht erfüllte Kriterien bleiben unverändert. Grund im PR-Body unter
  „Offene Risiken / Annahmen" nennen, nicht stillschweigend übergehen.
- Tickets im Bug-Format (kein `## Akzeptanzkriterien`-Block): Schritt entfällt.
- Läuft ohne Rückfrage (siehe „GitHub-Schreibaktionen").

## Pull Requests

Titel wie der Commit-Betreff. Body-Struktur:

```markdown
## Zusammenfassung
Was wurde geändert und warum. Bezug zur Spezifikation (US-xx, TS-xx, TF-xx).

## Tests
Welche Prüfungen liefen, mit Ergebnis (Build, `dotnet test`, manuelle Prüfungen).

## Dokumentation
Angepasste Diagramme / Spezifikation / CLAUDE.md / README — oder „Keine Änderung nötig".

## Migrationen
Keine — oder Datenbankänderungen beschreiben.

## Offene Risiken / Annahmen
Getroffene Annahmen, die nicht aus Code, Spezifikation oder Ticket ableitbar waren;
nicht abgehakte Akzeptanzkriterien mit Grund.

Closes #<nummer>
```

## CI

`.github/workflows/ci.yml` (GitHub Actions, `windows-latest`, .NET 10): restore, build ohne
Warnungen, `dotnet test`. Läuft bei jedem Pull Request.

Branch-Schutzregel auf `main` (seit #23, Repository ist öffentlich): Pull Request erforderlich
(0 Approvals), Check `build-and-test` muss grün sein, Branch muss aktuell sein; gilt auch für
Administratoren, kein Force-Push, kein Löschen. Ein roter oder fehlender Check blockiert den
Merge also technisch. Ist ein PR-Branch hinter `main`, vor dem Merge `main` einarbeiten und
die CI erneut laufen lassen.

Bei roter CI gezielt im selben Branch reparieren, **maximal 3 Versuche**. Danach anhalten,
den PR offen lassen und klar als blockiert melden — keine Endlosschleife.

## Review- und Merge-Policy

Konservativ, vom Nutzer festgelegt:

- **Code Review vor jedem Merge** — verpflichtend (z. B. `/code-review` auf niedriger bis
  mittlerer Stufe).
- **Security Review** zusätzlich bei sicherheits- oder datenrelevanten Änderungen. In diesem
  Projekt sind das: DbContext, Migrationen und Seed, Löschregeln (CASCADE/RESTRICT),
  Eingabevalidierung und Fehlerantworten der API, Konfiguration (`appsettings.json`,
  Verbindungszeichenfolgen) und die Pipeline.
- **Merge nur durch den Nutzer.** Niemals selbst mergen, auch nicht bei grüner CI und
  sauberem Review. PR offen lassen und zur Freigabe vorlegen; der Nutzer schaut drüber und
  mergt.
- Kostenpflichtige oder nutzergetriggerte Review-Modi (z. B. `/code-review ultra`) **nie**
  selbst auslösen.

Empfohlene Merge-Methode: **Merge Commit** (nicht Squash), damit die einzelnen Commits auf
`main` erhalten bleiben. Branch nach dem Merge löschen.

## GitHub-Schreibaktionen

Erlaubt ohne Rückfrage: Issues kommentieren/bearbeiten (inkl. Akzeptanzkriterien abhaken),
Board-Status setzen, Ticket-Branch pushen, PR öffnen.

Nur mit ausdrücklicher Freigabe: Merge, Issues schließen, neue Issues anlegen,
Repository-Einstellungen, Secrets, Labels anlegen oder löschen.

## Rückfragen

Grundsatz des Nutzers: **Bei Unklarheiten immer fragen.** Drei Fälle lösen sicher eine
Rückfrage aus:

1. **Fachliche Entscheidungen und offene Fragen** — was weder Ticket, Kommentare,
   Spezifikation, Diagramme noch Code eindeutig beantworten.
2. **Widersprüche** zwischen Ticket, Spezifikation, Diagramm und `CLAUDE.md`.
3. **Alles, was Code außerhalb des Ticket-Scopes betrifft** — hier wird **immer** gefragt,
   ohne eigene Abwägung, ob es die Unterbrechung wert ist.

Was eindeutig ableitbar ist, selbst klären und die Annahme im PR dokumentieren.

### Was „außerhalb des Scopes" heißt

- **Zählt dazu:** jede Änderung an einer Datei, die das Ticket nicht ohnehin betrifft. Dazu
  jeder Bug, jede Tech Debt und jeder Sicherheitsfund außerhalb des Tickets — auch wenn er nur
  beobachtet und gar nicht behoben werden soll.
- **Zählt nicht dazu:** Entscheidungen innerhalb des eigenen Diffs — Benennung, Aufteilung,
  Kommentare, Teststruktur. Das ist normale Umsetzungsarbeit.

### Wann gefragt wird

**Vor dem Programmieren**, in `/do-ticket` Schritt 3, bevor der Branch entsteht. Deshalb gehört
zum Ticketverständnis ein Blick auf den betroffenen Code und die Spezifikation.

Fällt später trotzdem etwas auf, sofort fragen und die Umsetzung so lange anhalten — nicht
nebenbei miterledigen und nicht erst im PR-Body erwähnen.

## Nebenbefunde

Echte Funde außerhalb des Ticket-Scopes sind rückfragepflichtig: erst vorlegen, dann
entscheidet der Nutzer, was daraus wird. Nach der Freigabe als eigenes Issue anlegen — Format
nach `ticket-format.md`, im Body auf das Ursprungsticket verweisen. Ohne Freigabe entsteht kein
Issue, und Scope-Ausweitung im laufenden PR gibt es nicht.
