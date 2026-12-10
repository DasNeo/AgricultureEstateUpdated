using AgricultureEstate.Application;
using AgricultureEstate.Domain;
using AgricultureEstate.l18n;
using Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace AgricultureEstate
{
    /// <summary>
    /// Runs the estates over campaign time: hourly production and project progress; daily
    /// prisoner escapes, income collection, slave revolts and war seizure. Runs on the host only, for
    /// every owner, with each owner's hero for perks, gold and war (<see cref="EstatePlayers"/>).
    /// </summary>
    internal sealed class EstateSimulation
    {
        private readonly Func<IReadOnlyList<OwnerEstate>> _getEstates;
        private readonly Random rng;

        /// <summary>Every owner's estate whose village is known, read fresh for each step.</summary>
        private IEnumerable<OwnerEstate> Estates => _getEstates().Where(land => land.Village?.Settlement != null);

        /// <summary>Creates the simulation.</summary>
        /// <param name="getEstates">Returns every owner's estate; read on every tick because loading a save replaces them.</param>
        /// <param name="random">Source of all random rolls.</param>
        public EstateSimulation(Func<IReadOnlyList<OwnerEstate>> getEstates, Random random)
        {
            _getEstates = getEstates;
            rng = random;
        }

        /// <summary>
        /// Runs the daily steps in order: prisoner escapes, income collection, slave revolts,
        /// and seizure of land in villages at war with the player.
        /// </summary>
        public void DailyTick()
        {
            SlaveDeclineTick();
            CollectGoldTick();
            StartSlaveRebellionTick();
            RemoveInHostileTick();
        }

        /// <summary>Runs the hourly steps: prisoner production, then project progress.</summary>
        public void HourlyTick()
        {
            ProductionTick();
            ProjectProgressTick();
        }

        /// <summary>
        /// If "destroy plots on war" is on, seizes all land in villages whose owner is at war with the
        /// estate owner's faction (that of their current clan), refunds it with the owner's Insurance Plans
        /// / Rapid Development, and frees the estate's prisoners. Estates of owners whose hero is unknown
        /// are left alone.
        /// </summary>
        private void RemoveInHostileTick()
        {
            if (!Settings.Instance?.DestroyPlotsOnWar ?? false)
                return;
            
            foreach (OwnerEstate land in Estates)
            {
                Village? village = land.Village;
                IFaction? villageFaction = village?.Owner?.MapFaction;
                Hero? owner = EstatePlayers.HeroOf(land.OwnerId);
                if (village == null || villageFaction == null || owner?.MapFaction == null)
                    continue;
                if (!villageFaction.IsAtWarWith(owner.MapFaction) || (land.OwnedPlots <= 0 && land.OwnedUndevelopedPlots <= 0))
                    continue;

                EstateNotices.Show(land.OwnerId, "{=agricultureestate_land_lost_due_to_war}Your lands in the village of {SETTLEMENT_NAME} have been seized due to war with {WAR_TARGET}",
                    new KeyValuePair<string, string?>("SETTLEMENT_NAME", village.Name.ToString()),
                    new KeyValuePair<string, string?>("WAR_TARGET", villageFaction.Name.ToString()));

                SeizedLand seized = EstateComposition.CreateManagement(land).SeizeLand();
                if (owner.GetPerkValue(DefaultPerks.Trade.RapidDevelopment) || owner.GetPerkValue(DefaultPerks.Trade.InsurancePlans))
                {
                    int refund = EstateEconomy.CalculateWarRefund(seized.Plots, EstateConfiguration.PlotSellPrice)
                        + EstateEconomy.CalculateWarRefund(seized.UndevelopedPlots, EstateConfiguration.UndevelopedPlotSellPrice);
                    if (refund > 0)
                        GiveGoldAction.ApplyBetweenCharacters(null, owner, refund, false);
                }
                land.Prisoners = TroopRoster.CreateDummyTroopRoster();
            }
        }

        /// <summary>
        /// Returns the bandit clan of the hideout's region (the clan sharing its culture, as the game
        /// does for hideout spawns), else the looters, else any bandit clan.
        /// </summary>
        private static Clan? FindRevoltBanditClan(Hideout hideout) =>
            Clan.BanditFactions.FirstOrDefault(clan => clan.Culture == hideout.Settlement.Culture)
            ?? Clan.BanditFactions.FirstOrDefault(clan => clan.StringId == "looters")
            ?? Clan.BanditFactions.FirstOrDefault();

        /// <summary>
        /// For estates with 20+ prisoners, rolls the revolt risk; on a hit, up to 20 prisoners become
        /// a bandit party of the region's bandit clan that raids the village, and the player is told.
        /// </summary>
        private void StartSlaveRebellionTick()
        {
            foreach (OwnerEstate land in Estates)
            {
                Village village = land.Village!;
                if (land.Prisoners.TotalManCount >= 20 && EstateEconomy.IsChanceHit(rng.Next(1000), land.SlaveRevoltRisk))
                {
                    Hideout? hideout = SettlementHelper.FindNearestHideoutToSettlement(village.Settlement, MobileParty.NavigationType.Default);
                    Clan? banditClan = hideout == null ? null : FindRevoltBanditClan(hideout);
                    if (hideout == null || banditClan == null)
                        continue;
                    MobileParty banditParty = BanditPartyComponent.CreateBanditParty(
                        $"agricultureestate_slave_revolt_{village.Settlement.StringId}_{rng.Next()}", banditClan,
                        hideout, false, null, village.Settlement.Position);
                    banditParty.Party.SetCustomName(new TextObject("{=agricultureestate_slave_revolt_party_name}{VILLAGE_NAME} Slave Revolt")
                        .SetTextVariable("VILLAGE_NAME", village.Name));
                    banditParty.InitializeMobilePartyAroundPosition(new TroopRoster(banditParty.Party), new TroopRoster(banditParty.Party), village.Settlement.Position, 1f, 0.0f);
                    banditParty.IsVisible = true;
                    while (banditParty.MemberRoster.TotalManCount < 20 && land.Prisoners.TotalManCount > 0)
                    {
                        CharacterObject character = TaleWorlds.Core.Extensions.GetRandomElement<TroopRosterElement>(land.Prisoners.GetTroopRoster()).Character;
                        land.Prisoners.AddToCounts(character, -1, false, 0, 0, true, -1);
                        banditParty.MemberRoster.AddToCounts(character, 1, false, 0, 0, true, -1);
                    }
                    // The local player gets a pop-up; a Coop guest owner gets a message from the host.
                    if (EstatePlayers.IsLocal(land.OwnerId))
                        InformationManager.ShowInquiry(new InquiryData(new TextObject("{=agricultureestate_slave_revolt_title}Slave Revolt").ToString(),
                            Localization.SetTextVariables("{=agricultureestate_slave_revolt_description}The slaves at your estate in the village of {SETTLEMENT_NAME} have revolted.",
                            new KeyValuePair<string, string?>("SETTLEMENT_NAME", village.Name.ToString())).ToString(),
                            true, false, new TextObject("{=agricultureestate_slave_revolt_button_text}Not Good").ToString(), "", null, null), false);
                    else
                        EstateNotices.Show(land.OwnerId, "{=agricultureestate_slave_revolt_description}The slaves at your estate in the village of {SETTLEMENT_NAME} have revolted.",
                            new KeyValuePair<string, string?>("SETTLEMENT_NAME", village.Name.ToString()));
                    
                    banditParty.SetMoveRaidSettlement(village.Settlement, MobileParty.NavigationType.Default, false);
                }
            }
        }

        /// <summary>
        /// Advances every estate's project by one hour; a finished Land Clearance adds 30 hearths
        /// with the owner's Foreman perk.
        /// </summary>
        private void ProjectProgressTick()
        {
            foreach (OwnerEstate land in Estates)
            {
                if (EstateComposition.CreateManagement(land).AdvanceProject(EstateConfiguration.ProjectDurationHours)
                    && (EstatePlayers.HeroOf(land.OwnerId)?.GetPerkValue(DefaultPerks.Engineering.Foreman) ?? false))
                    land.Village!.Hearth += 30f;
            }
        }
        /// <summary>
        /// Records each estate's income for the day (production sales plus rent) and resets its
        /// sales counter. The money itself is paid through the clan income (<see cref="ClanFiancePatch"/>).
        /// </summary>
        private void CollectGoldTick()
        {
            foreach (OwnerEstate land in Estates)
            {
                float rent = EstateIncome.CalculateRent(land);
                land.LastDayIncome = land.Gold + (int)rent;
                land.LastDaySales = land.Gold;
                land.Gold = 0;
            }
        }

        /// <summary>Applies daily prisoner escapes to estates in villages that are not raided or looted.</summary>
        private void SlaveDeclineTick()
        {
            foreach (OwnerEstate land in Estates)
            {
                Village village = land.Village!;
                if (land.Prisoners.TotalManCount > 0 && village.VillageState != Village.VillageStates.BeingRaided && village.VillageState != Village.VillageStates.Looted)
                    SlaveDecline(land);
            }
        }

        /// <summary>Rolls each prisoner's escape chance once and removes those who escape.</summary>
        private void SlaveDecline(OwnerEstate land)
        {
            if (Settings.Instance?.SlaveDeclineModifier == 0)
                return;
            float declineRate = land.SlaveDeclineRate();
            foreach (TroopRosterElement troopRosterElement in land.Prisoners.GetTroopRoster())
            {
                if (troopRosterElement.Character == null)
                    continue;
                for (int index = 0; index < troopRosterElement.Number; ++index)
                {
                    if (EstateEconomy.IsChanceHit(rng.Next(1000), declineRate))
                        land.Prisoners.AddToCounts(troopRosterElement.Character, -1, false, 0, 0, true, -1);
                }
            }
        }

        /// <summary>
        /// Has prisoners produce each of the village's goods for one hour, with the perk bonuses from
        /// <see cref="EstateProduction.CalculateMultiplier"/>. Pauses while the village is raided or looted
        /// or the stockpile is full (see <see cref="EstateProduction.IsProducing"/>).
        /// Errors are reported in-game per village instead of stopping the tick.
        /// </summary>
        private void ProductionTick()
        {
            foreach (OwnerEstate land in Estates)
            {
                Village village = land.Village!;
                ItemObject? productionItem = null;
                try
                {
                    bool raidedOrLooted = village.VillageState == Village.VillageStates.BeingRaided || village.VillageState == Village.VillageStates.Looted;
                    if (EstateProduction.IsProducing(land.Prisoners.TotalManCount, raidedOrLooted, EstateOutput.CountStored(land), land.StorageCapacity, land.SellToMarket))
                    {
                        float multiplier = EstateOutput.CalculateMultiplier(village, EstatePlayers.HeroOf(land.OwnerId));
                        MobileParty? ownerParty = EstatePlayers.PartyOf(land.OwnerId);
                        foreach ((ItemObject, float) production in village.VillageType.Productions)
                        {
                            productionItem = production.Item1;
                            Produce(land.Prisoners.TotalManCount, production.Item1, EstateProduction.CalculateHourlyChance(production.Item2, multiplier), land, ownerParty);
                        }
                    }
                }
                catch (Exception ex)
                {
                    EstateLog.Error("Hourly production failed. "
                        + $"Village: {village?.Name} ({village?.Settlement?.StringId}); "
                        + $"VillageType: {village?.VillageType}; Item: {productionItem?.StringId ?? "none"}; "
                        + $"Prisoners: {land.Prisoners.TotalManCount}; SellToMarket: {land.SellToMarket}; "
                        + $"SlaveProductionScale: {EstateConfiguration.SlaveProductionScale}", ex);
                }
            }
        }

        /// <summary>
        /// Rolls one unit of <paramref name="item"/> per prisoner. Produced goods go to the village
        /// market (adding their price to the estate's sales) or to the stockpile until it is full.
        /// Each unit gives the owner's party Trade experience and is priced as if that party sold it.
        /// </summary>
        /// <param name="slaves">Prisoners working the estate.</param>
        /// <param name="item">The good to produce.</param>
        /// <param name="productionChance">Chance per prisoner, out of 10000 divided by the production scale setting.</param>
        /// <param name="land">The estate producing.</param>
        /// <param name="ownerParty">The owner's party; null if unknown, which falls back to the main party's prices and gives no experience.</param>
        private void Produce(int slaves, ItemObject item, float productionChance, OwnerEstate land, MobileParty? ownerParty)
        {
            int stored = EstateOutput.CountStored(land);
            if (stored >= land.StorageCapacity && !land.SellToMarket)
                return;
            for (int index = 0; index < slaves; ++index)
            {
                if (productionChance > rng.Next((int)(10000.0 / EstateConfiguration.SlaveProductionScale)))
                {
                    MobileParty priceParty = ownerParty ?? MobileParty.MainParty;
                    int price = land.Village?.MarketData.GetPrice(item, priceParty, true, priceParty.Party) ?? 0;
                    if (land.SellToMarket)
                    {
                        land.Village?.Settlement.ItemRoster.AddToCounts(item, 1);
                        land.Gold += price;
                    }
                    else
                    {
                        // Re-check per unit so one hour of production cannot overshoot the storehouse.
                        if (stored >= land.StorageCapacity)
                            return;
                        land.Stockpile.AddToCounts(item, 1);
                        ++stored;
                    }
                    if (ownerParty != null)
                        SkillLevelingManager.OnTradeProfitMade(ownerParty.Party, Math.Max(1, price / 10));
                }
            }
        }

    }
}
