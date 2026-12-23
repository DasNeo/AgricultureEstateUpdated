# Architecture

AgricultureEstate is split into game-independent logic and a thin Bannerlord adapter. The goal is that estate rules can be unit-tested without the game, while everything touching TaleWorlds APIs stays in one project.

```
AgricultureEstate.Domain        pure rules, no dependencies
        ▲
AgricultureEstate.Application   use cases + ports (IEstateStore, IEstateAccount)
        ▲
AgricultureEstate (mod)         Bannerlord adapter: bootstrap, campaign, patches, persistence, UI
        ▲
AgricultureEstate.Coop          optional Bannerlord Coop adapter, loaded only when Coop is
```

`AgricultureEstate.Tests/ArchitectureTests.cs` enforces that Domain and Application never reference the game, MCM, Harmony, or Coop.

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

`Multiplayer/` holds the Coop protocol, game-independent and unit-tested: `EstateRequest` (what a guest asks the host), `EstateUpdate` (the host's answer: the guest's estates, the shared state of their villages, the result and notices) and `EstateMessageCodec`, which encodes both with a format version and rejects malformed or oversized input.

## Mod project (`AgricultureEstate`)

Folders are organizational only; most types live in the flat `AgricultureEstate` namespace.

### Bootstrap
- `SubModule` — entry point named in `_Module/SubModule.xml`. Applies attribute Harmony patches on load, adds `AgricultureEstateBehavior` for campaign games, and manually (re)applies the clan-finance postfix after game init.
- Bannerlord Coop (optional; `AgricultureEstate.dll` has no Coop reference): see [Bannerlord Coop](#bannerlord-coop) below. `SubModule.OnGameStart` calls `CoopIntegration.OnGameStart` before adding the behavior.
- `EstateComposition` — builds an `EstateManagement` for an `OwnerEstate`, wiring `OwnerEstateStore`, `BannerlordEstateAccount`, and prices from `EstateConfiguration`.

### Campaign
- `AgricultureEstateBehavior` — owns the static `Estates` dictionary (`Settlement → VillageEstate`, each holding its owners' `OwnerEstate`s) with lookups by owner ID (`LocalOwnerId`, `OwnedBy`, `EstatesIn`), registers campaign events, adds the village **Land Management** menu option, passes village entries to `EstatePrisonerTransfer`, redraws village map icons when **Estate village growth** is toggled, and persists state via `SyncData` (key `"_estates_v2"`, dropping entries whose village has no owner; saving skips untouched estates and owners, loading runs `VillageEstate.RepairAfterLoad`; a save without `"_estates_v2"` is converted once from the old `"_village_land"` key with all land as the host's). Every hour it applies plot-availability setting changes to all estates.
- `Infrastructure/Campaign/EstateSimulation` — daily tick: prisoner decline, income collection, revolts/escapes, removing land in hostile territory (`DestroyPlotsOnWar`); hourly tick: project progress and production. Runs for every owner, with that owner's hero for perks, gold, party and faction (`EstatePlayers`); messages go to the owner through `EstateNotices`.
- `EstateIncome` — rent calculation used by the simulation, the ledger, and the clan finance patch.
- `EstatePrisonerTransfer` — which prisoners may work an estate and how they move in: free hand-off from clan lords entering the village, purchases from other lords there and in `SellPrisonersPatch`. Unit-tested via `PrisonerSaleGameDoubles`.
- `PerkDescriptionRegistrar` — appends estate effects to vanilla perk descriptions.

### Infrastructure adapters
- `Persistence/VillageEstate` — a village's saved estate state shared by all owners: plots for sale, applied plot settings, patrol level, and its `OwnerEstate`s (Bannerlord save system; see save rules in `CLAUDE.md`).
- `Persistence/OwnerEstate` — one owner's saved estate in a village: owned plots, `TroopRoster` prisoners and `ItemRoster` stockpile (which the Domain only sees as counts), storage, projects, toggles and income.
- `Persistence/VillageLand` — the old save format, only loaded and converted (`ToVillageEstate`).
- `Persistence/OwnerEstateStore` — `IEstateStore` mapping an `OwnerEstate` and its village's shared state ⇄ `EstateState`.
- `Persistence/SaveDefiner` — registers saveable types (base ID `1436500002`).
- `BannerlordEstateAccount` — `IEstateAccount` over the estate owner's hero's gold.
- `Configuration/EstateConfiguration`: static read-through accessor for the settings (`IEstateSettings`), from MCM, or from the mod folder's `settings.xml` (`FileEstateSettings`) when MCM isn't loaded, with `DefaultEstateSettings` as the fallback. The MCM page itself, `Settings`, is in the optional `AgricultureEstate.Settings.dll`, which `McmIntegration` loads in `OnSubModuleLoad` if MCM is loaded. MCM finds it when it scans the loaded assemblies before the main menu. `OptionalAssembly` loads both optional adapters.

### Harmony patches (`Infrastructure/Patches`)
| Patch | Target | Purpose |
| --- | --- | --- |
| `ClanFiancePatch` (manual) | `DefaultClanFinanceModel.CalculateClanIncomeInternal` postfix | Adds estate rent and production sales lines to the income of each owner's current clan. |
| `SellPrisonersPatch` | `SellPrisonersAction.ApplyForAllPrisoners` / `ApplyForSelectedPrisoners` prefix | Lets estates with **Buy Slaves** buy eligible prisoners when a lord sells them at the bound town/castle, each owner paying with their own gold. Skipped on Coop guests and for players' parties. Unit-tested via `PrisonerSaleGameDoubles`. |
| `HearthLevelPatch` | `Village.GetHearthLevel` prefix | Extends hearth levels above 1000 hearths (estates can raise hearths, e.g. Foreman perk). |
| `PartyNamePlatePatch` | `SettlementNameplateVM.RefreshBindValues` postfix | Adds a production icon to the nameplate of villages where the player owns land. |
| `HearthChangePatch`, `HearthChange2Patch` | — | Currently disabled (attributes commented out). |

Patch targets are private/internal TaleWorlds members referenced by string; they are the most likely thing to break on a game update.

### Presentation
- `EstateScreenController` — creates/destroys Gauntlet layers (removed from the screen they were added to, view models finalized on close; errors go to `EstateLog`) for Land Management (`LandManagementVM` + `GUI/Prefabs/LandManagement.xml`) and the estate ledger (`EstateListVM`/`EstateEntryVM` + `EstateList.xml`/`EstateTuple.xml`, with the `AgricultureEstate.LedgerHeader`/`LedgerTotal` sub-prefabs and brushes in `GUI/Brushes/AgricultureEstate.xml`). The ledger reads each estate into an `EstateLedger` entry; sorting and totals happen there.
- `LandManagementVM` — the largest class; binds UI to `OwnerEstate` data and turns every action into an `EstateRequest`: run at once by `EstateActions` in single player and on the Coop host, sent to the host on a Coop guest. After an action (or, on a guest, the host's answer) it raises property changes for every `[DataSourceProperty]` (`RefreshAll`) instead of rebuilding the screen. Command and hint names (`ExecuteBuyPlot`, `ExecuteBeginOutputHint`, …) are bound in `LandManagement.xml`; rename both together.
- `Localization` — helper that fills `TextObject` variables (including the `GOLD_ICON` image tag).

### Bannerlord Coop
Design and decisions: [docs/ideas/coop/coop-multiplayer.md](ideas/coop/coop-multiplayer.md). The host owns every estate and runs every change; guests ask.

- **Owners.** An owner ID is `EstateOwners.Host` (`"host"`, the main hero) or a Coop guest's controller ID. In a Coop session every human player is a guest, including the one who hosts; nobody plays the main hero, and Coop removes the main party. `EstatePlayers` maps an owner ID to the hero playing it now (`HeroOf`, `ClanOf`, `PartyOf`), and knows the local player's ID (`LocalOwnerId`; null for a guest Coop has no ID for, which disables Land Management).
- **Adapter.** `ICoopBridge` (strings, bytes and `Hero` only) is implemented by `AgricultureEstate.Coop.dll`'s `CoopBridge` against Coop's `Common`/`GameInterface`. `CoopIntegration` loads it by reflection from the module's bin folder the first time Coop is seen, with an `AssemblyResolve` hook for Coop's DLLs (`OptionalAssembly`); if loading fails, guests get no estates and the host is unaffected. The adapter carries two protobuf messages (`AgricultureEstateRequest`, `AgricultureEstateUpdate`) whose payload is `EstateMessageCodec` bytes, identifies a request's sender from its `NetPeer` through Coop's `IPlayerManager`, and hands messages to the game thread (`GameThread.RunSafe`). Coop holds message subscribers weakly, so `EstateNetwork.Receiver` and the bridge are kept in static fields.
- **Host.** `EstateNetwork.HandleRequest` runs a guest's request through `EstateActions` (the same code the host's own screen uses) with the guest's hero and party, then answers with an `EstateUpdate`. The simulation, prisoner hand-offs and sale patches run on the host for every owner; `EstateNotices` sends a guest's news to them. Connected guests get their estates after each daily tick.
- **Guest.** `AgricultureEstateBehavior` holds the host's copies of the guest's estates and shared village data. The host sends shared changes to owners and guests watching the village. `EstateNetwork.GuestEstatesChanged` refreshes Land Management and the ledger. Plot and project requests carry the price shown by the host. Stockpile requests can withdraw selected stacks or the whole stockpile.
- **Prisoner screen.** In Coop, the estate screen edits detached rosters. `EstatePartyScreenPatch` handles Done before Coop's ordinary party-screen prefix, so one estate command applies both roster changes. `EstatePrisonerEdit` checks the original estate roster, the party's current prisoners and both capacities before applying the transfer.

### Module assets (`_Module/`)
Copied verbatim into the release ZIP: `SubModule.xml`, `settings.xml`, `GUI/` prefabs, brushes and sprite data, `ModuleData/Languages/` strings (English + JP), and the sprite `RuntimeDataCache`. See `docs/BUILDING.md` for sprite rules.

## Data flow example: buying a plot
1. Player opens **Land Management** in a village → `AgricultureEstateBehavior.FindOrPreviewEstate` returns the player's estate there, or an unregistered empty one that `Register` adds once the player changes it.
2. `LandManagementVM` sends an `EstateRequest` (`BuyPlot`). In single player and on the Coop host, `EstateActions.Execute` runs it at once; on a Coop guest it goes to the host, which runs the same code for the guest (`EstateNetwork`).
3. `EstateActions` checks a guest's quote against the host's prices, then calls `EstateManagement.BuyPlot` with those prices. `EstateManagement` loads `EstateState`, checks availability and gold, spends via `BannerlordEstateAccount` (the owner's hero), saves back through `OwnerEstateStore`, and the estate is registered.
4. The VM refreshes bindings from the `OwnerEstate` (a guest: when the host's `EstateUpdate` arrives); the host persists the change on its next save via `SyncData`.
