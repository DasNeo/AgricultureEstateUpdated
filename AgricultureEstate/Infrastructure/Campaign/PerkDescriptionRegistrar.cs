using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace AgricultureEstate
{
    /// <summary>
    /// Appends the mod's estate effects to the in-game descriptions of the perks it uses.
    /// </summary>
    internal static class PerkDescriptionRegistrar
    {
        private static readonly FieldInfo? DescriptionField =
            typeof(PropertyObject).GetField("_description", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo? PrimaryDescriptionSetter =
            typeof(PerkObject).GetProperty(nameof(PerkObject.PrimaryDescription))?.GetSetMethod(true);

        /// <summary>
        /// Adds the estate text to each affected perk. Runs when a campaign session launches, after the
        /// perks are initialized; a perk that already carries the text is skipped.
        /// </summary>
        public static void Register()
        {
            AddPerkDescription(DefaultPerks.Riding.MountedPatrols, new TextObject("{=agricultureestate_perk_mountedpatrols}Agriculture Estate : Slave escape chance reduced by 20%").ToString());
            AddPerkDescription(DefaultPerks.Steward.ForcedLabor, new TextObject("{=agricultureestate_perk_forcedlabor}Agriculture Estate : Allows use of non bandit prisoners for slave labor").ToString());
            AddPerkDescription(DefaultPerks.Roguery.Manhunter, new TextObject("{=agricultureestate_perk_slavetrader}Agriculture Estate : Estates buy slaves at 20% reduced cost").ToString());
            AddPerkDescription(DefaultPerks.Trade.InsurancePlans, new TextObject("{=agricultureestate_perk_insuranceplans}Agriculture Estate : Plots seized during war are refunded at 80% of their sale price. Does not stack with the other estate refund perk").ToString());
            AddPerkDescription(DefaultPerks.Trade.RapidDevelopment, new TextObject("{=agricultureestate_perk_rapiddevelopment}Agriculture Estate : Plots seized during war are refunded at 80% of their sale price. Does not stack with the other estate refund perk").ToString());
            AddPerkDescription(DefaultPerks.Trade.TradeyardForeman, new TextObject("{=agricultureestate_perk_tradeyardforeman}Agriculture Estate : Estates in villages that have primary production clay, iron, cotton, or silver has 20% increased slave output").ToString());
            AddPerkDescription(DefaultPerks.Trade.GranaryAccountant, new TextObject("{=agricultureestate_perk_granaryaccountant}Agriculture Estate : Estates in villages that have primary production grain, olives, fish, date has 20% increased slave output").ToString());
            AddPerkDescription(DefaultPerks.Riding.Breeder, new TextObject("{=agricultureestate_perk_breeder}Agriculture Estate : Estates in villages that have primary production horses has 10% increased slave output").ToString());
            AddPerkDescription(DefaultPerks.Steward.Contractors, new TextObject("{=agricultureestate_perk_contractors}Agriculture Estate : Upgrades in estates cost 15% less").ToString());
            AddPerkDescription(DefaultPerks.Engineering.Foreman, new TextObject("{=agricultureestate_perk_foreman}Agriculture Estate : Completing a land clearance project adds 30 hearths to the village").ToString());
        }

        /// <summary>
        /// Appends <paramref name="description"/> to the perk's primary effect text, which the perk
        /// tooltip shows (<c>CampaignUIHelper.GetPerkEffectText</c>), and to its general description,
        /// which the perk selection and encyclopedia show.
        /// </summary>
        private static void AddPerkDescription(PerkObject perk, string description)
        {
            if (perk?.PrimaryDescription == null || perk.PrimaryDescription.ToString().Contains(description))
                return;
            PrimaryDescriptionSetter?.Invoke(perk, new object[] { Append(perk.PrimaryDescription, description) });
            if (perk.Description != null)
                DescriptionField?.SetValue(perk, Append(perk.Description, description));
        }

        /// <summary>Returns the original text, a blank line and the estate text; the original keeps its own variables.</summary>
        private static TextObject Append(TextObject original, string description) =>
            new TextObject("{=!}{ORIGINAL}\n \n{ESTATE}")
                .SetTextVariable("ORIGINAL", original)
                .SetTextVariable("ESTATE", description);

    }
}
