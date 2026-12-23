# Estates in Bannerlord Coop

Status: collaborative draft, started 2026-12-10. **Confirmed** marks decisions agreed with the maintainer; **Proposed** marks suggestions awaiting agreement. This document does not authorize implementation.

## Summary

AgricultureEstate runs alongside the Bannerlord Coop mod (module `Coop`), but only the host's estates work properly. Coop syncs the game's own data, not AE's. When a client buys plots, only the client's copy of AE's data changes: the host sees the gold leave, but not what it bought, and the purchase is lost when the client reconnects.

The goal is for every player in a Coop session to own and run their own estates, saved in the host's campaign.

## Current state

**Since version 1.5.1.0 (2026-12-23) AE runs on Coop's standalone dedicated server.** Tested there: prices, buying a plot, saving and loading. Daily income works too. Not yet tested: production, projects, prisoners, a second player. Version 1.5.0.0 can't load there (see "Coop's two kinds of server" below), so its guests see "The host isn't answering estate requests". Hosting from inside the game runs the normal game with the same mods, so AE should load there; that is not yet tested. Remaining work: issue #46.

**Implemented in PR #41 (issue #40), version 1.5.0.0 since PR #44:** every player owns and runs their own estates as designed below. The host owns all estate data and runs every change; guests send requests through an optional adapter, `AgricultureEstate.Coop.dll`, built against Coop v0.1.9. See "Implementation" below. The rest of this section describes the host-only state from PR #37 that it replaces.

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
  - **Corrected 2026-12-23:** the player who clicks Host doesn't play inside the server process; they join it as a client with their own platform ID (see "Coop's two kinds of server"). So they don't play the main hero, unlike what the text above says: they create a new character on their first join (`ResolveCharacterState`). The `"host"` estates stay with the unplayed main hero (question 13).

## Coop's two kinds of server

**Found 2026-12-21, corrected 2026-12-23**, from Coop v0.1.9's source and a tester's client and server logs. The first version of this section wrongly said every session runs on the dedicated server.

| | Hosted from the game | Standalone dedicated server |
| --- | --- | --- |
| Started by | **Host Co-op Sandbox** in the game | Coop's separate server package ("Server TUI", an `engine` folder) |
| Process | The normal `Bannerlord.exe` with `/singleplayer /server` and the hosting game's active modules (`ServerLaunchArguments`) | A server engine with its own .NET runtime, modules from `server-config.json` |
| Mod DLLs from | `bin\Win64_Shipping_Client` | `bin\Win64_Shipping_Server` |
| Harmony, MCM, UI | Expected to load as in single player | Harmony and the game's UI DLLs ship inside Coop's server module; MCM is missing |
| Main hero | The save's, played by nobody; Coop removes the main party (`RemoveMainParty`) | The save's or none, played by nobody; no main party |
| AE | Should work, **not tested** | Loads since 1.5.1.0; basics tested |

Hosted from the game:

- **The server is a second game instance.** With Steam, clicking Host starts it (`ServerProcessManager`) and the hosting player joins it as a client. Off Steam, the hosting instance becomes the server and the player joins from a second instance (`CoopartiveMultiplayerExperience`).
- **So every human player, the hosting one included, is a guest to AE** and has their own platform ID as owner ID. The server's `"host"` owner is the save's main hero.
- **The hosting player gets a new character** (found 2026-12-23). On connecting, `ResolveCharacterState` looks up the player's controller ID among the registered players. An unknown ID goes to character creation, also for the player who clicked Host. Later joins give back that character. The save's main hero is never offered.
- **The main party is removed when hosting starts** (`InitialServerState` publishes `RemoveMainParty`), so AE can't rely on `MobileParty.MainParty` here either.

Standalone dedicated server:

