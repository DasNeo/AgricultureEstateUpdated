# Architecture

AgricultureEstate is split into game-independent logic and a thin Bannerlord adapter. The goal is that estate rules can be unit-tested without the game, while everything touching TaleWorlds APIs stays in one project.

```
AgricultureEstate.Domain        pure rules, no dependencies
        ▲
AgricultureEstate.Application   use cases + ports (IEstateStore, IEstateAccount)
        ▲
AgricultureEstate (mod)         Bannerlord adapter: bootstrap, campaign, patches, persistence, UI
```

`AgricultureEstate.Tests/ArchitectureTests.cs` enforces that Domain and Application never reference the game, MCM, or Harmony.

## Domain (`AgricultureEstate.Domain`)

| File | Responsibility |
| --- | --- |
| `EstateState.cs` | Plain snapshot of one estate: plots, prisoners, patrol level, storage, project queue/progress. |
| `EstateEconomy.cs` | Rent/production formulas. |
| `EstatePlotAvailability.cs` | Reconciles available plots when the MCM plot settings change, without removing owned land. |
| `EstateProjects.cs` | Project definitions (Land Clearance, Expand Storehouse, Increase Patrols) and their effects. |
| `EstateLedger.cs` | Estate ledger rules: per-estate `LedgerEntry` figures, totals, bar ratios, days left and column sorting. |

## Application (`AgricultureEstate.Application`)

`EstateManagement` is the command surface the UI calls: `BuyPlot`, `SellPlot`, `StartProject`, `CancelProject`, `AdvanceProject`, `QueueLimit`. It loads an `EstateState` from `IEstateStore`, mutates it with Domain rules, charges/credits through `IEstateAccount`, and returns an `EstateCommandResult`. Prices arrive as an `EstatePrices` value so configuration stays outside.

## Mod project (`AgricultureEstate`)

Folders are organizational only; most types live in the flat `AgricultureEstate` namespace.

### Bootstrap
- `SubModule` — entry point named in `_Module/SubModule.xml`. Applies attribute Harmony patches on load, adds `AgricultureEstateBehavior` for campaign games, and manually (re)applies the clan-finance postfix after game init.
- Bannerlord Coop (optional, no reference): estates are host-only. `CoopSession.IsGuest` (`Infrastructure/CoopSession.cs`) detects a joined Coop session by reflection, and `SubModule` then skips `AgricultureEstateBehavior`, so guests get no menu, simulation or saving. The clan-finance postfix needs no Coop handling: Coop's prefix skips the vanilla method, but Harmony still runs our postfix. Design for full multiplayer: [docs/ideas/coop/coop-multiplayer.md](ideas/coop/coop-multiplayer.md).
- `EstateComposition` — builds an `EstateManagement` for an `OwnerEstate`, wiring `OwnerEstateStore`, `BannerlordEstateAccount`, and prices from `EstateConfiguration`.

### Campaign
- `AgricultureEstateBehavior` — owns the static `Estates` dictionary (`Settlement → VillageEstate`, each holding its owners' `OwnerEstate`s) with lookups by owner ID (`LocalOwnerId` is always `EstateOwners.Host` for now), registers campaign events, adds the village **Land Management** menu option, passes village entries to `EstatePrisonerTransfer`, redraws village map icons when **Estate village growth** is toggled, and persists state via `SyncData` (key `"_estates_v2"`, dropping entries whose village has no owner; saving skips untouched estates and owners, loading runs `VillageEstate.RepairAfterLoad`; a save without `"_estates_v2"` is converted once from the old `"_village_land"` key with all land as the host's). Every hour it applies plot-availability setting changes to all estates.
- `Infrastructure/Campaign/EstateSimulation` — daily tick: prisoner decline, income collection, revolts/escapes, removing land in hostile territory (`DestroyPlotsOnWar`); hourly tick: project progress and production.
- `EstateIncome` — rent calculation used by the simulation, the ledger, and the clan finance patch.
- `EstatePrisonerTransfer` — which prisoners may work an estate and how they move in: free hand-off from clan lords entering the village, purchases from other lords there and in `SellPrisonersPatch`. Unit-tested via `PrisonerSaleGameDoubles`.
- `PerkDescriptionRegistrar` — appends estate effects to vanilla perk descriptions.

