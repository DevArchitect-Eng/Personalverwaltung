# Board-Referenz

GitHub Project mit den unten festgehaltenen IDs. **Nicht bei jeder Skill-Ausführung neu
ermitteln** — diese Datei ist die Quelle. Nur aktualisieren, wenn ein `gh`-Aufruf tatsächlich
fehlschlägt, weil sich eine ID geändert hat.

## Sprint-Board

| Feld | Wert |
| --- | --- |
| Repository | `DevArchitect-Eng/Personalverwaltung` |
| Default-Branch | `main` |
| Project-Nummer | `4` |
| Project-Owner | `DevArchitect-Eng` (User, nicht Org) |
| Project-ID | `PVT_kwHOEuK3vc4Bulxm` |
| URL | https://github.com/users/DevArchitect-Eng/projects/4 |

## Status-Feld

Feld-ID: `PVTSSF_lAHOEuK3vc4Bulxmzhspix4`

| Option | ID | Wann |
| --- | --- | --- |
| To Do | `27c8198a` | neue Tickets |
| In Arbeit | `9d227108` | ab `/do-ticket` Schritt 2, auch während der PR offen ist |
| Erledigt | `530ac170` | nach dem Merge durch den Nutzer |

Ein „In Review" gibt es nicht. Weitere Felder (Priority, Size, Quelle, Blocker) existieren
ebenfalls nicht — Abhängigkeiten stehen als Text im Issue-Body (siehe `ticket-format.md`).

## Status setzen

```bash
gh project item-edit \
  --project-id PVT_kwHOEuK3vc4Bulxm \
  --id <ITEM_ID> \
  --field-id PVTSSF_lAHOEuK3vc4Bulxmzhspix4 \
  --single-select-option-id <OPTION_ID>
```

Die `<ITEM_ID>` ist die Project-Item-ID (`PVTI_…`, nicht die Issue-Nummer). Ermitteln über:

```bash
gh project item-list 4 --owner DevArchitect-Eng --format json --limit 200 \
  --jq '.items[] | select(.content.number == <nummer>) | .id'
```

## Issue aufs Board legen

```bash
gh project item-add 4 --owner DevArchitect-Eng --url <ISSUE_URL>
```

## Meilensteine

`Sprint 1 – Web-API`, `Sprint 2 – WPF-Client`, `Sprint 3 – Urlaub und Tests`, `Abschluss`
(Gedankenstrich `–`, nicht Bindestrich).

## Labels

Pflicht: `bug` **oder** `enhancement`. Bereich: `api`, `client`, `tests`, `doku`,
`user-story`, `technisch`. Daneben die GitHub-Standardlabels. Keine neuen Labels erfinden.
