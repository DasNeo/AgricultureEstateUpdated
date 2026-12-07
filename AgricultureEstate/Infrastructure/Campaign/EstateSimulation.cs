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
    /// prisoner escapes, income collection, slave revolts and war seizure.
    /// </summary>
    internal sealed class EstateSimulation
    {
        private readonly Func<Dictionary<Settlement, VillageLand>> _getEstates;
        private readonly Random rng;
        private Dictionary<Settlement, VillageLand> VillageLands => _getEstates();
        private int LastDayTotalSales;

        /// <summary>Creates the simulation.</summary>
        /// <param name="getEstates">Returns the current estates; read on every tick because loading a save replaces the dictionary.</param>
        /// <param name="random">Source of all random rolls.</param>
        public EstateSimulation(Func<Dictionary<Settlement, VillageLand>> getEstates, Random random)
        {
            _getEstates = getEstates;
            rng = random;
        }

        /// <summary>
        /// Runs the daily steps in order: prisoner escapes, income collection, slave revolts,
        /// and seizure of land in villages at war with the player.
        /// </summary>
        /// <returns>Production sales collected from all estates today.</returns>
        public int DailyTick()
        {
            SlaveDeclineTick();
            CollectGoldTick();
            StartSlaveRebellionTick();
            RemoveInHostileTick();
            return LastDayTotalSales;
        }

        /// <summary>Runs the hourly steps: prisoner production, then project progress.</summary>
        public void HourlyTick()
        {
            ProductionTick();
            ProjectProgressTick();
        }

        /// <summary>
        /// If "destroy plots on war" is on, seizes all land in villages whose owner is at war with the
        /// player, refunds it with Insurance Plans / Rapid Development, and frees the estate's prisoners.
        /// </summary>
        private void RemoveInHostileTick()
        {
            if (!Settings.Instance?.DestroyPlotsOnWar ?? false)
                return;
            
            foreach (KeyValuePair<Settlement, VillageLand> entry in VillageLands)
            {
                Village? village = entry.Key.Village;
                VillageLand land = entry.Value;
                IFaction? ownerFaction = village?.Owner?.MapFaction;
                if (village == null || ownerFaction == null || Hero.MainHero.MapFaction == null)
                    continue;
                if (!ownerFaction.IsAtWarWith(Hero.MainHero.MapFaction) || (land.OwnedPlots <= 0 && land.OwnedUndevelopedPlots <= 0))
                    continue;

                InformationManager.DisplayMessage(new InformationMessage(
                    Localization.SetTextVariables("{=agricultureestate_land_lost_due_to_war}Your lands in the village of {SETTLEMENT_NAME} has been siezed due to war with {WAR_TARGET}",
                    new KeyValuePair<string, string?>("SETTLEMENT_NAME", village.Name.ToString()),
                    new KeyValuePair<string, string?>("WAR_TARGET", ownerFaction.Name.ToString())).ToString()));

                SeizedLand seized = EstateComposition.CreateManagement(land).SeizeLand();
                if (Hero.MainHero.GetPerkValue(DefaultPerks.Trade.RapidDevelopment) || Hero.MainHero.GetPerkValue(DefaultPerks.Trade.InsurancePlans))
                {
                    int refund = EstateEconomy.CalculateWarRefund(seized.Plots, EstateConfiguration.PlotSellPrice)
                        + EstateEconomy.CalculateWarRefund(seized.UndevelopedPlots, EstateConfiguration.UndevelopedPlotSellPrice);
                    if (refund > 0)
                        GiveGoldAction.ApplyBetweenCharacters(null, Hero.MainHero, refund, false);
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
            foreach (KeyValuePair<Settlement, VillageLand> villageLand1 in VillageLands)
            {
                Village village = villageLand1.Key.Village;
                VillageLand villageLand2 = villageLand1.Value;
                if (villageLand2.Prisoners.TotalManCount >= 20 && EstateEconomy.IsChanceHit(rng.Next(1000), villageLand2.SlaveRevoltRisk))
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
                    while (banditParty.MemberRoster.TotalManCount < 20 && villageLand2.Prisoners.TotalManCount > 0)
                    {
                        CharacterObject character = TaleWorlds.Core.Extensions.GetRandomElement<TroopRosterElement>(villageLand2.Prisoners.GetTroopRoster()).Character;
                        villageLand2.Prisoners.AddToCounts(character, -1, false, 0, 0, true, -1);
                        banditParty.MemberRoster.AddToCounts(character, 1, false, 0, 0, true, -1);
                    }
                    InformationManager.ShowInquiry(new InquiryData(new TextObject("{=agricultureestate_slave_revolt_title}Slave Revolt").ToString(),
                        Localization.SetTextVariables("{=agricultureestate_slave_revolt_description}The slave at your estate in the village of {SETTLEMENT_NAME} have revolted.",
                        new KeyValuePair<string, string?>("SETTLEMENT_NAME", village.Name.ToString())).ToString(),
                        true, false, new TextObject("{=agricultureestate_slave_revolt_button_text}Not Good").ToString(), "", null, null), false);
                    
                    banditParty.SetMoveRaidSettlement(village.Settlement, MobileParty.NavigationType.Default, false);
                }
            }
        }

        /// <summary>
        /// Advances every estate's project by one hour; a finished Land Clearance adds 30 hearths
        /// with the Foreman perk.
        /// </summary>
        private void ProjectProgressTick()
        {
            foreach (var entry in VillageLands)
            {
                if (EstateComposition.CreateManagement(entry.Value).AdvanceProject(EstateConfiguration.ProjectDurationHours)
                    && Hero.MainHero.GetPerkValue(DefaultPerks.Engineering.Foreman))
                    entry.Key.Village.Hearth += 30f;
            }
        }
        /// <summary>
        /// Records each estate's income for the day (production sales plus rent) and resets its
        /// sales counter. The money itself is paid through the clan income (<see cref="ClanFiancePatch"/>).
        /// </summary>
        private void CollectGoldTick()
        {
            LastDayTotalSales = 0;
            foreach (KeyValuePair<Settlement, VillageLand> villageLand1 in VillageLands)
            {
                Village village = villageLand1.Key.Village;
                VillageLand villageLand2 = villageLand1.Value;
                float num1 = EstateIncome.CalculateRent(villageLand2);
                villageLand2.LastDayIncome = villageLand2.Gold + (int)num1;
                villageLand2.LastDaySales = villageLand2.Gold;
                LastDayTotalSales += villageLand2.Gold;
                villageLand2.Gold = 0;
            }
        }

        /// <summary>Applies daily prisoner escapes to estates in villages that are not raided or looted.</summary>
        private void SlaveDeclineTick()
        {
            foreach (KeyValuePair<Settlement, VillageLand> villageLand in VillageLands)
            {
                Village village = villageLand.Key.Village;
                VillageLand land = villageLand.Value;
                if (land.Prisoners.TotalManCount > 0 && village.VillageState != Village.VillageStates.BeingRaided && village.VillageState != Village.VillageStates.Looted)
                    SlaveDecline(land);
            }
        }

        /// <summary>Rolls each prisoner's escape chance once and removes those who escape.</summary>
        private void SlaveDecline(VillageLand land)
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
        /// Has prisoners produce each of the village's goods for one hour, with the Granary Accountant,
        /// Tradeyard Foreman and Breeder perk bonuses. Pauses while the village is raided or looted.
        /// Errors are reported in-game per village instead of stopping the tick.
        /// </summary>
        private void ProductionTick()
        {
            foreach (KeyValuePair<Settlement, VillageLand> villageLand in VillageLands)
            {
                Village village = villageLand.Key.Village;
                VillageLand land = villageLand.Value;
                ItemObject? productionItem = null;
                try
                {
                    if (land.Prisoners.TotalManCount > 0 && village.VillageState != Village.VillageStates.BeingRaided && village.VillageState != Village.VillageStates.Looted)
                    {
                        foreach ((ItemObject, float) production in (IEnumerable<(ItemObject, float)>)village.VillageType.Productions)
                        {
                            productionItem = production.Item1;
                            float productionChance = production.Item2 * 10f;
                            if ((village.VillageType.PrimaryProduction == MBObjectManager.Instance.GetObject<ItemObject>("grain") || village.VillageType.PrimaryProduction == MBObjectManager.Instance.GetObject<ItemObject>("olives") || village.VillageType.PrimaryProduction == MBObjectManager.Instance.GetObject<ItemObject>("fish") || village.VillageType.PrimaryProduction == MBObjectManager.Instance.GetObject<ItemObject>("date_fruit")) && Hero.MainHero.GetPerkValue(DefaultPerks.Trade.GranaryAccountant))
                                Produce(land.Prisoners.TotalManCount, production.Item1, 1.2f * productionChance, land);
                            else if ((village.VillageType.PrimaryProduction == MBObjectManager.Instance.GetObject<ItemObject>("clay") || village.VillageType.PrimaryProduction == MBObjectManager.Instance.GetObject<ItemObject>("iron") || village.VillageType.PrimaryProduction == MBObjectManager.Instance.GetObject<ItemObject>("cotton") || village.VillageType.PrimaryProduction == MBObjectManager.Instance.GetObject<ItemObject>("silver")) && Hero.MainHero.GetPerkValue(DefaultPerks.Trade.TradeyardForeman))
                                Produce(land.Prisoners.TotalManCount, production.Item1, 1.2f * productionChance, land);
                            else if (village.VillageType.PrimaryProduction.Type == ItemObject.ItemTypeEnum.Horse && Hero.MainHero.GetPerkValue(DefaultPerks.Riding.Breeder))
                                Produce(land.Prisoners.TotalManCount, production.Item1, 1.1f * productionChance, land);
                            else
                                Produce(land.Prisoners.TotalManCount, production.Item1, productionChance, land);
                        }
                    }
                }
                catch (Exception ex)
                {
                    string diagnostic = $"[AgricultureEstate] Hourly production failed. "
                        + $"Village: {village?.Name} ({villageLand.Key.StringId}); "
                        + $"VillageType: {village?.VillageType}; Item: {productionItem?.StringId ?? "none"}; "
                        + $"Prisoners: {land.Prisoners?.TotalManCount}; SellToMarket: {land.SellToMarket}; "
                        + $"SlaveProductionScale: {EstateConfiguration.SlaveProductionScale}{Environment.NewLine}{ex}";
                    InformationManager.DisplayMessage(new InformationMessage(diagnostic));
                    Console.WriteLine(diagnostic);
                }
            }
        }

        /// <summary>
        /// Rolls one unit of <paramref name="item"/> per prisoner. Produced goods go to the village
        /// market (adding their price to the estate's sales) or to the stockpile until it is full.
        /// Each unit gives the player Trade experience.
        /// </summary>
        /// <param name="slaves">Prisoners working the estate.</param>
        /// <param name="item">The good to produce.</param>
        /// <param name="productionChance">Chance per prisoner, out of 10000 divided by the production scale setting.</param>
        /// <param name="land">The estate producing.</param>
        private void Produce(int slaves, ItemObject item, float productionChance, VillageLand land)
        {
            int stored = 0;
            foreach (ItemRosterElement itemRosterElement in land.Stockpile)
                stored += itemRosterElement.Amount;
            if (stored >= land.StorageCapacity && !land.SellToMarket)
                return;
            for (int index = 0; index < slaves; ++index)
            {
                if ((double)productionChance > rng.Next((int)(10000.0 / EstateConfiguration.SlaveProductionScale)))
                {
                    int price = land.Village?.MarketData.GetPrice(item, MobileParty.MainParty, true, PartyBase.MainParty) ?? 0;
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
                    if (MobileParty.MainParty != null)
                        SkillLevelingManager.OnTradeProfitMade(MobileParty.MainParty.Party, Math.Max(1, price / 10));
                }
            }
        }

    }
}
