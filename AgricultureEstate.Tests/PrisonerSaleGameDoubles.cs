// Minimal doubles for the linked sale prefixes. No game binaries are loaded by the unit tests.
using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;

namespace AgricultureEstate
{
    // Every owner's estate per village, in the order added.
    internal sealed class EstateTable : List<KeyValuePair<Settlement, OwnerEstate>>
    {
        public void Add(Settlement settlement, OwnerEstate land) => Add(new KeyValuePair<Settlement, OwnerEstate>(settlement, land));
    }
    internal static class AgricultureEstateBehavior
    {
        public static readonly EstateTable Estates = new EstateTable();
        public static string LocalOwnerId => "host";
        public static IEnumerable<OwnerEstate> OwnedBy(string ownerId) =>
            Estates.Select(pair => pair.Value).Where(estate => estate.OwnerId == ownerId);
        public static IReadOnlyList<OwnerEstate> EstatesIn(Settlement settlement) =>
            Estates.Where(pair => pair.Key == settlement).Select(pair => pair.Value).ToList();
    }
    // Owner IDs other than "host" map to the heroes registered here, like Coop guests.
    internal static class EstatePlayers
    {
        public static readonly Dictionary<string, Hero> Guests = new Dictionary<string, Hero>();
        public static Hero? HeroOf(string ownerId) =>
            ownerId == "host" ? Hero.MainHero : Guests.TryGetValue(ownerId, out Hero hero) ? hero : null;
        public static Clan? ClanOf(string ownerId) => HeroOf(ownerId)?.Clan;
        public static bool IsPlayerHero(Hero? hero) => hero != null && (hero == Hero.MainHero || Guests.ContainsValue(hero));
        public static bool IsPlayerParty(MobileParty? party) => party != null && party == MobileParty.MainParty;
    }
    internal static class EstateNotices
    {
        public static readonly List<(string OwnerId, string Template)> Shown = new List<(string, string)>();
        public static void Show(string ownerId, string template, params KeyValuePair<string, string?>[] variables) =>
            Shown.Add((ownerId, template));
    }
    internal static class CoopIntegration { public static bool IsGuest; }
    internal sealed class OwnerEstate
    {
        public string OwnerId = "host";
        public bool BuySlaves;
        public int OwnedPlots;
        public int OwnedUndevelopedPlots;
        public TroopRoster Prisoners = new TroopRoster();
    }
    internal static class EstateConfiguration { public static bool AllowAllPrisonersAsSlaves; }
}
namespace AgricultureEstate.l18n
{
    internal static class Localization
    {
        public static string SetTextVariables(string text, params KeyValuePair<string, string?>[] variables) => text;
    }
}
namespace TaleWorlds.CampaignSystem
{
    internal enum Occupation { None, Bandit }
    internal sealed class CharacterObject { public bool IsHero; public Occupation Occupation; }
    internal sealed class Clan { }
    internal sealed class Hero
    {
        public static Hero MainHero = new Hero();
        public int Gold;
        public string Name = "Seller";
        public Clan? Clan;
        public HashSet<object> Perks = new HashSet<object>();
        public bool GetPerkValue(object perk) => Perks.Contains(perk);
    }
    internal sealed class Campaign
    {
        public static readonly Campaign Current = new Campaign();
        public readonly GameModels Models = new GameModels();
    }
    internal sealed class GameModels { public readonly RansomModel RansomValueCalculationModel = new RansomModel(); }
    internal sealed class RansomModel { public int PrisonerRansomValue(CharacterObject character, Hero hero) => 10; }
}
namespace TaleWorlds.CampaignSystem.CharacterDevelopment
{
    internal static class DefaultPerks
    {
        internal static class Roguery { public static readonly object Manhunter = new object(); }
        internal static class Steward { public static readonly object ForcedLabor = new object(); }
    }
}
namespace TaleWorlds.CampaignSystem.Party
{
    internal sealed class MobileParty
    {
        public static readonly MobileParty MainParty = new MobileParty();
        public Settlement CurrentSettlement = null!;
        public Clan? ActualClan;
        public TroopRoster PrisonRoster = new TroopRoster();
    }
    internal sealed class PartyBase
    {
        public MobileParty MobileParty = null!;
        public Hero LeaderHero = null!;
        public TroopRoster PrisonRoster = new TroopRoster();
    }
}
namespace TaleWorlds.CampaignSystem.Roster
{
    internal sealed class TroopRosterElement
    {
        public CharacterObject Character = null!;
        public int Number;
    }
    internal sealed class TroopRoster
    {
        private readonly Dictionary<CharacterObject, int> _counts = new Dictionary<CharacterObject, int>();
        public int TotalManCount => _counts.Values.Sum();
        public static TroopRoster CreateDummyTroopRoster() => new TroopRoster();
        public int GetTroopCount(CharacterObject character) => _counts.TryGetValue(character, out int count) ? count : 0;
        public void AddToCounts(CharacterObject character, int count, bool a = false, int b = 0, int c = 0, bool d = true, int e = -1)
        {
            int total = GetTroopCount(character) + count;
            if (total < 0) throw new InvalidOperationException("Prisoner removed twice.");
            if (total == 0) _counts.Remove(character);
            else _counts[character] = total;
        }
        public IEnumerable<TroopRosterElement> GetTroopRoster() => _counts.Select(pair => new TroopRosterElement { Character = pair.Key, Number = pair.Value }).ToArray();
        public TroopRoster CloneRosterData()
        {
            var clone = new TroopRoster();
            foreach (var pair in _counts) clone.AddToCounts(pair.Key, pair.Value);
            return clone;
        }
    }
}
namespace TaleWorlds.CampaignSystem.Settlements
{
    internal sealed class Settlement
    {
        public bool IsTown;
        public bool IsCastle { get; set; }
        public string Name = "Town";
        public List<Village> BoundVillages = new List<Village>();
    }
    internal sealed class Village { public Settlement Settlement = null!; public string Name = "Village"; }
}
namespace TaleWorlds.CampaignSystem.Actions
{
    internal static class SellPrisonersAction { }
    internal static class GiveGoldAction
    {
        public static void ApplyBetweenCharacters(Hero from, Hero to, int gold, bool notify)
        {
            from.Gold -= gold;
            to.Gold += gold;
        }
    }
}
namespace TaleWorlds.Library
{
    internal sealed class InformationMessage { public InformationMessage(string text) { } }
    internal static class InformationManager { public static void DisplayMessage(InformationMessage message) { } }
}
