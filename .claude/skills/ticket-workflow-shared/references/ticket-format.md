# Ticket-Aufbau

Verbindlich beim Anlegen von Folge-Tickets aus `/do-ticket`. Die Regeln selbst stehen in
`CLAUDE.md` § Tickets (Titel, Body-Formate, Labels, Meilenstein, Board, Abhängigkeiten,
„ausreichend spezifiziert") und werden hier nicht dupliziert.

## Ergänzungen für Folge-Tickets

- Titel Englisch im Imperativ, Body Deutsch.
- Format nach der tatsächlichen Größe: kleiner Bug → **Problem**/**Vorschlag**, sonst
  Ziel / Funktionsumfang / Offene Fragen / Akzeptanzkriterien.
- Im Body auf das Ursprungsticket verweisen, z. B. „Aufgefallen bei #7".
- Bezug zur Spezifikation nennen, wenn vorhanden (US-xx, TS-xx, TF-xx, Kapitel).
- Labels: `bug` oder `enhancement` plus passende Bereichs-Labels (Liste in `board.md`).
- Meilenstein: der Sprint, in den die Arbeit fachlich gehört, sonst `Abschluss`.
- Aufs Board legen, Status „To Do" (Befehle in `board.md`).

Anlegen:

```bash
gh issue create --title "<titel>" --body "<body>" \
  --label enhancement --label api --milestone "Sprint 1 – Web-API"
```

## Abhängigkeiten im Text ausdrücken

Ohne Blocker-Feld erkennt `/do-ticket` Abhängigkeiten nur an Formulierungen wie
„braucht #12", „nach #12", „blockiert durch #12", „siehe #12". Im Zweifel explizit hinschreiben.

## Kommentare zählen mit

`/do-ticket` liest beim Umsetzen auch die Issue-Kommentare. Spätere Präzisierungen und Antworten
auf Rückfragen gehören dorthin.
