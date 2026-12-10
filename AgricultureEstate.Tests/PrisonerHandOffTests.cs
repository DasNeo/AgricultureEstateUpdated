using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using Xunit;

namespace AgricultureEstate.Tests
{
    // Village-entry hand-off (AgricultureEstateBehavior.OnSettlementEntered) over game doubles.
    [Collection(GameStaticsCollection.Name)]
    public class PrisonerHandOffTests
    {
        private readonly Clan _playerClan = new Clan();
        private readonly CharacterObject _bandit = new CharacterObject { Occupation = Occupation.Bandit };
        private readonly Settlement _village = new Settlement();
        private readonly OwnerEstate _land = new OwnerEstate { OwnedPlots = 1 };
        private readonly Hero _lord = new Hero { Name = "Lord" };
        private readonly MobileParty _party = new MobileParty();

        public PrisonerHandOffTests()
        {
            Hero.MainHero = new Hero { Gold = 1000, Clan = _playerClan };
            EstateConfiguration.AllowAllPrisonersAsSlaves = false;
            EstatePlayers.Guests.Clear();
            EstateNotices.Shown.Clear();
            CoopIntegration.IsGuest = false;
            AgricultureEstateBehavior.Estates.Clear();
            AgricultureEstateBehavior.Estates.Add(_village, _land);
        }

        [Fact]
        public void ClanLordHandsOverEligiblePrisonersForFreeUpToCapacity()
        {
            _party.ActualClan = _playerClan;
            _land.Prisoners.AddToCounts(_bandit, 7);
            _party.PrisonRoster.AddToCounts(_bandit, 5);

            Enter(_lord);

            Assert.Equal(10, _land.Prisoners.TotalManCount);
            Assert.Equal(2, _party.PrisonRoster.TotalManCount);
            Assert.Equal(1000, Hero.MainHero.Gold);
        }

        [Fact]
        public void ClanLordKeepsHeroesAndNonBandits()
        {
            _party.ActualClan = _playerClan;
            var regular = new CharacterObject();
            var hero = new CharacterObject { IsHero = true, Occupation = Occupation.Bandit };
            _party.PrisonRoster.AddToCounts(regular, 1);
            _party.PrisonRoster.AddToCounts(hero, 1);

            Enter(_lord);
            Assert.Equal(0, _land.Prisoners.TotalManCount);

            EstateConfiguration.AllowAllPrisonersAsSlaves = true;
            Enter(_lord);
            Assert.Equal(1, _land.Prisoners.GetTroopCount(regular));
            Assert.Equal(0, _land.Prisoners.GetTroopCount(hero));
        }

        [Fact]
        public void ForcedLaborLetsClanLordsAndSellersHandOverNonBandits()
        {
            var regular = new CharacterObject();
            _party.ActualClan = _playerClan;
            _party.PrisonRoster.AddToCounts(regular, 2);
            Hero.MainHero.Perks.Add(TaleWorlds.CampaignSystem.CharacterDevelopment.DefaultPerks.Steward.ForcedLabor);

            Enter(_lord);
            Assert.Equal(2, _land.Prisoners.GetTroopCount(regular));

            _party.ActualClan = null;
            _land.BuySlaves = true;
            _party.PrisonRoster.AddToCounts(regular, 1);
            Enter(_lord);
            Assert.Equal(3, _land.Prisoners.GetTroopCount(regular));
        }

        [Fact]
        public void OtherLordSellsOnlyWhenBuySlavesIsOn()
        {
            _party.PrisonRoster.AddToCounts(_bandit, 3);

            Enter(_lord);
            Assert.Equal(0, _land.Prisoners.TotalManCount);

            _land.BuySlaves = true;
            Enter(_lord);
            Assert.Equal(3, _land.Prisoners.TotalManCount);
            Assert.Equal(970, Hero.MainHero.Gold);
            Assert.Equal(30, _lord.Gold);
        }

        [Fact]
        public void OtherLordSaleStopsWhenPlayerRunsOutOfGold()
        {
            _land.BuySlaves = true;
            Hero.MainHero.Gold = 25;
            _party.PrisonRoster.AddToCounts(_bandit, 5);

            Enter(_lord);

            Assert.Equal(2, _land.Prisoners.TotalManCount);
            Assert.Equal(3, _party.PrisonRoster.TotalManCount);
            Assert.Equal(5, Hero.MainHero.Gold);
        }

        [Fact]
        public void PlayerPartyLeaderlessPartiesAndVillagesWithoutEstateAreSkipped()
        {
            _party.ActualClan = _playerClan;
            _land.BuySlaves = true;
            _party.PrisonRoster.AddToCounts(_bandit, 3);

            Enter(Hero.MainHero);
            Enter(null);
            EstatePrisonerTransfer.OnPartyEnteredVillage(_party, new Settlement(), _lord);
            EstatePrisonerTransfer.OnPartyEnteredVillage(null, _village, _lord);

            Assert.Equal(0, _land.Prisoners.TotalManCount);
            Assert.Equal(3, _party.PrisonRoster.TotalManCount);
        }

        [Fact]
        public void FullEstateTakesNothing()
        {
            _party.ActualClan = _playerClan;
            _land.Prisoners.AddToCounts(_bandit, 12);
            _party.PrisonRoster.AddToCounts(_bandit, 3);

            Enter(_lord);

            Assert.Equal(0, EstatePrisonerTransfer.FreeCapacity(_land));
            Assert.Equal(3, _party.PrisonRoster.TotalManCount);
        }

        [Fact]
        public void LordsHandOverToTheOwnerOfTheirOwnClanAndSellToOthers()
        {
            var guestClan = new Clan();
            var guest = new Hero { Gold = 100, Clan = guestClan };
            EstatePlayers.Guests.Add("guest", guest);
            var guestLand = new OwnerEstate { OwnerId = "guest", OwnedPlots = 1, BuySlaves = true };
            AgricultureEstateBehavior.Estates.Add(_village, guestLand);
            _party.ActualClan = guestClan;
            _party.PrisonRoster.AddToCounts(_bandit, 4);

            Enter(_lord);

            // The host's estate doesn't buy (Buy Slaves off); the guest's clan lord hands over for free.
            Assert.Equal(0, _land.Prisoners.TotalManCount);
            Assert.Equal(4, guestLand.Prisoners.TotalManCount);
            Assert.Equal(100, guest.Gold);
            Assert.Equal("guest", Assert.Single(EstateNotices.Shown).OwnerId);
        }

        [Fact]
        public void GuestPlayersPartiesAreSkippedLikeTheMainHeros()
        {
            var guest = new Hero { Clan = _playerClan };
            EstatePlayers.Guests.Add("guest", guest);
            _party.ActualClan = _playerClan;
            _party.PrisonRoster.AddToCounts(_bandit, 3);

            Enter(guest);

            Assert.Equal(0, _land.Prisoners.TotalManCount);
        }

        [Fact]
        public void ForcedLaborOfTheEstatesOwnerDecides()
        {
            var regular = new CharacterObject();
            var guest = new Hero { Clan = _playerClan };
            guest.Perks.Add(TaleWorlds.CampaignSystem.CharacterDevelopment.DefaultPerks.Steward.ForcedLabor);
            EstatePlayers.Guests.Add("guest", guest);
            _land.OwnerId = "guest";
            _party.ActualClan = _playerClan;
            _party.PrisonRoster.AddToCounts(regular, 2);

            Enter(_lord);

            Assert.Equal(2, _land.Prisoners.GetTroopCount(regular));
        }

        private void Enter(Hero? hero) => EstatePrisonerTransfer.OnPartyEnteredVillage(_party, _village, hero);
    }
}
