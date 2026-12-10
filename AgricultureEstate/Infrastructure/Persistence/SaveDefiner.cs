using System.Collections.Generic;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.SaveSystem;

namespace AgricultureEstate
{
    /// <summary>
    /// Registers the mod's saved types with Bannerlord's save system. The base ID (1436500002), the
    /// class IDs and the container definitions must never change, or existing saves stop loading.
    /// <see cref="VillageLand"/> (class 1) and its container stay registered for loading old saves.
    /// </summary>
    public class SaveDefiner : SaveableTypeDefiner
    {
        /// <summary>Uses the mod's fixed save ID range.</summary>
        public SaveDefiner()
          : base(1436500002)
        {
        }

        /// <summary>
        /// Registers <see cref="VillageLand"/> as class 1 (old saves only), <see cref="VillageEstate"/>
        /// as class 2 and <see cref="OwnerEstate"/> as class 3.
        /// </summary>
        protected override void DefineClassTypes()
        {
            this.AddClassDefinition(typeof(VillageLand), 1);
            this.AddClassDefinition(typeof(VillageEstate), 2);
            this.AddClassDefinition(typeof(OwnerEstate), 3);
        }

        /// <summary>
        /// Registers the old estate dictionary (<c>"_village_land"</c>), the current one
        /// (<c>"_estates_v2"</c>) and each village's owners, all used by <see cref="AgricultureEstateBehavior.SyncData"/>.
        /// </summary>
        protected override void DefineContainerDefinitions()
        {
            this.ConstructContainerDefinition(typeof(Dictionary<Settlement, VillageLand>));
            this.ConstructContainerDefinition(typeof(Dictionary<Settlement, VillageEstate>));
            this.ConstructContainerDefinition(typeof(Dictionary<string, OwnerEstate>));
        }
    }
}
