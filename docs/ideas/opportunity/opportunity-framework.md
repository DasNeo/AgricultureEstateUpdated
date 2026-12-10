# Estate opportunities

Status: collaborative draft, rescoped on 2026-12-07. **Confirmed** marks decisions agreed with the maintainer; **Proposed** marks suggestions awaiting agreement. Numbers are starting points for balance, not commitments. This document does not authorize implementation.

The previous, much larger draft (generic XML engine, full logistics network, regional stewards, and some 130 recorded discussions) lives in git history at commit `3ced34a`. Ideas cut from v1 are parked under [Later](#later) rather than lost.

## Summary

Owning an estate should give the player decisions to make between rent payouts, not only passive income. Version 1 adds two kinds of opportunity:

- **Merchant orders** (optional offer): a nearby town wants a batch of the estate's produce by a deadline, at a better price than the village market. The player can negotiate, accept, and fulfil it by letting the buyer collect, delivering it personally, or hiring a caravan that travels the campaign map.
- **Food shortage** (unfolding situation): a town region runs short of food. Estates in its villages lose output and eventually suffer theft unless the player sends relief.

A hired **steward** can run an estate's routine business under a few on/off policies and a weekly spending limit, so a player with several estates doesn't have to handle every offer. A new **estate business screen** replaces the ledger and shows what needs attention.

Each estate also gets its own **budget**, because stewards need money to spend.

## Principles

**Confirmed:**

- Present a concrete situation, clear choices, and visible stakes.
- Connect estate activity to the campaign where it fits: travel, escorts, raids, war.
- Keep the attention required manageable as the portfolio grows. Delegation exists for this.
- Ignoring something has a visible default outcome. Serious losses always get a clear advance warning.
- Ordinary estate operation (rent, production, auto-sales, prisoners, projects) keeps working between opportunities.

**Proposed:** build less. Every rule must earn its implementation cost in a mod maintained by one person. Prefer a simple rule with a known edge case over a complete rule with ten clauses.

## Scope

| v1 | Later (parked) | Out of scope |
| --- | --- | --- |
| Merchant orders: offers, negotiation, three fulfilment methods, deadlines, trade reputation | Tools shortage | AI-owned or rival estates; transferring an estate to an NPC |
| Food shortage chain | Transport shortage and hiring hubs | Local-worker system (count, recruitment, wages) |
| One steward per estate with simple policies | Security and extortion assignments | Generic scripting or XML authoring engine |
| Per-estate budget with auto-withdrawal | Staged estate troops and animals | Wartime deletion of estates or land |
| Visible hired caravans | Regional stewards, wage renegotiation, steward skill growth | |
| Visible buyer collection parties | Campaign-map button for the business screen | |
| Estate business screen replacing the ledger | Multi-good bundle orders | |
| War no longer deletes estates | Raid evacuation; estate debts; order transfers between estates | |

## Core model

**Confirmed:**

- Estates are only ever player-owned. Stewards and buyers never own estates.
- There are two opportunity types. An **optional offer** can be declined or left to expire with no penalty. An **unfolding situation** progresses on its own and has a visible default outcome.
- The player can negotiate and decide remotely from the business screen. Personal handovers of goods and hiring a steward require being there.
- Campaign time is paused while the business screen or a negotiation is open.

**Proposed** lifecycle shared by every opportunity:

```
Offered ──accept──▶ Active ──▶ Resolved (success | partial | failed | cancelled)
   │                  │
   └─decline/expire   └─ deadline reached ──▶ late branch (type-specific)
```

A situation starts directly in Active. Each opportunity type is a hand-written C# class (see [Implementation](#implementation)). The shared part is limited to identity, state, deadlines, and the screen's display data.

## Estate budget

**Confirmed:** all estate income goes into the estate's budget: rent, automatic sales, and order payments. The player can turn on automatic withdrawal to clan gold above a reserve they set.

**Proposed:**

- Withdrawals happen once a day: `withdraw = max(0, balance − reserve)`.
- The player can deposit and withdraw manually from the business screen, from anywhere.
- Steward wages, caravan hire, and steward purchases are paid from the budget. If the budget can't pay, the steward's automation pauses until it can, and the player gets one prompt. Work already paid for continues.
- On an existing save, the budget starts at 0 with auto-withdrawal **on** and a reserve of 0. Income flows to the player exactly as before until they change the setting.

## Steward

**Confirmed:** stewards are hired from a few generated candidates with different skills and wages. They act only within the policies and spending limits the player sets. Automation is off when a steward is first hired.

**Proposed simplification** (supersedes regional management, wage renegotiation, transfers, skill growth, and per-category allowances):

- One steward per estate. Hire them at the estate from 3 candidates; the list refreshes weekly. Dismiss them from anywhere.
- Relevant skills: Steward sets the order cap and the quality of relief sourcing. Trade and Charm affect negotiation.
- Fixed daily wage set at hire, scaled by skill (around 20–60 gold a day).
- Policies, each a simple toggle:
  - **Handle merchant offers.** Negotiate and accept offers that beat the village market price by at least a set margin and can be met on time.
  - **Reserve production for orders.** Divert the estate's output into order reserves before automatic sales.
  - **Book caravans.** Hire a caravan when an order reserve is full.
  - **Send food relief.** Donate estate food, then buy food and ship it, during a food shortage.
- One **weekly spending limit** covers purchases and caravan hire. Wages are exempt.
- **Confirmed (2026-12-07):** for merchant orders, a steward uses only the estate's own stock and production. It never buys order goods from markets. A player who wants to source goods elsewhere does it personally, through personal delivery. Buying *food for relief* is still a steward policy.
- When a steward is blocked (out of money, over the limit, or unable to meet a deadline), prompt the player once. After that, keep the item on the screen and prompt again only if it becomes more urgent.

## Merchant orders

### Offers

**Confirmed:**

- Offers request only goods the estate's own village produces.
- Demand comes from real town market conditions: low stock and a high price.
- Buyers are nearby towns at first. Distant towns unlock through a shared **trade reputation**.
- Quoted terms hold until the response window ends.
- The estate may accept an order before it has all the goods.

**Proposed:**

- Each estate checks once a week. If a nearby town (within about 2 days' travel) is short of a good the village produces, it may make an offer.
- An estate holds at most 2 open offers. There is a 14-day cooldown per estate-and-buyer pair, and only one live offer or order per pair at a time.
- Quantity is roughly 1–3 weeks of the estate's output of that good.
- The quoted price is the buyer town's current price × 1.1–1.3.
- The response window is 3 days. The deadline is travel time plus 5–10 days, based on how urgent the buyer is.
- **Confirmed (2026-12-07):** the buyer must be able to afford the order when it is offered and again when it is accepted. Buyer funds are not set aside; the buyer pays on receipt.

### Negotiation

**Confirmed:** price is negotiated before acceptance and locked once the order is accepted. Trade, Charm, reputation, and the buyer's need weight the outcome.

**Confirmed (2026-12-07):** up to two attempts per offer, with three approaches. Any success ends negotiation with the improved terms. A failed Firm price ends the offer. A failed Volume deal or Appeal allows one more attempt at worse odds.

| Approach | Success | Failure |
| --- | --- | --- |
| Firm price | +15% on the price | The buyer withdraws the offer |
| Volume deal | +10% on the price and +25% on the quantity | Terms stay unchanged; one retry left |
| Appeal to reputation | +10% on the price | Terms stay unchanged; one retry left |

**Proposed:**

- The second attempt has its success chance reduced by a fixed step (start with −20 percentage points) because the buyer is losing patience.
- Show a qualitative forecast (favorable, uncertain, or risky) with the main reasons before the player commits. Each roll is made and saved when the player commits, so reloading can't reroll it.
- A steward uses "Volume deal" for both attempts and accepts only if the result beats the policy margin.

### Fulfilment

**Confirmed:** three methods, chosen at acceptance.

| Method | Price | Completes when | Risk |
| --- | --- | --- | --- |
| Merchant collection | Lower (proposed −15%) | Goods are handed over at the estate | The buyer's |
| Personal delivery | Full | The player hands goods over in the buyer town | The player's |
| Hired caravan | Full, minus hire cost | The caravan arrives at the buyer | The player's; the caravan can be attacked |

**Confirmed:**

- Goods for an order sit in a protected **order reserve**. The reserve is safe from automatic sales and theft but not from raids.
- Payment goes into the estate budget when the whole order has been received. Partial handovers count toward the total, but no money moves until the order is complete.
- Delivered goods are added to the buyer town's market stock.

**Proposed:**

- The player fills the reserve manually on the business screen. With the steward's "Reserve production" policy on, the estate's output fills it automatically.
- **Collection:** see [Buyer collection](#buyer-collection).
- **Personal delivery:** any matching goods in the player's inventory count, including goods bought elsewhere. Reserve goods are moved into the player's inventory at the estate.
- **Caravan:** see [Caravans](#caravans).
- **Active-order cap:** 1 without a steward. With a steward, `1 + floor(Steward skill / 75)`, capped at 3.

### Buyer collection

**Confirmed (2026-12-07):**

- The buyer's collection party is a visible party on the campaign map. It travels from the buyer town to the estate, collects the goods, and travels back.
- If the party is defeated before handover, the buyer sends a replacement. If the goods were ready on time, the estate is not counted late while it waits for the replacement.
- After handover, the goods and any losses belong to the buyer. A later defeat doesn't undo payment or the completed order. Surviving goods enter the town market when the party arrives.

**Proposed:**

- The party sets out when the player or steward signals the order is ready. The signal is sent automatically when the reserve fills, and the player may send it earlier.
- "Ready on time" means the whole order is in the reserve by the deadline. If the party arrives before then, it waits at the estate until the deadline. If the order still isn't complete at the deadline, the [late branch](#deadlines-cancellation-reputation) applies; if the order is cancelled, the party leaves empty.
- Buyers pay for their own parties; the cost never touches the estate budget.
- A replacement party sets out after one travel delay. If a second party is lost, the buyer cancels without any penalty to the player.

### Deadlines, cancellation, reputation

**Confirmed:**

- Deadlines include travel time. Arriving exactly on the deadline counts as on time.
- If war makes the buyer inaccessible, the deadline pauses. The player may cancel without a reputation penalty.
- Trade reputation is shared by all of the player's estates. Reliable delivery raises it; broken commitments lower it.

**Confirmed (2026-12-07):**

- **Late:** once the deadline passes, the buyer offers one choice:
  - accept the goods at a 25% discount, with a 7-day extension and a small reputation loss; or
  - cancel the order with a larger reputation loss.

  There is no fee and no estate debt.

**Proposed:**

- **Voluntary cancellation:** costs reputation and a fee of 10% of the order value, paid from the budget or from clan gold. Goods already delivered are paid for pro rata.
- **Reputation** runs from −100 to 100 and starts at 0.

  | Event | Change |
  | --- | --- |
  | Delivered on time | +5 |
  | Delivered late | −5 |
  | Cancelled | −15 |
  | War cancellation | 0 |

  Distant buyers unlock at +25. Below 0, offers are less frequent.

## Caravans

**Confirmed:** a hired caravan is a visible party that travels the campaign map and can be attacked or escorted. Companions may optionally lead one. A leader stays with the caravan until it arrives or is defeated, then follows normal campaign rules.

**Confirmed (2026-12-07):**

- The caravan spawns at the village carrying the reserve and travels to the buyer. On arrival it hands over the goods and disbands. There is no return trip.
- A companion leader brings two benefits and no others. Their own party troops join the escort, and good Scouting makes the caravan avoid hostile parties more often.

**Proposed** (the rescope already superseded hiring hubs, booking queues, staged estate troops, and return parties):

- Hire on demand at the estate. Cost = base fee + per-day-of-travel fee + guards scaled to cargo value. Pay when the caravan departs.
- If the caravan is defeated, the cargo is lost and the order stays active, so the player can refill the reserve and try again before the deadline. The hire cost is not refunded.
- Scouting avoidance: the caravan keeps away from hostile parties within a radius that grows with the leader's Scouting. Size the radius during implementation.
- Escorting means the player's party simply travels alongside; there is no special mechanic.

## Food shortage

**Confirmed:**

- A shortage is triggered by *sustained* low food availability in a region, made worse by raids. A single bad reading is not enough.
- A region is a town and its bound villages. There is one shortage per region with effects at each affected estate, never one duplicate per estate.
- Stages: warning, then hardship (reduced estate output), then unrest. Severe unrest gets a clear warning.
- Responses: donate estate food, deliver food personally, or have the steward buy and ship it. Rationing is not a response.
- Relief is delivered to the affected villages. Any food item counts equally per unit, and each unit counts once.
- The shortage ends with full relief, or with sustained natural recovery of the market. Partial relief delays escalation.
- The reward for successful relief is village relations and a temporary growth bonus. There is no trade reputation and no direct production bonus.
- Output penalties reduce goods production only; rent is unaffected.
- Buying an estate in a village already in shortage shows the shortage first. The estate then joins it without a grace period.

**Proposed numbers and simplifications:**

| Stage | Enters when | Effect at the player's estates | Duration |
| --- | --- | --- | --- |
| Warning | The town's food stock stays below 25% of capacity for 7 daily samples | None; a prompt explains the shortage and the relief target | 7 days + travel time |
| Hardship | Warning ends without relief | −25% goods output | 10 days |
| Unrest | Hardship ends without relief | −40% output; each week 10% of *unreserved* stock is stolen | Until resolved |
| Resolved | Relief target met, or the town's food stays above 50% for 7 days | Penalties removed; 30-day cooldown for the region | — |

- **Confirmed (2026-12-07):**
  - Any item the game classes as food counts as 1 unit of relief. The exact classification is checked against game data during implementation.
  - The relief target is based on hearths: about 2 units of food per 100 hearths of each affected village where the player owns an estate. Each village is counted once. The constant is a starting value.
- Each 10% of the target that is delivered pushes the current stage's end back by 1 day.
- Unrest theft never touches order reserves or the budget.
- **Confirmed (2026-12-07):** the hostile unrest party (raiders who may stand down when relief arrives) moves to Later. In v1, unrest means output loss plus theft.
- Relief shipments use the caravan mechanic with the village as destination. If the shortage ends first, the caravan delivers anyway and still earns the reward.

## War and raids

**Confirmed:**

- War no longer deletes estates or land. The `DestroyPlotsOnWar` setting is retired: it is removed from MCM and ignored if a save still holds it.
- In hostile territory, rent and production continue while the village functions. War limits travel and buyers, and raids still happen.

**Proposed:**

- When a hostile raid on the village completes, the estate loses a share of each stockpile and order reserve. The share is 30%, reduced by patrol upgrades.
- Friendly raiders spare the estate's assets.

## Business screen

**Confirmed:**

- A new screen replaces the ledger.
- **Confirmed (2026-12-07):** in v1 it opens from the village Land Management menu and from a configurable hotkey on the campaign map. A campaign-map button is moved to Later.
- When opened, it lists urgent decisions first, then blocked work, then approaching deadlines, then totals.
- Urgent items raise a prompt that opens the relevant detail view. The prompt itself never commits money or actions.

**Proposed v1 layout:**

- **Overview tab:** an attention list (urgent, blocked, due soon) plus business totals and trade reputation.
- **Orders tab:** offers and active orders across all estates. Negotiate, accept, fill the reserve, choose the method, hire a caravan, and cancel from here.
- **Estates tab:** per estate, the budget (deposit, withdraw, auto-withdraw reserve), the steward (hire, dismiss, policies, spending limit), and the current shortage.
- **History:** a short log with routine items grouped per week and contracts listed individually.

## Worked example: a grain order

Fixture: a grain estate, a nearby town short of grain, 40 grain in stock, an estate budget of 500, and a steward with "Reserve production" and "Book caravans" on.

1. A weekly check generates an offer: 80 grain at 11 each (880), 3 days to respond, deadline on day 9.
2. The player negotiates with "Firm price" from the business screen. The forecast reads "Favorable: good Trade, the buyer's need is high." The attempt succeeds and the price becomes 12.65 each, a total of 1,012. The player accepts with the hired caravan method.
3. The 40 grain in stock moves into the order reserve. Over the next days the steward diverts another 40 from production before automatic sales.
4. The reserve is full on day 4. The steward hires a caravan for 100, within the weekly limit, and the budget drops to 400. The caravan spawns and travels.
5. The caravan reaches the town on day 6. The 80 grain is added to the town market, 1,012 goes into the budget (now 1,412), and trade reputation rises by 5. The order slot frees up and a 14-day cooldown starts for this estate and town.

Variations to cover in tests:

- The caravan is defeated on day 5. The order stays active; refilling the reserve by day 9 and sending a new caravan still succeeds.
- Delivery lands on day 9, the deadline itself, and counts as on time.
- Delivery lands on day 10 and takes the late branch.
- War breaks out with the buyer on day 5. The deadline pauses, and cancelling costs no reputation.
- Saving and loading after the negotiation roll keeps the same result.
- A failed Volume deal leaves one retry at worse odds. A failed Firm price ends the offer.
- With the collection method, the buyer's party is defeated on its way to the estate after the reserve was full on day 4. A replacement collects on day 11, and the order still counts as on time.

## Implementation

**Confirmed:** hand-written C# per opportunity type. There is no XML authoring, graph engine, definition snapshots, or effect journal.

**Proposed shape**, following the existing layering:

- **Domain:**
  - `Opportunity` base: id, kind, state, created/deadline times, pause flag.
  - `MerchantOrder` and `FoodShortage`, each a small state machine with pure methods such as `Negotiate(roll, skills)`, `AddToReserve(qty)`, `Deliver(qty, time)`, and `Advance(time, samples)`.
  - `EstateBudget`, `StewardPolicy`, `TradeReputation`.
  - Offer generation and shortage detection as pure functions over market snapshots.
  - All of this is unit-tested.
- **Application:** use cases on `EstateManagement` or a sibling `EstateBusiness`: accept, negotiate, reserve, hire caravan, the steward's daily tick. Add ports for market reads, caravan spawning, and party inventory.
- **Game project:** adapters that read town markets, spawn and track the caravan and buyer-collection `MobileParty` instances, and listen for arrival, defeat, raid and war events. The business screen, the hotkey, and the prompts live here.
- **Idempotency:** each delivery or arrival is applied once, keyed by order id and party id. That covers the "don't pay twice after reload" cases without a general journal.

**Persistence**, which must stay save-compatible (see CLAUDE.md):

- Per-estate fields (budget, withdrawal reserve, steward data, policies, order reserve quantities) are added to `OwnerEstate` starting at saveable ID **14**. Every field must tolerate its default value when an old save loads. (Updated 2026-12-10: `VillageLand` is now the frozen old save format; per-owner estates are saved as `OwnerEstate`.)
- Business-wide state (opportunities, reputation, region shortage state) goes in a new saved type with its own class ID and container definition.
- Retiring `DestroyPlotsOnWar` changes behavior only; no saved data is involved.

**Activation on existing saves:**

- Turn on automatically with a short introduction. Estates start with no steward and no opportunities.
- Collect 7 days of market samples before any shortage can start, so conditions from before activation can't hit at once.

**Settings (MCM):** offer frequency (low, normal, high), shortage severity, and an on/off switch for opportunities. Changes apply to future offers only.

## Open questions

The six questions from the rescope were answered on 2026-12-07 (see the decision log). Still open:

1. All "Proposed" numbers (offer rates, price ranges, cap formula, reputation steps, stage durations, the second-attempt penalty, raid loss) are to be tuned in-game.
2. Should the steward's weekly spending limit be per estate (current proposal) or one pool for the whole business?
3. Which game data identifies food items and village hearths? Check against the supported game version before implementation.

## Later

These ideas are parked, not rejected. Each would come back as its own design pass.

- **Tools shortage:** reduced output and construction speed and equipment damage. Relief uses the game's tools item; repairs come from a maintenance allowance.
- **Transport shortage and hiring hubs:** a shared carrier capacity per town, booking queues ordered by deadline, and farther-market hires.
- **Security and extortion assignments:** companion assignments against bandits threatening routes, or paying for passage, negotiating, or asking the authorities.
- **Staged estate troops and animals:** troops and animals stationed at the estate for caravan escorts and village defense, with wages, capacity, and a minimum defensive reserve.
- **Steward depth:** regional management of several estates, wage renegotiation, skill growth, transfers, per-category allowances, and risk-ranked offers.
- **Orders:** multi-good bundles, buyer funds reserved on acceptance, order transfers between estates, changing the fulfilment method after acceptance, and stewards buying order goods from markets.
- **Business screen:** a campaign-map button.
- **Raids:** steward evacuation of goods to other estates and the return of those goods afterwards.
- **Finance:** estate debts when a breach fee can't be paid.
- **Food unrest:** a hostile villager party that may stand down when relief arrives.

## Decision log

Condensed. The full log of earlier discussions is in git history at `3ced34a`.

- **2026-11 and earlier, confirmed and still standing:**
  - Mixed management and campaign activity; both offers and situations.
  - Stewards plus companion help.
  - Qualitative forecasts.
  - Estate budget with auto-withdrawal.
  - Business screen replacing the ledger.
  - Merchant orders with three fulfilment methods, negotiation, and locked prices.
  - Protected order reserve.
  - Payment on full receipt.
  - Shared trade reputation.
  - Visible caravans.
  - Food shortage stages, responses, and rewards.
  - Regional shortages without duplicates.
  - War no longer deletes estates; the local-worker system is withdrawn; estates are player-only.
- **2026-12-07, rescope:**
  - **Confirmed:** plain C# per opportunity type replaces the XML-authored graph framework. This supersedes the authoring, versioning, joins, snapshot, journal, handler-registry and scenario-runner decisions, and the merchant-order walkthrough was removed.
  - **Confirmed:** v1 content is merchant orders plus the food shortage. The tools shortage, transport shortage, and security/extortion assignments move to Later; this supersedes the "full trade-and-logistics set" first-release scope.
  - **Confirmed:** one simple steward per estate. This supersedes regional management, milestone wage renegotiation, capped skill growth, remote transfers, per-category weekly allowances with per-action maxima, policy copying, and risk-approach ranking.
  - **Confirmed:** visible hired caravans only. This supersedes hiring hubs, deadline-ordered queues, booking reservations, staged troops and animals, return parties, and the defensive reserve.
- **2026-12-07, open-question pass:**
  - **Confirmed:** buyer collection uses a visible buyer party. This supersedes the rescope's proposal of an instant handover with no party. If the party is defeated before handover, the buyer sends a replacement, and goods that were ready on time are not counted late.
  - **Confirmed:** stewards use only estate stock and production for orders. They never buy order goods from markets; the earlier routine-allowance purchase rule moves to Later.
  - **Confirmed:** up to two negotiation attempts. A failed Firm price ends the offer; the other approaches allow one retry at worse odds. This supersedes the one-attempt proposal.
  - **Confirmed:** a caravan leader adds their troops to the escort and avoids danger through Scouting. There are no other leader effects.
  - **Confirmed:** any game food item counts for relief, with a hearth-based target per affected village.
  - **Confirmed:** the business screen opens from the estate menu and a hotkey; the map button moves to Later.
  - **Confirmed** from the rescope proposals:
    - Buyer funds are not set aside.
    - The late branch is a choice between a discounted acceptance and cancelling, with no estate debt.
    - Caravans disband on arrival.
    - The hostile unrest party moves to Later.
  - **Still proposed:** voluntary cancellation terms, and all the numbers in this document.
