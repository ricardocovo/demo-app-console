# Little League Soccer Console

A keyboard-first, read-only terminal console for browsing the Little League Soccer API.

## Requirements

- .NET SDK 9.0.320 or a later feature-band SDK (the projects target .NET 8).
- The `ricardocovo/demo-app-api` service running and reachable.

## Run

From the repository root:

```powershell
dotnet run --project src\LittleLeagueSoccer.Console -- --api-url http://localhost:5249/
```

The API URL can also be set with `LEAGUE_API__BASEURL`. The default is
`http://localhost:5249/`.

Use the entity list on the left to browse Championships, Teams, Players, Games,
or Player Stats. Type in the filter field to search the selected collection
locally; terms are case-insensitive, accent-insensitive, and combined with AND.
Use Tab to move between entity types, the filter, records, and buttons; use the
arrow keys to move through a list. Select a row or press **Enter** on the
highlighted record to see its details and related records. Use **Refresh** to
reload collections and **Quit** to exit. The console
sends GET requests only; a request guard rejects any other HTTP method.

Terminal.Gui 1.19 is used to keep the console compatible with .NET 8; Terminal.Gui
2.0.1 currently targets .NET 10.

## Tests

```powershell
dotnet test LittleLeagueSoccer.Console.sln
```