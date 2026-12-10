# Estates in Bannerlord Coop

Status: collaborative draft, started 2026-12-10. **Confirmed** marks decisions agreed with the maintainer; **Proposed** marks suggestions awaiting agreement. This document does not authorize implementation.

## Summary

AgricultureEstate runs alongside the Bannerlord Coop mod (module `Coop`), but only the host's estates work properly. Coop syncs the game's own data, not AE's. When a client buys plots, only the client's copy of AE's data changes: the host sees the gold leave, but not what it bought, and the purchase is lost when the client reconnects.

The goal is for every player in a Coop session to own and run their own estates, saved in the host's campaign.

## Current state

**Confirmed** (PR #37):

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

## Problems

1. **No owner.** `VillageLand` doesn't record who owns it; all code assumes `Hero.MainHero`, which is a different hero on each machine.
2. **One estate per village.** Estates are saved as `Dictionary<Settlement, VillageLand>` under `"_village_land"`, which must not change. Two players can't own land in the same village.
3. **Host doesn't see client actions.** Buying, selling, projects and prisoner transfers run only on the acting player's machine.
4. **Simulation runs everywhere.** Each machine ticks its own estates, and the resulting gold and roster changes go through Coop's sync. That can double-apply or be rejected.
5. **Client income isn't paid.** Daily gold is applied with `GiveGoldAction`, which only runs on the host, and there the income postfix only pays the host's clan. (`CalculateClanGoldChange` is gated by `IClanFinance.CanChangeGold`, which checks disconnects, settlements and battles, not host vs. guest.)
6. **Guest purchases are free.** AE charges with `GiveGoldAction` (plots, projects, prisoner purchases), which is skipped on a guest. The guest gets the plots locally without paying.

## Proposed design

**Proposed:** the host owns all estate data and runs the simulation; clients send requests and display what the host tells them.

1. **Saved owner.** Each estate records its owner hero.
   - **Confirmed (Option A):** per-owner records inside `VillageLand` as a new saved type (new class ID) in field 20. Old saves load with the list empty; existing plots count as the host's.
   - Option B (not chosen): a second container under a new save key for estates owned by other players; `"_village_land"` stays the host's.
2. **Client requests.** Buy, sell, start project, transfer prisoners and change settings are sent to the host as messages. The host validates and applies them, then broadcasts the result.
3. **Host-only simulation.** Daily and hourly ticks run only on the host, for every owner. Clients skip them.
4. **Estate data for clients.** A client receives its estates (or all estates) on join and an update after each change.
5. **Income per owner.** The income postfix pays each owner's clan, not only `Hero.MainHero.Clan`.
6. **Single player unchanged.** Without Coop, AE behaves exactly as today: the owner is the main hero and no messages are sent.

## Alternative: local estates per player

Each client keeps its own estates in a local file, outside the campaign save, and pays itself with `GiveGoldAction`. That payment can't work: Coop skips `GiveGoldAction` on guests. **Proposed:** reject it, also because the host never knows who owns what, plot counts differ per player, and client hearth changes would desync. Kept here for reference.

## Implementation notes

- Coop's messaging is in `GameInterface` / `Common` (message broker, `ContainerProvider`). Using it means either a compile-time reference to Coop assemblies in a separate optional adapter assembly, or reflection. Neither is decided.
- Domain and Application stay game-independent: ownership becomes part of `EstateState`; Coop messaging lives in the game project (or a Coop adapter).
- New `SaveableProperty` IDs start at 20. Any persistence change is called out in its PR.

## Open questions

1. ~~Option A or B for saving the owner?~~ **Confirmed 2026-12-10:** Option A.
2. Compile-time Coop adapter assembly, or reflection only? **Partly answered 2026-12-10:** AE can send its own messages. Coop registers every `[ProtoContract]` type in any loaded assembly with an ID derived from its full name (`Common.Serialization.SerializableTypeMapper`), and `INetwork` (`Send`, `SendAll`) and `IMessageBroker` (`Publish`, `Subscribe`) are public and resolvable via `GameInterface.ContainerProvider`. Messages must implement `Common.Messaging.IMessage`, which needs a compile-time reference to Coop's `Common.dll`. **Proposed:** a separate optional assembly (`AgricultureEstate.Coop.dll`) loaded only when Coop is present, so `AgricultureEstate.dll` keeps no Coop reference. CI builds against Coop's DLLs, which the Coop team allows (2026-12-10). Still open: which build of Coop to pin, and that a received network message reaches `IMessageBroker` subscribers (not yet checked).
3. ~~Does the server accept changes requested by a client?~~ **Answered 2026-12-10:** no. Gold and prisoner sales are skipped on a guest; roster changes apply locally only. Every game-state change AE makes must run on the host.
4. ~~Is village hearth synced?~~ **Answered 2026-12-10:** yes, from the host only. Hearth effects must run on the host.
5. ~~Do clients see all estates or only their own?~~ **Confirmed 2026-12-10:** only their own.
6. ~~Plot availability shared per village, first come, first served?~~ **Confirmed 2026-12-10:** yes.

## Decision log

- **2026-12-10, confirmed:** Coop stays an optional dependency; no Coop DLLs ship with AE (PR #37).
- **2026-12-10, confirmed:** A saved owner alone isn't enough; the host must also learn about client actions.
- **2026-12-10, found:** Coop v0.1.9 runs `GiveGoldAction` only on the host, so guests are neither charged by AE nor paid estate income.
- **2026-12-10, found:** Prisoner sales, roster changes and hearth changes are also host-authoritative in Coop v0.1.9. AE can register its own network messages with Coop, but needs a compile-time reference to Coop's `Common.dll` for them.
- **2026-12-10, confirmed:** Owner saved as per-owner records inside `VillageLand` (Option A); players see only their own estates; plots in a village are shared, first come, first served.
- **2026-12-10, confirmed:** The Coop team (Joke/Garrett, Coop Discord) allows using their source and DLLs for compatibility patches, so CI may build against Coop's DLLs.
- **2026-12-10, confirmed:** Until full multiplayer support, AE is host-only in Coop: it turns itself off for guests (PR #37).
