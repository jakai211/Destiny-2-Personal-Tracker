# Destiny Companion — feature checklist

Updated October 15, 2026. Current release: **WindowsApp-v10-Compact (0.10.0)**. This is a working preview, not a claim of full completion. The scope has expanded since the earlier 80% estimate.

## Windows app and connection
- [x] Self-contained C# / WPF Windows application with local storage and no hosted backend.
- [x] Public Bungie OAuth, manual browser callback and encrypted local credentials.
- [x] Explicit platform-account selection with cross-save handling.
- [x] Account snapshot clearing when changing accounts; local drafts preserved.
- [x] Help, manual update guidance and credential-free draft/availability backup.
- [ ] Automatic updater and fuller accessibility review.

## Visual interface
- [x] Dark charcoal/navy surfaces with purple-magenta accents.
- [x] Translucent gradient buttons with luminous edges, hover, press and keyboard-focus states.
- [x] Abstract orbital dashboard graphics, collection metrics and quick navigation.
- [x] Inventory picture cards and neatly grouped perk definitions with icons.
- [x] All 1,418 supplied PNGs packaged for offline use; original asset ZIP unchanged.
- [x] Unique exact or punctuation-normalized icon matching; placeholders for ambiguous or missing matches.
- [x] Resizable panels, wrapping rows, scrolling navigation and full-size reading windows.
- [x] Inventory action controls placed before long perk descriptions.
- [x] Indexed icon lookup to avoid repeated scans of the asset library.

## Weapon and reference library
- [x] Read-only imports: 1,088 recommendations, 465 damage scenarios and 1,579 reference entries.
- [x] The Archive: searchable weapon, armor, perk, trait, set-bonus and exotic reference entries with category filters and icons.
- [x] 10,290 bundled public Bungie definitions with initial socket effects, plus a refresh button.
- [x] Exotic item and initial perk definitions, where supplied by the manifest.
- [x] Separate source labels for workbook analysis and Bungie definitions.
- [x] General endgame default; speedrun references opt-in.
- [x] Newest-name weapon matching, with estimates labeled when release metadata is incomplete.
- [ ] Complete definition/icon coverage and every armor/set-effect link.

## Boss and damage information
- [x] Boss intel tab with activity/search filters and distinct workbook-row labels for variants.
- [x] Designed encounter headers; health, phase, range and setup metric cards.
- [x] Grouped mechanics, notes, adds, mods and source DPS values.
- [x] Original values and source rows remain available in full.
- [x] Damage scenarios presented as result, condition and multiplier cards.
- [x] Pin and compare saved scenario values, with assumptions retained.
- [x] Other workbook reference entries use grouped information cards and link to styled boss reports.
- [ ] Live encounter simulation or personalized damage predictions. Source values remain reference data.

## Inventory and builds
- [x] Dashboard character power/playtime; Hunter preferred.
- [x] Vault, character equipment, Postmaster distinction, inventory search and filters.
- [x] Reported item stats, inserted/inactive perks and icon-based definitions.
- [x] Read per-item alternate socket choices and their insertion status.
- [x] Compare source-recommended perk candidates across distinct reported sockets.
- [x] Pin owned items to compare reported stats and socket plugs.
- [x] Transfer, equip and lock controls with freshness checks; no live gear mutations performed during testing.
- [x] Saved loadout drafts, item-location refresh and slot/class/exotic conflict checks.
- [x] Armor studio: maximize one reported armor stat across five owned slots with class and one-exotic constraints, then create a draft.
- [ ] Shared plug-set/crafting validation and complete cross-socket restrictions.
- [ ] Multi-stat optimization and full mod/subclass/set-bonus simulation.
- [ ] User-driven live validation of gear-changing controls.

## Collection and acquisition
- [x] Owned / collected-but-not-owned / not-collected / unknown states and saved sync timestamps.
- [x] Dedicated missing-weapons screen with filters, source-category tiers and CSV export.
- [x] Acquisition source browser: group uncollected weapons by reported source and inspect exact-item vendor evidence.
- [x] Manual evidence-backed availability notes with dates.
- [x] Vendors: character-specific offers, search, weapon filter, costs and refresh information.
- [x] Local vendor history with added/removed offer comparisons.
- [x] Inventory-held quest/bounty objectives, collectibles, triumphs and seals.
- [x] Solo/co-op/unclassified filters based on explicit wording.
- [ ] Comprehensive verified obtainability, curated routes, prerequisites and future rotations. Unknown remains explicit.

## Optional / deferred by request
- [ ] Goal automation, prerequisite routing, activity grouping and farming-time estimates.
- [ ] Goals remain a placeholder; previous saved goals are preserved.
- [ ] Overlay, fireteam comparison and dungeon speedrun planning.

## Validation limits
Automated checks use an isolated profile and never alter saved credentials or gear. Earlier read-only live checks succeeded; the latest live attempt could not decrypt the saved Windows sign-in inside the restricted testing environment. This does not establish that the user's desktop login failed. See Validation.txt in the release folder for the packaged test results.

## Compact release additions
- [x] House of Kell branding with J5’s Tracker subtitle.
- [x] Compact laptop layout and smaller inventory tiles with name, Power and location tooltips.
- [x] Six main navigation groups with horizontal subtabs for all 19 pages.
- [x] Settings / Appearance: preview and save interface zoom from 70% to 125%.
- [x] Side-by-side character and vault inventory, drag-and-drop transfers and reviewed highest-Power equip.
- [x] Power tab with eight-slot averages and upgrade thresholds.
- [x] Single portable EXE with bundled icons and runtime.
- [x] 70 packaged checks passed; live gear changes not performed during testing.