- **It has no main hero, main party or player clan** (comments throughout Coop's `GameInterface`, for example `PlayerSiegeTargetScoringPatches`).
- **The server loads mod DLLs only from `bin\Win64_Shipping_Server`.** Coop's own server build is in `engine\Modules\Coop\bin\Win64_Shipping_Server` and is checked against Coop's release pins. Module XML, strings and assets are read from `engine\Modules\<module>` as usual.
- **No third-party code mods loaded on the tester's server:** the Harmony mod, ButterLib, UIExtenderEx, MCM, the OpenSource mods and AE. Coop's server instructions advise against third-party mods ("it is best to not run 3rd party mods").
- **Without AE's DLLs on the server, guest requests are dropped.** The server logs `No type is registered for serialization id 741805287`, which is Coop's ID for `AgricultureEstate.Coop.AgricultureEstateRequest`. The guest waits for an answer that never comes.
- **With AE's client DLLs copied into `bin\Win64_Shipping_Server`, the server crashes while starting** (exit code 5): a type scan over `AgricultureEstate.dll` fails with `ReflectionTypeLoadException` because `Settings` derives from an MCM class and MCMv5 isn't there. The caller is probably the game's module loader (`Module.CollectModuleAssemblyTypes`), which calls `GetTypes()` on every mod DLL and refuses the mod if that fails.
- **The server code isn't public.** Coop's repository has no code for its server modules (`DedicatedServer.Windows`, `DedicatedServer.Linux`) or their assembly resolver; they ship as a separate package, and Coop's comments call the released server obfuscated. The public server reference assemblies (`Bannerlord.ReferenceAssemblies.Server.Core`) have no campaign assemblies, but the server package itself does (see below).

**What the server package contains (found 2026-12-23).** The maintainer downloaded the package for Coop v0.1.9 / Bannerlord 1.5.7. Its files were only read; the server was not run.

- **Runtime:** .NET 8.
- **Harmony is there**, as `0Harmony.dll` in `engine\Modules\Coop\bin\Win64_Shipping_Server`, as are the game's Gauntlet and view model DLLs. The Harmony errors in the tester's log are about the separate Harmony mod.
- **AE's references fit.** All references of the four v1.5.0.0 DLLs (pr-43-preview, about 1,400) resolve against the server's DLLs, except those to MCM. With `MCMv5.dll` added, all resolve. The methods patched by name in the hearth, nameplate and prisoner sale patches exist there. So the normal build can probably be used as it is; no separate server compile is needed.
- **Third-party mods are expected.** The server manager (`ServerGUI.exe`) has a Mods page with compatibility records. They list a mod with its own Coop adapter as running on the server as it is, and MCM's settings core as working there.
- **License:** private use, building and testing are allowed for noncommercial use; redistribution isn't. Starting the server requires accepting its EULA. So the package must not be committed or shipped, and CI can't use it.

Matching references don't prove that AE runs there. **Checked 2026-12-23 with version 1.5.1.0, outside the server:** on .NET 8, with the server's DLLs and Coop's Harmony 2.4.2, all of AE's types load, `SubModule` starts and its attribute patches apply. **Found on the maintainer's server the same day:** Coop's server module (`DedicatedServer.Windows`) always loads last and only then installs the resolver for Coop's Harmony, so patching in `OnSubModuleLoad` failed with a missing `0Harmony`. AE now patches in `OnBeforeInitialModuleScreenSetAsRoot` when Harmony isn't loaded yet. The server also needs the same community mods enabled as the players (Harmony, ButterLib, UIExtenderEx, MCM), as Coop compares the lists, even though their DLLs don't load there. In play, a guest got prices, bought a plot and still had it after a server restart; the server logs showed no errors. A later session ran through a day: the income arrived and the log stayed clean.

**What AE needs to run on the standalone server (1–3 implemented 2026-12-23, version 1.5.1.0; 4 open):**

1. **Start without MCM.** No type in `AgricultureEstate.dll` may need MCM to load, so `Settings` moved to an optional fifth assembly, `AgricultureEstate.Settings.dll`, loaded only with MCM. `EstateConfiguration` supplies defaults otherwise. The MCM ID, folder and format are unchanged, so players' saved settings should carry over. Since version 1.5.2.0 they come from `settings.xml` without MCM (question 14).
2. **No fallback to the main party.** `EstateSimulation.Produce` used `MobileParty.MainParty` for prices when the owner had no party. Coop removes that party on **both** kinds of server. The error was caught and logged, but that estate's production for the hour was lost. Such owners now get the market price without party bonuses.
3. **Ship the DLLs in `bin\Win64_Shipping_Server`** as well, in the build, the package and its checks.
4. **Test on the server package** locally, then with a tester.

Saved types don't change and stay in `AgricultureEstate.dll`.

**Superseded 2026-12-23:** an earlier version of this section said the server has no Harmony, that there is nothing to compile against, and that AE needs an assembly split without Harmony or UI types, income without Harmony, and blind testing through tester logs. It proposed declaring the server unsupported (option B) and asking the Coop team (option C) before a server-safe build (option A). The server package shows that a much smaller version of option A is enough to try.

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
     - **Host:** `"host"` in the host's save, for single player and for the Coop host alike. Coop's host ID, `"Server"`, maps to it, so a single-player save carries over unchanged when hosted in Coop, and back. These estates belong to the campaign's main hero, whoever plays it. **Found 2026-12-21:** the hosting player joins as a client with their own ID, and the standalone server has no main hero, so nobody plays the owner of these estates in Coop (question 13).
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

Merged in PR #41; compiles and unit-tests pass. Tested in-game on 2026-12-21 only as far as the guest side: the tester used the standalone server, which never ran AE (see "Coop's two kinds of server"). Architecture details: [docs/ARCHITECTURE.md](../../ARCHITECTURE.md#bannerlord-coop).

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
- **Version check (PR #44):** the mod version is 1.5.0.0, so Coop's module check refuses players whose AE build differs from the server's; every earlier build reported 1.4.7.2, with or without Coop support. A guest whose first request goes unanswered for 5 seconds is told the host isn't answering, and the game log says so.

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
12. Support Coop's standalone dedicated server, and how? **Proposed 2026-12-23:** yes, with the small changes listed in "Coop's two kinds of server" (issue #46). Supersedes the earlier proposal to declare it unsupported and ask the Coop team first. **Implemented 2026-12-23** (version 1.5.1.0); the rest of the in-game tests are in issue #46.
13. ~~Who owns the `"host"` estates in Coop, if nobody plays the main hero?~~ These are the estates from a single-player save. **Confirmed 2026-12-23:** left as they are for now. They stay with the unplayed main hero and nobody can manage them in Coop; the README says so. Letting a player claim them can come later if players ask for it.
14. ~~How does a server owner change AE's settings on the standalone server without MCM?~~ **Confirmed 2026-12-23:** in the mod folder's `settings.xml`, which shipped before but wasn't read. Read once at startup, only when MCM isn't loaded. The alternative was reading MCM's own JSON file from Documents, which would survive mod updates.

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
- **2026-12-21, implemented (PR #44):** mod version 1.5.0.0 so Coop's module check catches mismatched AE builds; guests are told when the host doesn't answer estate requests.
- **2026-12-21, found:** AE can't load on Coop's standalone dedicated server, which has no main hero, loads mod DLLs only from `bin\Win64_Shipping_Server` and didn't load Harmony or MCM; its code isn't public. Guests' requests are dropped there; with AE's client DLLs copied in, the server crashes on the missing MCM. Server support is open question 12.
- **2026-12-23, corrected:** not every session uses that server. Hosting from the game starts the normal `Bannerlord.exe` with the same mods, where AE should load; not tested. The hosting player joins it as a client, so who owns the `"host"` estates is open question 13.
- **2026-12-23, found:** the hosting player creates a new character like everyone else, and Coop removes the main party on both kinds of server.
- **2026-12-23, found:** the standalone server package runs .NET 8 and includes Harmony, and AE's references resolve against it except MCM's. Supporting it is much smaller than thought (issue #46); not yet run.
- **2026-12-23, implemented (issue #46, version 1.5.1.0):** AE starts without MCM, no longer needs the main party for prices, and ships its DLLs for the standalone server. Prices, buying and saving tested on the maintainer's server.
- **2026-12-23, confirmed:** estates from a single-player save stay with the unplayed main hero in Coop for now.
- **2026-12-23, confirmed and implemented (version 1.5.2.0, not yet run on the real server):** without MCM, AE reads its settings from the mod folder's `settings.xml` (question 14).
