using System;
using System.Collections.Generic;
using AgricultureEstate.Application.Multiplayer;
using AgricultureEstate.Domain;
using TaleWorlds.CampaignSystem.Settlements;
using Xunit;

namespace AgricultureEstate.Tests
{
    [Collection(GameStaticsCollection.Name)]
    public class CoopLedgerTests
    {
        [Fact]
        public void OpenLedgerRefreshesRowsAndTotalsUntilItCloses()
        {
            AgricultureEstateBehavior.Estates.Clear();
            var ledger = new EstateListVM();
            var changed = new List<string>();
            ledger.Changed += changed.Add;

            try
            {
                ledger.StartGuestSync();
                Assert.Equal(EstateRequestKind.Refresh, EstateNetwork.LastRequest!.Kind);
                Assert.True(ledger.HasNoEstates);

                AgricultureEstateBehavior.Estates.Add(new Settlement(), new OwnerEstate { OwnedUndevelopedPlots = 3 });
                EstateNetwork.ReceiveUpdate();
                Assert.Single(ledger.Estates);
                Assert.True(ledger.HasEstates);
                Assert.Equal("1", ledger.EstatesTotalText);
                Assert.Contains(nameof(EstateListVM.HasNoEstates), changed);
                Assert.Contains(nameof(EstateListVM.EstatesTotalText), changed);

                AgricultureEstateBehavior.Estates.Clear();
                EstateNetwork.ReceiveUpdate();
                Assert.Empty(ledger.Estates);
                Assert.Equal("0", ledger.EstatesTotalText);

                ledger.OnFinalize();
                AgricultureEstateBehavior.Estates.Add(new Settlement(), new OwnerEstate { OwnedPlots = 4 });
                EstateNetwork.ReceiveUpdate();
                Assert.Empty(ledger.Estates);
            }
            finally
            {
                ledger.OnFinalize();
                AgricultureEstateBehavior.Estates.Clear();
            }
        }
    }
}

namespace AgricultureEstate
{
    internal static class EstateNetwork
    {
        public static event Action? GuestEstatesChanged;
        public static EstateRequest? LastRequest { get; private set; }
        public static void Request(EstateRequest request) => LastRequest = request;
        public static void ReceiveUpdate() => GuestEstatesChanged?.Invoke();
    }

    internal static class EstateScreenController { public static void DeleteVMLayer2() { } }

    public sealed class EstateEntryVM
    {
        internal EstateEntryVM(OwnerEstate estate) => Entry = new LedgerEntry
        {
            OwnedPlots = estate.OwnedPlots,
            OwnedUndevelopedPlots = estate.OwnedUndevelopedPlots
        };

        internal LedgerEntry Entry { get; }
    }
}

namespace TaleWorlds.Library
{
    [AttributeUsage(AttributeTargets.Property)]
    internal sealed class DataSourcePropertyAttribute : Attribute { }

    public class MBBindingList<T> : List<T> { }

    public class ViewModel
    {
        public event Action<string>? Changed;
        protected void OnPropertyChanged(string name) => Changed?.Invoke(name);
        public virtual void OnFinalize() { }
    }
}

namespace TaleWorlds.Localization
{
    internal sealed class TextObject
    {
        private readonly string _text;
        public TextObject(string text) => _text = text;
        public TextObject SetTextVariable(string name, int value) => this;
        public override string ToString() => _text;
    }
}
