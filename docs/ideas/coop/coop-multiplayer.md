# Estates in Bannerlord Coop

Status: collaborative draft, started 2026-12-10. **Confirmed** marks decisions agreed with the maintainer; **Proposed** marks suggestions awaiting agreement. This document does not authorize implementation.

## Summary

AgricultureEstate runs alongside the Bannerlord Coop mod (module `Coop`), but only the host's estates work properly. Coop syncs the game's own data, not AE's. When a client buys plots, only the client's copy of AE's data changes: the host sees the gold leave, but not what it bought, and the purchase is lost when the client reconnects.

The goal is for every player in a Coop session to own and run their own estates, saved in the host's campaign.

## Current state

**Implemented on `feature/coop-integration` (issue #40), not yet tested in-game:** every player owns and runs their own estates as designed below. The host owns all estate data and runs every change; guests send requests through an optional adapter, `AgricultureEstate.Coop.dll`, built against Coop v0.1.9. See "Implementation" below. The rest of this section describes the host-only state from PR #37 that it replaces.

**Confirmed** (PR #37, superseded by the above):

- Coop is an optional dependency. AE has no reference to Coop and ships none of its DLLs.
- The host is paid estate income without any Coop-specific patch: Coop's prefix skips `DefaultClanFinanceModel.CalculateClanIncomeInternal`, but Harmony still runs AE's postfix on it (checked with Harmony 2.3.5). An earlier version of PR #37 retargeted the postfix to `DefaultClanFinanceModelInterface.CalculateClanIncomeInternal`, as the `1.4.7.3 COOP` Nexus build did; that was dropped because it was unnecessary and lost income in single player with Coop enabled (Coop only redirects during a session).
- Estates are host-only. On a guest (Coop session active, `Common.ModInformation.IsServer` false), AE doesn't add its campaign behavior: no Land Management menu, no simulation, no saving.

Guest detection checked against Coop v0.1.9's DLLs outside the game; not yet tested in-game.

## What Coop syncs

From Coop v0.1.9's `GameInterface.dll` patches:

| AE touches | Synced by Coop? |
| --- | --- |
| Gold (`GiveGoldAction`) | Host only: on a guest, `Actions.Patches.GiveGoldActionPatches` skips it (`return ModInformation.IsServer`); nothing is forwarded |
| Prisoner sales (`SellPrisonersAction`) | Host only: skipped on a guest (`return ModInformation.IsServer`), not forwarded |
| Party prisoner and troop rosters | Host changes are broadcast. A guest change applies locally only and Coop logs an error, so it desyncs |
| Item rosters (estate goods, party inventory) | Same as troop rosters: host broadcasts, guest changes stay local |
| Village hearth | Auto-synced (`Settlements/VillageSync.cs`): host writes are broadcast; a guest write applies locally only and is logged as an error |
| Clan income | Computed on the server; per-member gold through `IClanFinance` |
| AE's estate data (`VillageLand`) | No |
| AE's daily and hourly ticks | Run on every machine |

## Coop players and clans

From Coop v0.1.9's `GameInterface.dll` and `Coop.Core.dll` (decompiled, not tested in-game):

- **Player clans survive their hero's death.** `KillCharacterActionPatches` skips `DestroyClanAction` for player clans (`Clan.IsPlayerClan()`, which checks Coop's `PlayerManager`). It asks the player to choose an heir from the same clan (`PlayerHeirSelectionRequested`, `HeirSelectionHandler`).
- **A player can join another clan** (`ClanJoinRules`), through a party interaction or marriage (`PlayerMarriageRules`). Only a player who is the sole player in their clan can join, and only the clan leader can be asked. Joining moves the clan's lords and companions to the target clan. Workshops, caravans and alleys go to the target clan's leader. So two or more players can share one clan.
- **A player can leave a clan** (`ClanLeaveRules`) if they aren't its leader. They return to their original clan and become its leader.
- **Coop identifies a player by a controller ID** (`Player.ControllerId`). For a guest it's their platform user ID (`ControllerIdProvider.SetControllerAsPlatformId`, `PlatformServices.UserId`). For the host it's always `"Server"` (`CoopServer.ServerControllerId`); the host's platform ID isn't used. `PlayerManager` maps each controller ID to the player's current hero, party and clan. After an heir takes over, Coop replaces the `Player` but keeps the controller ID.
- **A returning guest is matched only by controller ID** (`ResolveCharacterState`): Coop gives back their hero, clan and party, or creates a new character if the ID is unknown. Joining from another account or platform means a new character. Coop's Steam ban list uses the same ID.
- **Player registrations are saved by the host** in a `.json` file beside the campaign save (`CoopSaveManager`).
- **The host role can't be handed over.** The host plays the campaign's main hero, and the campaign and the `.json` stay on the host's machine. Coop's `CoopSessionMigrator` only moves a dead player's data to their heir. Another player can only host after being sent both files by hand, and then plays the original host's character. That's an edge case, not something to design around: the `"host"` owner's estates stay with the main hero either way.

## Problems

1. **No owner.** `VillageLand` doesn't record who owns it; all code assumes `Hero.MainHero`, which is a different hero on each machine.
2. **One estate per village.** Estates are saved as `Dictionary<Settlement, VillageLand>` under `"_village_land"`, which must not change. Two players can't own land in the same village.
3. **Host doesn't see client actions.** Buying, selling, projects and prisoner transfers run only on the acting player's machine.
4. **Simulation runs everywhere.** Each machine ticks its own estates, and the resulting gold and roster changes go through Coop's sync. That can double-apply or be rejected.
5. **Client income isn't paid.** Daily gold is applied with `GiveGoldAction`, which only runs on the host, and there the income postfix only pays the host's clan. (`CalculateClanGoldChange` is gated by `IClanFinance.CanChangeGold`, which checks disconnects, settlements and battles, not host vs. guest.)
6. **Guest purchases are free.** AE charges with `GiveGoldAction` (plots, projects, prisoner purchases), which is skipped on a guest. The guest gets the plots locally without paying.

## Proposed design

**Proposed:** the host owns all estate data and runs the simulation; clients send requests and display what the host tells them.

1. **Saved owner.** Each estate records its owner.
   - **Confirmed 2026-12-10:** the owner is a player ID, saved as a string.
     - **Host:** `"host"` in the host's save, for single player and for the Coop host alike. Coop's host ID, `"Server"`, maps to it, so a single-player save carries over unchanged when hosted in Coop, and back. These estates belong to the campaign's main hero, whoever plays it.
     - **Guest:** their Coop controller ID, which is their platform user ID (the Steam ID on Steam).
     - **Income:** paid to the owner's current clan. For the host that's `Clan.PlayerClan`; for a guest it's looked up through Coop's `PlayerManager` (`Player.ClanId`). War seizure checks the faction of that clan.
     - **Clan changes:** a player who joins or leaves a clan keeps their estates, so estates never merge.
     - **No ID:** if Coop has no ID for a guest (it logs an error and leaves it null when the platform gives none), AE refuses estate actions for that player instead of saving land without an owner.
   - Superseded (confirmed and replaced 2026-12-10): the owner is a `Clan`. Replaced because Coop lets players join and leave each other's clans, so a clan owner would need estates merged on join and lost on leave. A hero owner was rejected before that, because heroes die.
   - **Confirmed 2026-12-10:** Increase Patrols is shared by the village. The patrol level belongs to the village, and every owner there benefits. Everything else stays with each owner: owned plots, prisoners, stockpile, storage, Land Clearance and Expand Storehouse, the project queue, sell-to-market, auto-buy, income.
   - **Confirmed 2026-12-10 (replaces Option A), implemented on `feature/estate-owners`:** new saved types. `VillageEstate` (class ID 2) holds the village's shared state: plots for sale, the applied plot settings, the patrol level. `OwnerEstate` (class ID 3) holds one owner's part, keyed by the owner's player ID. They are saved under the container key `"_estates_v2"`. On load, `"_estates_v2"` is used if present. Otherwise `"_village_land"` is converted once, with `"host"` as owner. The old `VillageLand` type and its key stay registered, so old saves keep loading. The old key is not written: a save made with this version shows no estates in an older AE version (open question 11).
   - Superseded Option A (confirmed earlier on 2026-12-10, reopened the same day): per-owner records inside `VillageLand` in field 20, with fields 1–19 as the host's estate. Reopened because it keeps village and owner data mixed in one saved type.
   - Option B (not chosen): a second container under a new save key for estates owned by other players; `"_village_land"` stays the host's.
2. **Client requests.** Buy, sell, start project, transfer prisoners and change settings are sent to the host as messages. The host validates and applies them, then broadcasts the result.
3. **Host-only simulation.** Daily and hourly ticks run only on the host, for every owner. Clients skip them.
4. **Estate data for clients.** A client receives its estates (or all estates) on join and an update after each change.
5. **Income per owner.** The income postfix pays each owner's current clan, not only `Hero.MainHero.Clan`.
6. **Single player unchanged.** Without Coop, AE behaves exactly as today: every estate belongs to `"host"` (the main hero) and no messages are sent.

## Alternative: local estates per player

Each client keeps its own estates in a local file, outside the campaign save, and pays itself with `GiveGoldAction`. That payment can't work: Coop skips `GiveGoldAction` on guests. **Proposed:** reject it, also because the host never knows who owns what, plot counts differ per player, and client hearth changes would desync. Kept here for reference.

## Implementation (issue #40)

Built on `feature/coop-integration`; compiles and unit-tests pass, nothing is tested in-game yet. Architecture details: [docs/ARCHITECTURE.md](../../ARCHITECTURE.md#bannerlord-coop).

- **Adapter.** `AgricultureEstate.Coop.dll` (optional, shipped beside the mod) implements `ICoopBridge` against Coop v0.1.9. `AgricultureEstate.dll` loads it by reflection only when Coop's `GameInterface` is loaded, so it keeps no Coop reference. The build downloads the pinned Coop release (SHA-256 checked) for compile-time references; CI needs no extra step.
- **Messages.** Two protobuf messages carry bytes encoded by `EstateMessageCodec` (Application layer, versioned, unit-tested): `EstateRequest` (guest → host) and `EstateUpdate` (host → guest: all the guest's estates, the shared state of their villages and of the village asked about, the result, and notices).
- **Found 2026-12-10:** a received network message does reach `IMessageBroker` subscribers. Coop's `MessagePacketHandler` publishes it to `MessageBroker.Instance` (the container's `IMessageBroker`) with the sending `NetPeer` as source, from the network poll, so handlers move to the game thread with `GameThread.RunSafe`. The broker holds subscribers through weak references and drops static-method subscribers, so the handlers are instance methods of an object AE keeps alive.
- **Sender.** The host takes a request's owner from the connection (`IPlayerManager.TryGetCurrentController(peer)`), never from the request. A guest's hero is resolved through Coop's object manager (`Player.HeroId` is Coop's object ID, not necessarily the hero's `StringId`).
- **Local owner ID.** `"host"` in single player and on the host; on a guest, `IControllerIdProvider.ControllerId`. A guest without an ID (or when the adapter failed to load) sees Land Management greyed out with a tooltip.
- **Host.** Ticks, prisoner hand-offs and sale patches run on the host only, for every owner, with the owner's hero for perks, skills, gold, party (prices, Trade experience) and faction (war seizure). Income goes to each owner's current clan (`hero.Clan`, which follows clan joins and leaves). Lords of an owner's clan hand prisoners to that owner's estate; players' own parties never hand over or sell automatically. Simulation messages for a guest are sent to them (`EstateNotices`), not shown on the host. Connected guests get their estates after each daily tick.
- **Guest.** No ticks, saving or loading of estates. Land Management and the ledger refresh on host updates, including shared village changes while Land Management is open. The Coop prisoner screen commits through one estate request, and the host refuses the edit if the estate changed. Guests select the stacks they want to withdraw from the stockpile. Shift-click takes everything.
- **Prices and settings** use the host's MCM configuration for transactions. Guest price displays and quotes come from the host, which refuses quotes that have changed.
- **Persistence:** no saved-type changes. The guest's copies keep the other owners' plot and patrol counts in unsaved fields of `VillageEstate`.
- **Limits, by design for now:** a guest's notices are lost while they are disconnected.

## Implementation notes

- Coop's messaging is in `GameInterface` / `Common` (message broker, `ContainerProvider`). Using it means either a compile-time reference to Coop assemblies in a separate optional adapter assembly, or reflection. **Decided 2026-12-10 (issue #40):** a separate optional adapter assembly, `AgricultureEstate.Coop.dll`.
- Domain and Application stay game-independent: ownership becomes part of `EstateState`; Coop messaging lives in the game project (or a Coop adapter).
- New `SaveableProperty` IDs start at 20. Any persistence change is called out in its PR.

## Open questions

1. ~~Option A or B for saving the owner?~~ **Confirmed 2026-12-10:** Option A.
2. Compile-time Coop adapter assembly, or reflection only? **Partly answered 2026-12-10:** AE can send its own messages. Coop registers every `[ProtoContract]` type in any loaded assembly with an ID derived from its full name (`Common.Serialization.SerializableTypeMapper`), and `INetwork` (`Send`, `SendAll`) and `IMessageBroker` (`Publish`, `Subscribe`) are public and resolvable via `GameInterface.ContainerProvider`. Messages must implement `Common.Messaging.IMessage`, which needs a compile-time reference to Coop's `Common.dll`. **Proposed:** a separate optional assembly (`AgricultureEstate.Coop.dll`) loaded only when Coop is present, so `AgricultureEstate.dll` keeps no Coop reference. CI builds against Coop's DLLs, which the Coop team allows (2026-12-10). **Answered 2026-12-10 (issue #40):** the adapter assembly is built, pinned to Coop v0.1.9's GitHub release; received network messages do reach `IMessageBroker` subscribers (see "Implementation").
3. ~~Does the server accept changes requested by a client?~~ **Answered 2026-12-10:** no. Gold and prisoner sales are skipped on a guest; roster changes apply locally only. Every game-state change AE makes must run on the host.
4. ~~Is village hearth synced?~~ **Answered 2026-12-10:** yes, from the host only. Hearth effects must run on the host.
5. ~~Do clients see all estates or only their own?~~ **Confirmed 2026-12-10:** only their own.
6. ~~Plot availability shared per village, first come, first served?~~ **Confirmed 2026-12-10:** yes.
7. ~~Who owns an estate: a hero or a clan?~~ **Confirmed 2026-12-10:** a clan. **Superseded the same day:** a player ID.
8. ~~When a player joins another clan, what happens to their clan's estates?~~ **Answered 2026-12-10:** nothing; estates belong to the player, not the clan, and income goes to their current clan.
9. ~~When a player leaves a clan, do any estates go with them?~~ **Answered 2026-12-10:** yes, as they belong to the player.
10. What happens to a player's estates when Coop removes the player (`PlayerDeletionHandler`, not yet checked), or when they have no clan to pay? **Proposed:** the estates stay saved and unpaid until the player returns. Returning the land to the village, as in a war seizure, is the alternative. Still open. What the issue #40 build does meanwhile: while Coop can't name the owner's hero, their estates stay saved, keep producing without perks, pay no income (no clan to pay), aren't seized in war, and buy no prisoners.
11. ~~Also write the host's estate to `"_village_land"` for a few releases?~~ **Confirmed 2026-12-10:** no, only `"_estates_v2"` is written. An older AE version ignores the new key and shows no estates in such a save. If it is then saved and loaded again in a newer version, the newer version reads `"_estates_v2"` and loses what was changed in the older version. To mention in the release notes.

## Decision log

- **2026-12-10, confirmed:** Coop stays an optional dependency; no Coop DLLs ship with AE (PR #37).
- **2026-12-10, confirmed:** A saved owner alone isn't enough; the host must also learn about client actions.
- **2026-12-10, found:** Coop v0.1.9 runs `GiveGoldAction` only on the host, so guests are neither charged by AE nor paid estate income.
- **2026-12-10, found:** Prisoner sales, roster changes and hearth changes are also host-authoritative in Coop v0.1.9. AE can register its own network messages with Coop, but needs a compile-time reference to Coop's `Common.dll` for them.
- **2026-12-10, confirmed:** Owner saved as per-owner records inside `VillageLand` (Option A); players see only their own estates; plots in a village are shared, first come, first served.
- **2026-12-10, confirmed:** The Coop team (Joke/Garrett, Coop Discord) allows using their source and DLLs for compatibility patches, so CI may build against Coop's DLLs.
- **2026-12-10, confirmed:** Until full multiplayer support, AE is host-only in Coop: it turns itself off for guests (PR #37).
- **2026-12-10, reopened:** Option A for saving the owner. The old save layout mixes village and owner data; new saved types (`VillageEstate`, `OwnerEstate`) are proposed instead.
- **2026-12-10, confirmed, then superseded:** Estates are owned by a clan, not a hero.
- **2026-12-10, confirmed:** Increase Patrols is shared by the village; all other projects and estate parts belong to each owner.
- **2026-12-10, found:** In Coop v0.1.9, player clans survive their hero's death (heir chosen from the clan), and players can join and leave each other's clans, so one clan can hold several players.
- **2026-12-10, found:** Coop identifies players by controller ID: `"Server"` for the host, the platform user ID for a guest. It keeps the ID across heirs and clan changes, and matches returning guests by it alone. The host role can't be handed to another player.
- **2026-12-10, confirmed:** Estates are owned by a player ID: `"host"` for the main hero (single player and Coop's `"Server"`), the Coop controller ID for a guest. Income goes to the owner's current clan. Supersedes the clan owner.
- **2026-12-10, confirmed:** New saved types `VillageEstate` and `OwnerEstate` under `"_estates_v2"`; old `"_village_land"` saves are converted once with all land as `"host"`'s, and the old key is no longer written.
- **2026-12-10, implemented (first slice, `feature/estate-owners`):** the new save layout, with owner IDs and shared patrols. The Increase Patrols limit counts other owners' running and queued patrol projects. In-game behavior is unchanged: every estate is the host's, and guests still get no estates. Not yet done: client requests, host-only ticks, per-owner income and perks.
- **2026-12-10, found:** Coop delivers received network messages to `MessageBroker.Instance` subscribers with the sending `NetPeer` as source, off the game thread, and holds subscribers weakly. Coop's `Player.HeroId` is its object manager's ID.
- **2026-12-10, implemented (issue #40, `feature/coop-integration`, not tested in-game):** the optional adapter `AgricultureEstate.Coop.dll` against Coop v0.1.9; guest requests and host updates; host-only simulation for every owner with each owner's hero; income to each owner's current clan; per-owner prisoner hand-offs and purchases; Land Management and the ledger for guests. Guests withdraw their whole stockpile instead of using a stash screen.
- **2026-12-10, PR #41 review follow-up:** one host command for prisoner transfers, stale-roster and price-quote checks, live shared village and ledger updates, and selective guest stockpile withdrawals. The Coop message format is now version 2.