### Infrastructure adapters
- `Persistence/VillageEstate` — a village's saved estate state shared by all owners: plots for sale, applied plot settings, patrol level, and its `OwnerEstate`s (Bannerlord save system; see save rules in `CLAUDE.md`).
- `Persistence/OwnerEstate` — one owner's saved estate in a village: owned plots, `TroopRoster` prisoners and `ItemRoster` stockpile (which the Domain only sees as counts), storage, projects, toggles and income.
- `Persistence/VillageLand` — the old save format, only loaded and converted (`ToVillageEstate`).
- `Persistence/OwnerEstateStore` — `IEstateStore` mapping an `OwnerEstate` and its village's shared state ⇄ `EstateState`.
- `Persistence/SaveDefiner` — registers saveable types (base ID `1436500002`).
- `BannerlordEstateAccount` — `IEstateAccount` over the main hero's gold.
- `Configuration/Settings` (MCM `AttributeGlobalSettings`) and `EstateConfiguration` (static read-through accessor with defaults when MCM isn't loaded).

### Harmony patches (`Infrastructure/Patches`)
| Patch | Target | Purpose |
| --- | --- | --- |
| `ClanFiancePatch` (manual) | `DefaultClanFinanceModel.CalculateClanIncomeInternal` postfix | Adds estate rent and production sales lines to clan income. |
| `SellPrisonersPatch` | `SellPrisonersAction.ApplyForAllPrisoners` / `ApplyForSelectedPrisoners` prefix | Lets estates with **Buy Slaves** buy eligible prisoners when a lord sells them at the bound town/castle. Unit-tested via `PrisonerSaleGameDoubles`. |
| `HearthLevelPatch` | `Village.GetHearthLevel` prefix | Extends hearth levels above 1000 hearths (estates can raise hearths, e.g. Foreman perk). |
| `PartyNamePlatePatch` | `SettlementNameplateVM.RefreshBindValues` postfix | Adds a production icon to the nameplate of villages where the player owns land. |
| `HearthChangePatch`, `HearthChange2Patch` | — | Currently disabled (attributes commented out). |

Patch targets are private/internal TaleWorlds members referenced by string; they are the most likely thing to break on a game update.

### Presentation
- `EstateScreenController` — creates/destroys Gauntlet layers (removed from the screen they were added to, view models finalized on close; errors go to `EstateLog`) for Land Management (`LandManagementVM` + `GUI/Prefabs/LandManagement.xml`) and the estate ledger (`EstateListVM`/`EstateEntryVM` + `EstateList.xml`/`EstateTuple.xml`, with the `AgricultureEstate.LedgerHeader`/`LedgerTotal` sub-prefabs and brushes in `GUI/Brushes/AgricultureEstate.xml`). The ledger reads each estate into an `EstateLedger` entry; sorting and totals happen there.
- `LandManagementVM` — the largest class; binds UI to `EstateManagement` commands and `OwnerEstate` data (prisoner transfer, stockpile, toggles, tooltips). After an action it raises property changes for every `[DataSourceProperty]` (`RefreshAll`) instead of rebuilding the screen. Command and hint names (`ExecuteBuyPlot`, `ExecuteBeginOutputHint`, …) are bound in `LandManagement.xml`; rename both together.
- `Localization` — helper that fills `TextObject` variables (including the `GOLD_ICON` image tag).

### Module assets (`_Module/`)
Copied verbatim into the release ZIP: `SubModule.xml`, `settings.xml`, `GUI/` prefabs, brushes and sprite data, `ModuleData/Languages/` strings (English + JP), and the sprite `RuntimeDataCache`. See `docs/BUILDING.md` for sprite rules.

## Data flow example: buying a plot
1. Player opens **Land Management** in a village → `AgricultureEstateBehavior.FindOrPreviewEstate` returns the player's estate there, or an unregistered empty one that `Register` adds once the player changes it.
2. `LandManagementVM` calls `EstateComposition.CreateManagement(land).BuyPlot(undeveloped)`.
3. `EstateManagement` loads `EstateState`, checks availability and gold, spends via `BannerlordEstateAccount`, saves back through `OwnerEstateStore`.
4. The VM registers the estate and refreshes bindings from the `OwnerEstate`; the change is persisted on the next game save via `SyncData`.
