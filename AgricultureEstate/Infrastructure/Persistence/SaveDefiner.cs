using System.Collections.Generic;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.SaveSystem;

namespace AgricultureEstate
{
    /// <summary>
    /// Registers the mod's saved types with Bannerlord's save system. The base ID (1436500002),
    /// the <see cref="VillageLand"/> class ID (1) and the container definition must never change,
    /// or existing saves stop loading.
    /// </summary>
    public class SaveDefiner : SaveableTypeDefiner
    {
        /// <summary>Uses the mod's fixed save ID range.</summary>
        public SaveDefiner()
          : base(1436500002)
        {
        }

        /// <summary>Registers <see cref="VillageLand"/> as class 1.</summary>
        protected override void DefineClassTypes() => this.AddClassDefinition(typeof(VillageLand), 1);

        /// <summary>Registers the estate dictionary saved by <see cref="AgricultureEstateBehavior.SyncData"/>.</summary>
        protected override void DefineContainerDefinitions() => this.ConstructContainerDefinition(typeof(Dictionary<Settlement, VillageLand>));
    }
}
