# AgricultureEstate

Buy land in Bannerlord villages and build an estate that earns rent or produces goods with prisoner labor. Manage plots, workers, storage, and upgrades from the village's **Land Management** menu.

![AgricultureEstate Land Management screen in Bannerlord](docs/images/land-management.png)

## Installation

1. Download the mod ZIP for your Bannerlord version from [Releases](https://github.com/DasNeo/AgricultureEstateUpdated/releases). Check the release notes for the target game version and known limitations. Preview releases are intended for testing.
2. Install **Bannerlord.Harmony** and **Mod Configuration Menu (MCM v5)**, including their required dependencies, separately.
3. Extract the mod ZIP into your Bannerlord game folder. The resulting folder should be `Mount & Blade II Bannerlord/Modules/AgricultureEstate/`, with `SubModule.xml` directly inside it.
4. Enable AgricultureEstate and its dependencies in the launcher. Load Harmony and MCM before AgricultureEstate, and place AgricultureEstate after the base game modules.
5. Start a single-player campaign or load your campaign, then visit a village and select **Land Management**.

### Bannerlord Coop

AgricultureEstate runs alongside the **Bannerlord Coop** mod, which is optional. In a Coop session **every player owns and runs their own estates**, all saved in the server's campaign. Coop always runs the campaign on a server that nobody plays on: even the player who hosts joins it like everyone else.

Use the same AgricultureEstate version, 1.5.1.0 or later, for every player and the server. Builds before 1.5.0.0 all report 1.4.7.2 whether or not they support Coop, so Coop can't catch a mismatch between them. If AgricultureEstate isn't running on the server or has no Coop support there, players see "The host isn't answering estate requests" instead of prices.

- **Who owns what.** Every player keeps their estates under their Coop player ID (their Steam ID on Steam): they get them back when they reconnect, and keep them when they join or leave a clan. Estate income goes to each player's current clan.
- **Estates from a single-player save.** They stay with that save's main character. In Coop everyone, including the hosting player, creates a new character, so nobody can manage those estates there for now.
- **Hosting.** There are two ways to host: from inside the game (**Host Co-op Sandbox**), or with Coop's standalone dedicated server (see [Dedicated server setup](#dedicated-server-setup)). Support for both is new. So far only the dedicated server has been tested, with one player.
- **Shared villages.** Plots for sale are shared by everyone, first come, first served. Every owner benefits from **Increase Patrols**, and everyone's patrol projects count toward the village limit of 8. The server sends shared changes to owners and anyone viewing that village's Land Management.
- **The server decides.** Gold, prisoners and goods change on the server, and everyone sees the server's plot and project prices, not those from their own mod settings. If a price changes before a transaction reaches the server, you get the updated price and can try again. If prisoners change while the party screen is open, reopen the screen before submitting the transfer again.
- **Stockpile and ledger.** Click **Stockpile** to choose which stacks to withdraw, or Shift-click to take everything. The open ledger refreshes when the server sends updated estates. Estate notices reach you while you are connected.
- **Coop version.** AgricultureEstate is built against Bannerlord Coop **v0.1.9**. With a Coop version that changed its interfaces, **Land Management** can be greyed out with a note, and estates don't work in Coop until AgricultureEstate is updated. The game log (`rgl_log`) has details.

Keep a backup of your campaign save before updating the mod or changing your mod list. Check the release notes for compatibility information.

### Dedicated server setup

These steps are for Coop's standalone dedicated server. You don't need them if you host from inside the game. Tested with Bannerlord 1.5.7 and Bannerlord Coop v0.1.9.

1. Install AgricultureEstate and its dependencies in the game on every player's PC, as described under [Installation](#installation).
2. Stop the server. If `engine/Modules` in the server's folder already has an `AgricultureEstate` folder, keep a copy of its `settings.xml` if you changed it, then delete the folder.
3. Copy these folders from the game's `Modules` folder to the server's `engine/Modules`:
   - `Bannerlord.Harmony`
   - `Bannerlord.ButterLib`
   - `Bannerlord.UIExtenderEx`
   - `Bannerlord.MBOptionScreen` (MCM)
   - `AgricultureEstate`
   - any other community mods the players have enabled
4. Enable all of them on the server manager's **Mods** page, with Harmony before AgricultureEstate. The server and every player need the same community mods in the same versions, or Coop refuses the connection.
5. Start the server and join. Open **Land Management** in a village: if you see plot prices, it works.

Good to know:

- **Settings.** MCM doesn't run on the server. Change prices and other settings in `engine/Modules/AgricultureEstate/settings.xml` instead, then restart the server. The file has the default values and the allowed ranges. If a value is missing or invalid, the server uses its default and says so in the log. This needs version 1.5.2.0 or later.
- **"Broken" badge.** The server manager may show AgricultureEstate as broken. That rating comes from a community list and can be about older versions.
- **Messages in the server log.** `Cannot load: 0Harmony.dll` and `Cannot find` messages for Harmony, ButterLib, UIExtenderEx and MCM are expected, because these mods have no server files. AgricultureEstate is running when the log shows `[AgricultureEstate] Harmony patches applied.` and `[AgricultureEstate] Coop adapter loaded.`
- **"The host isn't answering estate requests".** AgricultureEstate isn't running on the server. Check that it is enabled there, is version 1.5.1.0 or later, and has a `bin/Win64_Shipping_Server` folder.

When you report a server problem, include the server log from `Documents/Mount and Blade II Bannerlord/CoopData/DedicatedServer/logs`. It can contain your Windows user name, so check it before posting it publicly.

## Getting started

1. **Buy developed plots** to start earning rent. Undeveloped plots must be cleared before they can earn rent or support workers.
2. **Choose rent or production.** Leave land unused for rent, or transfer eligible prisoners to produce the village's goods. Each developed plot supports up to **10 prisoners**.
3. **Collect or sell your goods.** Withdraw goods from the estate stockpile to sell yourself, or enable automatic sales to the village market.
4. **Improve your estate.** Clear more land, expand storage, and increase patrols as your estate grows.

Open the estate ledger from Land Management to see all your estates at once: totals across estates, and for each one its plots, slaves, stockpile, last day's income and project progress. Click a column heading to sort by it, or click an estate to open its Land Management. Hover over controls for costs, output estimates, and other details. Several controls support Shift-click shortcuts described in their tooltips.

Plots are traded with the village: the purchase price goes into the village's funds, and when you sell a plot the village pays for it out of those funds. Project costs are not paid to the village.

## Rent and production

### Why does rent differ between villages?

Rent depends on the village's accumulated trade-tax revenue, your developed plots, and how much land is unused by prisoner labor. It is not a fixed payment per plot. Village trade activity changes that revenue over time, so a high-paying estate may not keep paying the same amount every day.

With the default rent setting, 10 plots and no workers earn 10% of the village's accumulated trade-tax revenue. Filling half the estate's worker capacity halves the rent; filling it completely reduces rent to zero. Looted villages pay no rent.

Use the estimated output tooltip to compare estates, but treat it as an estimate. Total estate income can include both land rent and goods sales.

### How does prisoner labor work?

Bandit prisoners can be transferred to an estate as workers. The **Forced Labor** Steward perk also allows non-bandit prisoners, for manual transfers, prisoners your clan's lords drop off, and automatic buying. Enable **Allow all prisoners as slaves** in the mod settings to use non-bandit prisoners without that perk. Hero prisoners are always excluded.

Workers produce goods associated with the village. Production pauses while the village is being raided or is looted. Goods are stored at the estate unless automatic selling is enabled; production stops when storage is full. Village sale prices can be lower than prices you find in towns.

Workers can escape or revolt. Monitor the escape and revolt figures in Land Management, improve patrols, and consider the village militia when deciding how many prisoners to keep.

### How does automatic buying work?

Enable **Buy Slaves** for the estate. Purchases require an eligible visiting party carrying suitable prisoners, free worker capacity, and enough gold in your character's purse. This is not a daily purchase from an unlimited market.

By default, automatic purchases accept bandit prisoners. With the **Forced Labor** perk or **Allow all prisoners as slaves**, they also accept other non-hero prisoners.

Estates can also buy eligible prisoners when a party sells them at the village's bound town or castle. Only prisoners offered in that sale are considered, and purchases still require free capacity and enough gold. You can also transfer eligible prisoners manually.

## Estate upgrades

| Project | Effect |
| --- | --- |
| Land Clearance | Converts one owned undeveloped plot into a developed plot. With **Estate village growth** enabled, each cleared plot also adds 0.1 hearths per day to the village. |
| Expand Storehouse | Adds 500 storage capacity. |
| Increase Patrols | Reduces escape and revolt risk; up to eight upgrades. |

Projects cost gold and take time. Costs and duration can be changed in the mod settings. Cancelling a project does not refund its cost. If your land is seized during war, queued and running Land Clearance projects are dropped without a refund; other projects continue.

## Skills and perks

AgricultureEstate adds the following estate benefits to your character's perks. These effects are also described in the in-game perk tooltips.

| Skill | Perk | Estate benefit |
| --- | --- | --- |
| Riding | Mounted Patrols | Reduces prisoner escape chance by 20%. |
| Riding | Breeder | Increases prisoner production by 10% in villages whose primary production is horses. |
| Steward | Forced Labor | Allows non-bandit prisoners as estate workers: manual transfers, clan hand-offs and automatic buying. Heroes remain excluded. |
| Steward | Contractors | Reduces estate project costs by 15%. |
| Roguery | Manhunter | Reduces automatic prisoner purchase costs by 20%. |
| Trade | Insurance Plans | Compensates for plots lost during war: currently 80% of their configured sale value. |
| Trade | Rapid Development | Provides the same wartime land compensation as Insurance Plans. Having both perks does not increase the refund. |
| Trade | Tradeyard Foreman | Increases prisoner production by 20% in villages whose primary production is clay, iron, cotton, or silver. |
| Trade | Granary Accountant | Increases prisoner production by 20% in villages whose primary production is grain, olives, fish, or dates. |
| Engineering | Foreman | Adds 30 hearths to the village when a Land Clearance project finishes. |

## Settings

Open **Mod Options** and select **Agriculture Estate** through MCM to adjust:

- Developed and undeveloped plot purchase and sale prices.
- Project cost and duration.
- Rent and prisoner production multipliers.
- Prisoner decline rate; set its modifier to **0** to disable decline.
- Whether non-bandit prisoners can be used without Forced Labor.
- Available developed and undeveloped plots per village. Changes adjust availability in existing estates without removing owned land.
- Whether land is lost when its owning faction is at war with yours. This is **enabled by default**.
- **Estate village growth**, **enabled by default**. It changes every village, not only your estates:
  - Villages above 600 hearths grow more slowly (−0.1 hearths per day for every 100 hearths above 600).
  - Each plot cleared by Land Clearance adds 0.1 hearths per day to its village, helping it grow past that limit.
  - Villages with 1,000 or more hearths go beyond the game's highest hearth level, so they produce more goods and give their town more food.

## Troubleshooting and reports

- **Land Management is missing:** check that AgricultureEstate is enabled, its dependencies are installed, and you are visiting a village in a single-player campaign.
- **No goods are being produced:** check that you have developed plots and workers, storage is not full, and the village is not being raided or looted.
- **Rent has fallen:** village trade revenue fluctuates, and adding workers reduces the land available for rent.
- **Land was lost during war:** check the setting that removes plots in hostile territory. Seized plots and the estate's workers are lost; Land Clearance projects are dropped.

Report problems through [GitHub Issues](https://github.com/DasNeo/AgricultureEstateUpdated/issues). Include your Bannerlord version, AgricultureEstate release, other enabled mods, and steps to reproduce the issue. For crashes, include the crash report or relevant log.

## For contributors

Build instructions and the release workflow are documented in [Building and releasing](docs/BUILDING.md).
