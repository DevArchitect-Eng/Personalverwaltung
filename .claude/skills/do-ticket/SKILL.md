---
name: do-ticket
description: Setzt ein bestehendes GitHub-Issue der Personalverwaltung vollständig um — Branch, Implementierung, Verifikation, Review, PR, CI und Merge-Gate. Aufruf mit der Ticketnummer.
---

# do-ticket

Aufruf: `/do-ticket <nummer>`

Lies zuerst `../ticket-workflow-shared/references/conventions.md` und
`../ticket-workflow-shared/references/board.md`. Projektregeln in `CLAUDE.md` gelten
zusätzlich, ebenso die Spezifikation `Dokumentation/Programmspezifikation_Personalverwaltung.docx`
und die Diagramme in `Dokumentation/Diagramme/*.mmd` — der Code muss zu ihnen passen.

Gibt es einen QA-/Test-Agenten im Projekt, diesen für die Verifikation verwenden statt einen
eigenen Ablauf zu erfinden. Aktuell existiert keiner (`.claude/agents/` ist nicht vorhanden).

## Ablauf

### 1. Ticket verstehen

```bash
gh issue view <nummer> --comments
```

Prüfe, ob das Ticket bereits bearbeitet, gelöst oder blockiert ist — offene PRs, verlinkte
Branches, Kommentare, Abhängigkeiten im Text („braucht #12", „nach #12", „blockiert durch #12").
Ist eine Abhängigkeit noch offen oder trifft sonst etwas davon zu: anhalten und berichten statt
doppelt oder auf fehlendem Fundament zu arbeiten.

Prüfe den aktuellen Code gegen die Beschreibung. Manche Tickets sind bereits durch andere
Änderungen erledigt.

Die im Ticket genannten Stellen der Spezifikation (US-xx, TS-xx, TF-xx, Kapitel) und die
passenden Diagramme lesen.

### 2. Board auf „In Arbeit"

Item-ID ermitteln und Status setzen (Befehle in `board.md`). Ist das Issue nicht auf dem
Board, zuerst hinzufügen.

### 3. Vor dem Programmieren fragen

Alles hier wird geklärt, **bevor** ein Branch entsteht:

- **Offene Fragen aus dem Ticket** — der Abschnitt „Offene Fragen / zu klären bei Umsetzung".
  Was Code, Spezifikation, Diagramme oder Ticket-Kommentare eindeutig beantworten, selbst
  klären und die Annahme später im PR dokumentieren. Alles andere fragen.
- **Fachliche Entscheidungen** — nur die, die niemand aus dem Repository beantworten kann.
- **Widersprüche zwischen Ticket, Spezifikation, Diagramm und `CLAUDE.md`** — immer fragen,
  nicht selbst eine Seite wählen.
- **Alles, was Code außerhalb des Tickets betrifft** — hier **immer** fragen. Dafür jetzt
  den betroffenen Code ansehen: Was hängt am Ticket dran, das es selbst nicht abdeckt?
  Abgrenzung in `../ticket-workflow-shared/references/conventions.md` § Rückfragen.

Fragen gesammelt stellen und auf die Antwort warten. Fällt beim Umsetzen doch noch etwas auf,
sofort fragen und so lange anhalten. **Im Zweifel fragen statt raten.**

### 4. Branch anlegen

```bash
git checkout main && git pull
git checkout -b <nummer>-<inhaltlicher-slug>
```

Slug kurz, kleingeschrieben, Englisch, mit Bindestrichen, z. B. `17-api-integration-tests`.
Hat `main` uncommittete Änderungen, die nicht zum Ticket gehören: nicht mitnehmen, nicht
verwerfen — anhalten und fragen.

### 5. Umsetzen

Konventionen aus `CLAUDE.md` einhalten: Controller + Services mit Interfaces, DbContext ohne
Repository-Pattern, MVVM ohne Fremd-Framework, deutsche Bezeichner ohne Umlaute,
Datumsformat dd-MM-yyyy, Sortieren und Datumsvergleiche in C# statt in LINQ-to-SQL.
Code verständlich kommentieren — der Schüler muss ihn erklären können. Keine unnötigen
Abstraktionen, keine Scope-Ausweitung.

Bei Testtickets: Testnamen beginnen mit der TF-Nummer (`TF04_DoppelteEmail_Liefert409`).

Commits nach `CLAUDE.md` § Commits, lieber mehrere kleine als einen großen.

### 6. Dokumentation aktuell halten

Prüfen, ob README.md, CLAUDE.md, Diagramme (`.mmd` + PNG) oder die Spezifikation durch dieses
Ticket veraltet werden, und sie bei Bedarf im selben PR mitziehen — siehe `conventions.md` §
„Dokumentation aktuell halten". Kein eigener Schritt für später, kein eigenes Ticket dafür.

### 7. Lokale Verifikation

Verifikationskette aus `conventions.md` ausführen (restore, build ohne Warnungen, test).

### 8. Review

Code Review durchführen — verpflichtend. Bei sicherheits- oder datenrelevanten Änderungen
(Liste in `conventions.md`) zusätzlich Security Review. Findings beheben, danach Schritt 7
erneut ausführen.

Kostenpflichtige oder nutzergetriggerte Review-Modi nie selbst auslösen.

### 9. Akzeptanzkriterien abhaken

Jedes Akzeptanzkriterium einzeln gegen das tatsächliche Ergebnis prüfen und nachweislich
erfüllte im Issue-Body abhaken. **Selbständig, ohne nachzufragen** — Details und der
`gh issue edit`-Befehl stehen in `conventions.md`. Nicht erfüllte bleiben unverändert und
werden im PR-Body unter „Offene Risiken / Annahmen" genannt.

### 10. PR öffnen

Push, dann PR mit der Body-Struktur aus `conventions.md` und `Closes #<nummer>`.
Board bleibt auf „In Arbeit" (ein „In Review" gibt es auf diesem Board nicht).

### 11. CI

```bash
gh pr checks --watch
```

Die Pipeline `.github/workflows/ci.yml` läuft bei jedem PR. Bei Rot gezielt im selben Branch
reparieren, maximal 3 Versuche. Danach anhalten, PR offen lassen, als blockiert melden.
Hat eine Reparatur den Code verändert, betroffene Akzeptanzkriterien aus Schritt 9 erneut
prüfen.

Existiert die Pipeline noch nicht (vor #23), gibt es keine Checks: das im Bericht offen sagen
und die lokale Verifikation aus Schritt 7 als einzigen Nachweis nennen.

### 12. Merge-Gate

Policy ist konservativ: **niemals selbst mergen.** Bei grüner CI und sauberem Review den PR
zur Freigabe vorlegen (Link, Zusammenfassung, Tests, Annahmen) und anhalten. Der Nutzer schaut
drüber und mergt selbst. Erst wenn er den Merge bestätigt hat: Board auf „Erledigt", lokal
auf `main` wechseln und pullen, Ticket-Branch lokal löschen.

### 13. Nebenbefunde

Funde außerhalb des Scopes sind zu diesem Zeitpunkt bereits vorgelegt — in Schritt 3 oder,
wenn sie erst beim Umsetzen auffielen, sofort danach. Was der Nutzer freigegeben hat, wird
jetzt als eigenes Issue angelegt — Format nach `CLAUDE.md` § Tickets und
`../ticket-workflow-shared/references/ticket-format.md`. Im Body auf das Ursprungsticket
verweisen.

Ohne Freigabe entsteht kein Issue.
