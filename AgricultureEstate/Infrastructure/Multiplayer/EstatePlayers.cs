using AgricultureEstate.Domain;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;

namespace AgricultureEstate
{
    /// <summary>
    /// Maps estate owner IDs (<see cref="EstateOwners"/>) to the heroes playing them: <see cref="EstateOwners.Host"/>
    /// is the campaign's main hero; any other ID is a Coop guest's controller ID, looked up through Coop.
    /// Perks, skills, gold, income and war all use the owner's hero, never simply <see cref="Hero.MainHero"/>.
    /// </summary>
    internal static class EstatePlayers
    {
        /// <summary>
        /// The owner ID of the player on this machine: <see cref="EstateOwners.Host"/> in single player and
        /// for the Coop host, the controller ID for a Coop guest, or null for a guest Coop has no ID for
        /// (estate actions are refused then).
        /// </summary>
        public static string? LocalOwnerId
        {
            get
            {
                if (!CoopIntegration.IsGuest)
                    return EstateOwners.Host;
                string? id = CoopIntegration.Bridge?.LocalControllerId;
                // Coop names the host "Server"; a guest never has that ID or ours for the host.
                return string.IsNullOrEmpty(id) || id == EstateOwners.Host || id == "Server" ? null : id;
            }
        }

        /// <summary>Whether <paramref name="ownerId"/> is the player on this machine.</summary>
        public static bool IsLocal(string ownerId) => ownerId == LocalOwnerId;

        // Hero.MainHero throws if the campaign has no player character, which a Coop server may not have.
        private static Hero? MainHero => CharacterObject.PlayerCharacter?.HeroObject;

        /// <summary>
        /// Returns the hero playing an owner now: the main hero for the local player, else the Coop player's
        /// current hero. Null if the owner isn't known to Coop (for example a guest removed from the session).
        /// </summary>
        public static Hero? HeroOf(string ownerId)
        {
            if (IsLocal(ownerId))
                return MainHero;
            if (ownerId == EstateOwners.Host || CoopIntegration.Bridge == null)
                return null;
            return CoopIntegration.Bridge.TryGetHero(ownerId, out Hero hero) ? hero : null;
        }

        /// <summary>Returns the owner's current clan, which estate income is paid to.</summary>
        public static Clan? ClanOf(string ownerId) => HeroOf(ownerId)?.Clan;

        /// <summary>
        /// Returns the party of the owner's hero, used for prisoner and goods transfers and prices. Null if they
        /// have none, as for the main hero on a Coop server, where Coop removes the main party.
        /// </summary>
        public static MobileParty? PartyOf(string ownerId)
        {
            if (IsLocal(ownerId))
                return CoopSession.IsServer ? null : MobileParty.MainParty;
            return HeroOf(ownerId)?.PartyBelongedTo;
        }

        /// <summary>Whether a human player controls this hero: the main hero or a Coop guest's.</summary>
        public static bool IsPlayerHero(Hero? hero) =>
            hero != null && (hero == MainHero
                || (CoopIntegration.Bridge?.TryGetControllerId(hero, out _) ?? false));

        /// <summary>Whether a human player leads this party.</summary>
        public static bool IsPlayerParty(MobileParty? party) =>
            party != null && (party == MobileParty.MainParty || IsPlayerHero(party.LeaderHero));
    }
}
