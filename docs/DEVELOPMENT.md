# Working on Destiny 2 Personal Tracker

## Start here

Install the .NET 10 SDK on Windows. Open `Destiny-2-Personal-Tracker.slnx` in an IDE with .NET 10/WPF support, or use the commands below from the repository root.

```powershell
dotnet restore Destiny-2-Personal-Tracker.slnx
dotnet build Destiny-2-Personal-Tracker.slnx
dotnet run --project src/DestinyCompanion/DestinyCompanion.csproj
```

Running the normal app uses your existing local profile. To validate changes without your account, run the isolated checks instead:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/build-portable.ps1 -RunChecks
```

The published app and ZIP appear in `artifacts/`. Reports and screenshots appear in a unique `artifacts/checks-*` directory. A failed check makes the script fail. This is the existing in-app check harness, not a separate `dotnet test` project.

## Source map

All application code is under [`src/DestinyCompanion`](../src/DestinyCompanion). The organization follows the existing implementation and the pages a user sees.

| Folder/file | What to change here |
| --- | --- |
| `App.xaml`, `App.xaml.cs` | WPF application resources, startup and diagnostic command-line modes |
| `Shell/` | Main window, shared theme, six navigation groups and resizable reading layouts |
| `Features/Dashboard/` | Dashboard overview and quick navigation |
| `Features/Inventory/` | Inventory cards, panels, gear comparisons and transfer/equip/lock controls |
| `Features/Power/` | Power screen, eight-slot calculations and best-Power selection |
| `Features/Loadouts/` | Armor optimization, loadout analysis and armor-studio interface |
| `Features/Collection/` | Missing items, acquisition sources, availability evidence and perk comparisons |
| `Features/Library/` | Boss reports, illustrated archive and workbook reference views |
| `Features/Progress/` | Completion, vendors and loadout-draft page wiring |
| `Features/Settings/` | Account selection, appearance preferences, backup and local-data tools |
| `Services/Bungie/` | OAuth/API transport, inventory and completion/vendor requests |
| `Models/` | Weapon/Guardian data, parsing, library matching and the existing goals store |
| `Storage/` | Collection and screen snapshot persistence |
| `Validation/` | Existing isolated checks, fixtures and mock HTTP handler |
| `Assets/` | PNG icons, asset index and conversion records |
| `Data/` | Bundled reference and manifest JSON; preserve provenance when replacing imports |
| `Properties/PublishProfiles/` | Self-contained single-file Windows publishing configuration |

## Where to make common changes

- **Colors and shared controls:** `Shell/Theme.xaml`.
- **Initial window layout, Weapons, Damage reference and Connection pages:** `Shell/MainWindow.xaml` and its code-behind. Some original pages remain here rather than in individual feature files.
- **Top-level navigation:** `Shell/GroupedNavigation.cs`.
- **Gear actions:** `Features/Inventory/InventoryActions.cs` and `InventoryBoard.cs`, with request handling in `Services/Bungie/GuardianApi.cs`.
- **Power rules:** `Features/Power/PowerMath.cs`; regression coverage lives in `Validation/PowerChecks.cs`.
- **Armor planner:** `Features/Loadouts/ArmorPlanner.cs`; the existing general checks cover slot and exotic constraints.
- **Bungie parsing:** `Models/Guardian.cs`, `Services/Bungie/GuardianApi.cs` and `ProgressApi.cs`; fixtures live in `Validation/GuardianChecks.cs`.
- **Local profile path and encryption:** `Settings` in `Services/Bungie/Bungie.cs`.
- **Drafts, vendor history and backups:** `Features/Progress/ProgressView.cs` and `Features/Settings/LocalTools.cs`.
- **Portable distribution:** `scripts/build-portable.ps1` and `Properties/PublishProfiles/Portable.pubxml`.

## How the current code fits together

`App` starts `MainWindow`. The main window loads settings and bundled reference data, then calls the page setup methods and groups their tabs. Most page files extend the same `partial MainWindow` class in the `DestinyCompanion` namespace. Moving files into feature folders does not create separate controllers or view models.

The `Bungie` service is also a partial class. Its files divide transport/OAuth, inventory and progression concerns. Several older files contain related models or helpers alongside their view code; their placement follows the primary feature. In particular, `Models.cs` also contains library matching and the SQLite goals store, and `ProgressView.cs` also builds the loadout and vendor pages. This is a navigation cleanup of the working app, not an MVVM rewrite.

Bundled data and icons are located relative to `AppContext.BaseDirectory`. The portable publish profile extracts all content with the executable so these paths continue to resolve. Keep `Shell/MainWindow.xaml` and `Shell/Theme.xaml` together unless you also update the resource dictionary URI.

## Local state and testing boundaries

Normal runs read/write `%LOCALAPPDATA%\DestinyCompanion`. Sign-in settings use Windows user-scoped encryption. The `--self-test` mode redirects state to an isolated profile and uses mocked gear actions. Avoid using `--api-test` or `--integration-test` for ordinary code validation: those modes use actual connection settings and network requests.

Never commit API keys, callback URLs containing OAuth codes, access tokens, profile databases or personal exports. Public bundled game references and fixture data are separate from account snapshots. The existing `.gitignore` excludes the principal generated and profile files.

## Making a change

1. Create a branch and choose the feature folder from the map above.
2. Keep the current behavior unless your change deliberately updates it. For calculations or parsing, extend the existing fixture checks with the relevant case.
3. Build and run the isolated packaged checks when changing code, XAML, asset paths or publishing settings.
4. Update the user-facing feature guide in `README.md` if behavior changes. Keep unfinished features clearly labeled.
5. Commit source and documentation, leaving generated `bin/`, `obj/` and `artifacts/` out of Git.

`.editorconfig` defines formatting. Apply whitespace formatting with:

```powershell
dotnet format whitespace Destiny-2-Personal-Tracker.slnx --no-restore
```

Builds use the latest available .NET 10 SDK on the machine; no exact SDK patch is pinned. Dependency restore needs NuGet access. A GitHub checkout contains all required source assets and reference JSON.

## Releases

Run the portable build script, optionally with `-RunChecks`, and attach the generated ZIP to a GitHub release. Keep compiled executables out of source control. Credentials remain local and each new PC signs in separately. The older v0.10.0 portable release preserves the pre-organization baseline; v0.10.1 reorganizes and formats the same application for contributors.
