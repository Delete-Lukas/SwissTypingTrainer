# tipp_

Touch typing trainer for programmers, using the Swiss German keyboard layout (CH-QWERTZ).
C# / .NET 10 / WPF.

The app is called **tipp_**. In the code (project, namespace, .exe) the technical name
`SwissTypingTrainer` is kept, and so is the data folder `%AppData%\SwissTypingTrainer\`,
so your saved progress stays where it is.

## Start

Open `SwissTypingTrainer.sln` in **Visual Studio 2026** and press **F5**.
Tests: **Test → Test-Explorer → Alle ausführen**.

## Project structure

| Folder | Contents |
|---|---|
| `Models/` | Data classes: lesson, key, statistics, settings |
| `Services/` | Logic without UI: `KeyboardLayoutService` (CH layout), `TypingEngine`, `LessonService`, `ExerciseGenerator`, `StatsService`, `ProgressService`, `SettingsService` |
| `ViewModels/` | One ViewModel per screen (MVVM with CommunityToolkit.Mvvm) |
| `Views/` | XAML screens, plus `Controls/` (text, chart) and `Converters/` |
| `Themes/` | Colors for dark and light mode |
| `Data/Lessons/` | One JSON file per lesson |
| `Data/Snippets/` | Code snippets (free practice, timed test, speed lesson) |

Saved data lives in `%AppData%\SwissTypingTrainer\` (`progress.json`, `stats.json`, `settings.json`).

## Adding a lesson

Create a new file in `Data/Lessons/`, for example `25-meine-lektion.json`:

```json
{
  "number": 25,
  "block": "E",
  "title": "Meine Lektion",
  "description": "Erklärung, die vor dem Start angezeigt wird.",
  "newCharacters": "",
  "exercises": [
    { "title": "Übung 1", "text": "var x = a?.b ?? c;\nif (x > 0) { y++; }" }
  ],
  "drills": { "style": "symbols", "count": 3, "lines": 2, "lineLength": 40, "reviewShare": 0.5 }
}
```

- `\n` in `text` = Enter (a new line). Indentation is written as spaces.
- `block`: A (Grundlagen), B (Code-Symbole), C (Operatoren), D (Echter Code), E (Extras).
- `drills` is optional. `style` can be:
  - `letters`, `capitals`, `numbers`, `symbols`: random characters from `newCharacters` plus characters from earlier lessons (`reviewShare` = share of repetition, 0–1).
  - `tokens`: random code patterns from `"tokens": ["¤ == ¤", "¤?.¤"]`. Every `¤` becomes a random short name.
  - `snippets`: random snippets from `Data/Snippets/<source>.json`, with `"timeLimitSeconds": 60` for timed rounds.

The tests check every lesson file automatically: every character must be typeable on the Swiss keyboard, and from lesson 7 on there must be enough symbols (blocks B/C ≥ 40 %, D ≥ 35 %).

## Adding snippets

Add entries to a file in `Data/Snippets/`, or create a new file with this format:

```json
{ "id": "meine", "title": "Meine Snippets", "snippets": [ { "text": "list.Add(x);" } ] }
```

Your own code can also go straight into the app: **Training → Code-Modus**.
