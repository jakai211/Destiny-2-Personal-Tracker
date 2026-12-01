# Destiny 2 Personal Tracker

A personal Windows companion app for Destiny 2: manage your inventory, understand your gear Power, track collections and progress, plan loadouts, and browse weapon and encounter references.

The app currently displays **House of Kell — J5’s Tracker** in its interface. This repository preserves the working **v10 Compact / 0.10.0** baseline, with self-contained project assets and repeatable portable packaging. Version **0.10.1** organizes the source for modification without changing the feature set.

## Run the app

Download the [portable Windows build](https://github.com/jakai211/Destiny-2-Personal-Tracker/releases/latest/download/Destiny-2-Personal-Tracker-win-x64.zip), extract the ZIP, and run `DestinyCompanion.exe`.

Use `DestinyCompanion.exe` from a portable Windows x64 build. Double-click it; no installer, separate .NET runtime, database server, or hosted backend is required. The executable bundles the runtime, reference data and icons, and extracts supporting files into the Windows .NET cache when launched.

This is a Windows WPF application. Portability here means moving the executable between compatible Windows PCs; it does not mean native macOS or Linux support. Your profile is stored separately under `%LOCALAPPDATA%\DestinyCompanion`.

## Build from a fresh checkout

Requirements: Windows x64, the .NET 10 SDK, and internet access for the first NuGet restore.

```powershell
git clone https://github.com/jakai211/Destiny-2-Personal-Tracker.git
cd Destiny-2-Personal-Tracker
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build-portable.ps1
```

The command produces:

- `artifacts\win-x64\DestinyCompanion.exe` — standalone application.
- `artifacts\Destiny-2-Personal-Tracker-win-x64.zip` — the same executable packaged for sharing.

All required images and reference JSON are inside this repository. There is no dependency on the original Codex folders, workbooks, or a sibling assets directory. Build outputs and personal settings are ignored by Git.

For development, run `dotnet run --project src/DestinyCompanion/DestinyCompanion.csproj`. The equivalent publish command is:

```powershell
dotnet publish src/DestinyCompanion/DestinyCompanion.csproj -p:PublishProfile=Portable -o artifacts\win-x64
```

Optional packaged checks:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\build-portable.ps1 -RunChecks
```

These existing checks use an isolated profile, synthetic inventory and mocked gear requests. They also verify bundled data, icons and WPF page construction. They do not change your real equipment or saved sign-in. Reports and screenshots are placed under `artifacts\checks-*`.

## Connect to Bungie

1. Open **Settings → Connection**.
2. Enter your Bungie API key and OAuth client ID. The existing public client ID is prefilled; use your own registered application details when appropriate. No API key or user token is included in this repository.
3. Ensure the redirect URL exactly matches your Bungie application registration. The default is `https://localhost:57463/callback`.
4. Save settings and use **Test API key**. **Load weapon catalog** retrieves the Bungie weapon catalog.
5. Click **Connect Bungie**, approve in your browser, then paste the full callback address into the app and choose **Complete sign-in**. The localhost page itself does not need to load; no local web server or certificate installation is required.
6. Select the correct platform account if more than one is available. Refresh Guardian data and sync collection. Completion and vendor offers have separate refresh controls.

Credentials are encrypted for the current Windows user. Keep callback addresses private. Sessions can expire and require reconnection. Switching accounts clears account snapshots while preserving local drafts.

## Feature guide

The interface has six navigation groups containing 19 pages. Saved information remains a snapshot until refreshed; live account information requires a Bungie connection.

### Dashboard

A quick overview of characters, reported Power and playtime, collection metrics, and shortcuts to other pages. Hunter is the preferred character when available. The dashboard uses the latest loaded account data.

### Arsenal → Inventory

Browse character equipment, carried items, the vault and Postmaster entries with search and filters. Side-by-side character and vault panels show picture cards, with item name, Power and location available in tooltips. Details show reported stats, active and inactive perks, available socket alternatives and definitions where supplied.

Select gear to compare its reported perks with workbook recommendations, or pin owned items for side-by-side stats and socket comparisons. Perk matches are candidates; crafting legality and every cross-socket restriction are not fully modeled.

Transfer, equip and lock controls act through Bungie after freshness checks. Drag-and-drop also transfers items. Character-to-character transfers pass through the vault; moving equipped gear requires a safe replacement on its source character. Full slots and restrictions stop the operation. Partial operations are not rolled back; the app refreshes and reports errors. There is no automatic dismantling or inventory eviction.

### Arsenal → Power

Shows exact averages across the eight gear Power slots, available slot upgrades, and how many total slot points are needed to reach the next whole average. The highest-Power action refreshes inventory and presents an eight-piece set for review, respecting class and exotic limits before equipping.

Gear Power is distinct from Bungie's displayed character Power. This page does not predict account-wide reward drops, seasonal bonuses, Power caps or Fireteam Power. Upgrade thresholds are arithmetic, not a promise that a particular drop exists.

### Arsenal → Loadouts

Create local loadout drafts from selected inventory items, name them, and add build notes or an intended activity. Reopen saved drafts, remove items and refresh item locations. **Review slots & stats** summarizes reported armor stats and flags slot, class and exotic conflicts. Saving a draft does not automatically equip it.

### Arsenal → Armor studio

Finds the combination with the highest total for one selected reported armor stat across five eligible owned armor slots. It respects class and the one-exotic constraint and can turn the result into a loadout draft. It requires complete slot coverage. Multi-stat targets, mods, subclasses, set bonuses and stat caps are not simulated.

### Collection → Weapons

Search and filter the imported weapon recommendations and their suggested perks. General endgame references are the default; speedrun recommendations are opt-in. The library matches weapon names to their newest known versions and labels estimates when release metadata is incomplete.

After syncing, items distinguish **owned**, **collected but not owned**, **not collected** and **unknown**. Collection unlocks and current inventory ownership are separate facts.

### Collection → Missing weapons

Focuses on uncollected weapons with search, filters, source-category tiers and CSV export. Use it to create a shopping list based on the last collection sync. Unknown data is retained as unknown rather than treated as a confirmed missing item.

### Collection → Sources

Groups uncollected weapons by their reported acquisition source, showing recommendation and missing-item context. Inspect exact-item vendor observations and keep manual availability notes with dates and supporting evidence. Source text alone does not establish current availability; the app does not predict future rotations or provide complete prerequisite routes.

### Collection → Vendors

Choose a character and refresh vendor offers. Search by item or vendor, filter to weapons, and inspect reported costs, conditions and refresh information. Local history retains recent snapshots and shows offers added or removed since the preceding refresh. Comparisons use vendor and item identity; price, quantity and purchase-condition changes are not included.

### Library → The Archive

Searchable, illustrated entries for weapons, armor, perks, traits, set bonuses and exotics, with category filters. It includes 1,418 supplied icons and a bundled snapshot of 10,290 public Bungie definitions, plus a definition-refresh control. Workbook analysis and Bungie definitions have separate source labels. Missing or ambiguous icon matches use placeholders, and definition coverage is not exhaustive.

### Library → Reference

Browse 1,579 imported reference entries covering workbook mechanics and analysis. Search and filter entries, read grouped information cards, and follow relevant entries to the styled boss reports. Original values, source rows and assumptions remain accessible.

### Library → Boss intel

Search encounter reports and filter by activity. Reports present health, phase, range and setup metrics alongside mechanics, adds, mods, notes and source DPS values. Variant rows retain distinct labels. This is a reference browser, not a live encounter simulator or a personalized damage prediction.

### Library → Damage reference

Browse 465 imported damage scenarios with their saved results, conditions and multiplier information. Pin scenarios for comparison while retaining their source assumptions. These workbook values are not recalculated for your current Guardian or loadout.

### Progress → Quests

Displays objectives reported for inventory-held quests and bounties. Use refreshed Guardian information to inspect their available progress. It is not a complete quest-route planner.

### Progress → Completion

Refresh and browse triumphs, title/seal records, seals and collectibles. Search, filter by type and completion state, and inspect details. Solo/co-op classifications are based on explicit wording; an unclassified requirement is not automatically soloable.

### Progress → Goals

A deliberately deferred placeholder. Previously saved goals are preserved, but automated goals, prerequisite routing, farming-time estimates and activity planning are not implemented.

### Settings → Appearance

Preview and save interface zoom from 70% to 125%; 85% gives a denser laptop layout. The compact interface uses six main navigation groups, horizontal subtabs, scrolling panels, resizable dividers, purple accents and picture-based inventory cards. Double-click supported rows to open larger, resizable reading windows with selectable text.

### Settings → Connection

Configure the API key, OAuth client ID and callback URL; test the key; load the weapon catalog; connect or disconnect Bungie; choose the platform account; and sync collection. Keys and session tokens are encrypted locally for the signed-in Windows user.

### Settings → Help & data

Open the local data folder, read update and navigation guidance, and export a ZIP containing loadout drafts and availability notes. The backup excludes credentials, API keys and account snapshots. Updates are manual; there is no automatic updater.

## Moving to another PC

1. Copy the portable executable to the other Windows x64 PC and launch it.
2. Enter the connection details and sign in again. Windows-encrypted credentials are tied to the original user/machine and are not a transferable sign-in.
3. On the old PC, use **Help & data → Export drafts & availability backup**.
4. On the new PC, open the local data folder from **Help & data**, then close the app. Back up existing files before copying `loadouts.json` and `availability.json` from the ZIP into that folder.
5. Restart the app and refresh account data.

The executable is portable; the profile intentionally remains in LocalAppData. This avoids putting credentials into a shared application folder or source checkout. Moving or updating the executable on the same PC reuses that Windows user's existing profile.

## Baseline and scope

The owner confirmed that the latest v10 build worked to the previously established standard. This import preserves its application behavior. The earlier release checklist records 70 packaged checks; live gear-changing actions were not part of that automated validation.

The repository's portable build was rebuilt on December 1, 2026 with .NET SDK 10.0.403. All 70 existing isolated packaged checks passed, including bundled assets and all 19 pages. No live account or gear-changing checks were run for this import.

Known unfinished work includes multi-stat optimization, full mod/subclass simulation, complete crafting restrictions and icon coverage, automatic updates, fuller accessibility review, verified acquisition routes, overlays, fireteam comparison and dungeon speedrun planning. See [FEATURE-CHECKLIST.md](docs/FEATURE-CHECKLIST.md) for the detailed historical checklist.

## Project layout

The repository root holds the solution, README and project-wide settings. Application source is grouped by feature under `src/`, with documentation and build scripts kept separate.

```text
Destiny-2-Personal-Tracker/
├── Destiny-2-Personal-Tracker.slnx
├── README.md
├── docs/
│   ├── DEVELOPMENT.md
│   └── FEATURE-CHECKLIST.md
├── scripts/
│   └── build-portable.ps1
└── src/DestinyCompanion/
    ├── DestinyCompanion.csproj
    ├── App.xaml / App.xaml.cs
    ├── Shell/
    ├── Features/
    │   ├── Dashboard/
    │   ├── Inventory/
    │   ├── Power/
    │   ├── Loadouts/
    │   ├── Collection/
    │   ├── Library/
    │   ├── Progress/
    │   └── Settings/
    ├── Services/Bungie/
    ├── Models/
    ├── Storage/
    ├── Validation/
    ├── Properties/
    ├── Assets/
    └── Data/
```

See the [development guide](docs/DEVELOPMENT.md) for setup, a file-by-file starting map, the current partial-class architecture, formatting and validation instructions. Open the root solution in your IDE, or use the command-line steps above. Generated builds and reports go into the ignored `artifacts/` folder.

## Data provenance

`src/DestinyCompanion/Data/provenance.json` records the original workbook names and SHA-256 hashes. `src/DestinyCompanion/Assets/asset-index.json` maps images to their supplied source names and hashes; `src/DestinyCompanion/Assets/conversion-report.json` records conversions. The bundled game definitions are an October 9, 2026 snapshot until refreshed.

The season-watermark mapping comes from [DestinyItemManager/d2-additional-info](https://github.com/DestinyItemManager/d2-additional-info/blob/master/output/watermark-to-season.json), retrieved October 9, 2026. Manifest-order fallback is explicitly an estimate.

Destiny and Bungie names, game data and supplied third-party images retain their respective owners' rights. This is an unofficial personal project, not a Bungie product. No blanket license for third-party assets is implied by this public repository.

