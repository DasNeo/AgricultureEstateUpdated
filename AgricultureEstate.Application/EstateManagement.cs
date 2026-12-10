using System;
using AgricultureEstate.Domain;

namespace AgricultureEstate.Application
{
    /// <summary>
    /// The player's commands on one village estate: buying and selling plots, starting, cancelling
    /// and advancing projects, and losing the land in war. Every command loads the estate, checks
    /// its rules, and only then moves gold and saves; a failed check changes nothing.
    /// </summary>
    public sealed class EstateManagement
    {
        private readonly IEstateStore _store;
        private readonly IEstateAccount _account;
        private readonly EstatePrices _prices;

        /// <summary>Creates the commands for one estate.</summary>
        /// <exception cref="ArgumentNullException">Any argument is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Any price is negative.</exception>
        public EstateManagement(IEstateStore store, IEstateAccount account, EstatePrices prices)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _account = account ?? throw new ArgumentNullException(nameof(account));
            _prices = prices ?? throw new ArgumentNullException(nameof(prices));
            if (prices.PlotBuyPrice < 0 || prices.PlotSellPrice < 0 || prices.UndevelopedPlotBuyPrice < 0 ||
                prices.UndevelopedPlotSellPrice < 0 || prices.ProjectCost < 0)
                throw new ArgumentOutOfRangeException(nameof(prices));
        }

        /// <summary>Buys one plot from the village.</summary>
        /// <param name="undeveloped">Buy an undeveloped plot instead of a developed one.</param>
        /// <returns>
        /// <see cref="EstateCommandResult.Success"/>, <see cref="EstateCommandResult.NotEnoughGold"/>
        /// or <see cref="EstateCommandResult.NoAvailablePlots"/>.
        /// </returns>
        public EstateCommandResult BuyPlot(bool undeveloped)
        {
            EstateState estate = _store.Load();
            int price = undeveloped ? _prices.UndevelopedPlotBuyPrice : _prices.PlotBuyPrice;
            if (_account.Gold < price)
                return EstateCommandResult.NotEnoughGold;
            if ((undeveloped ? estate.AvailableUndevelopedPlots : estate.AvailablePlots) <= 0)
                return EstateCommandResult.NoAvailablePlots;

            if (undeveloped)
            {
                estate.AvailableUndevelopedPlots--;
                estate.OwnedUndevelopedPlots++;
            }
            else
            {
                estate.AvailablePlots--;
                estate.OwnedPlots++;
            }
            _account.BuyLand(price);
            _store.Save(estate);
            return EstateCommandResult.Success;
        }

        /// <summary>
        /// Sells one plot back to the village. Refused if the plot is needed: a developed plot
        /// while its prisoners would no longer fit, or an undeveloped plot reserved for Land Clearance.
        /// </summary>
        /// <param name="undeveloped">Sell an undeveloped plot instead of a developed one.</param>
        /// <returns>
        /// <see cref="EstateCommandResult.Success"/>, <see cref="EstateCommandResult.NoOwnedPlots"/>,
        /// <see cref="EstateCommandResult.LandReservedForClearance"/> or
        /// <see cref="EstateCommandResult.PrisonerCapacityExceeded"/>.
        /// </returns>
        public EstateCommandResult SellPlot(bool undeveloped)
        {
            EstateState estate = _store.Load();
            if ((undeveloped ? estate.OwnedUndevelopedPlots : estate.OwnedPlots) <= 0)
                return EstateCommandResult.NoOwnedPlots;
            if (undeveloped && estate.CountProjects(EstateProjects.LandClearance) >= estate.OwnedUndevelopedPlots)
                return EstateCommandResult.LandReservedForClearance;
            if (!undeveloped && estate.PrisonerCount > (estate.OwnedPlots - 1) * 10)
                return EstateCommandResult.PrisonerCapacityExceeded;

            if (undeveloped)
            {
                estate.AvailableUndevelopedPlots++;
                estate.OwnedUndevelopedPlots--;
            }
            else
            {
                estate.AvailablePlots++;
                estate.OwnedPlots--;
            }
            _account.SellLand(undeveloped ? _prices.UndevelopedPlotSellPrice : _prices.PlotSellPrice);
            _store.Save(estate);
            return EstateCommandResult.Success;
        }

        /// <summary>
        /// Pays for a project and starts it, or queues it behind the running one.
        /// </summary>
        /// <param name="project">One of the <see cref="EstateProjects"/> identifiers (not <see cref="EstateProjects.None"/>).</param>
        /// <param name="stewardSkill">The player's Steward skill, which sets the queue limit.</param>
        /// <param name="contractors">Whether the player has the Contractors perk (15% cheaper).</param>
        /// <returns>
        /// <see cref="EstateCommandResult.Success"/>, or why the project was refused:
        /// <see cref="EstateCommandResult.InvalidProject"/>, <see cref="EstateCommandResult.NotEnoughGold"/>,
        /// <see cref="EstateCommandResult.QueueFull"/>, <see cref="EstateCommandResult.NotEnoughUndevelopedPlots"/>
        /// or <see cref="EstateCommandResult.MaximumPatrolLevel"/>.
        /// </returns>
        public EstateCommandResult StartProject(string project, int stewardSkill, bool contractors)
        {
            if (project != EstateProjects.LandClearance && project != EstateProjects.IncreasePatrols && project != EstateProjects.ExpandStorehouse)
                return EstateCommandResult.InvalidProject;
            EstateState estate = _store.Load();
            int cost = EstateEconomy.CalculateProjectCost(_prices.ProjectCost, contractors);
            if (_account.Gold < cost)
                return EstateCommandResult.NotEnoughGold;
            if (estate.ProjectQueue.Count >= QueueLimit(stewardSkill))
                return EstateCommandResult.QueueFull;
            if (project == EstateProjects.LandClearance && estate.CountProjects(project) >= estate.OwnedUndevelopedPlots)
                return EstateCommandResult.NotEnoughUndevelopedPlots;
            if (project == EstateProjects.IncreasePatrols
                && estate.PatrolLevel + estate.CountProjects(project) + estate.OtherOwnersPatrolProjects >= EstateProjects.MaximumPatrolLevel)
                return EstateCommandResult.MaximumPatrolLevel;

            if (estate.CurrentProject == EstateProjects.None)
                estate.CurrentProject = project;
            else
                estate.ProjectQueue.Enqueue(project);
            _account.PayForProject(cost);
            _store.Save(estate);
            return EstateCommandResult.Success;
        }

        /// <summary>
        /// Cancels the running project and starts the next queued one. Its cost is not refunded.
        /// </summary>
        public void CancelProject()
        {
            EstateState estate = _store.Load();
            estate.CancelCurrentProject();
            _store.Save(estate);
        }

        /// <summary>
        /// Returns all owned land to the village after war broke out with its owner. Running and
        /// queued Land Clearance projects are dropped because there is no land left to clear;
        /// other projects continue. No gold moves here.
        /// </summary>
        /// <returns>The seized plots, so the caller can apply any perk refund.</returns>
        public SeizedLand SeizeLand()
        {
            EstateState estate = _store.Load();
            var seized = new SeizedLand(estate.OwnedPlots, estate.OwnedUndevelopedPlots);
            estate.AvailablePlots += estate.OwnedPlots;
            estate.OwnedPlots = 0;
            estate.AvailableUndevelopedPlots += estate.OwnedUndevelopedPlots;
            estate.OwnedUndevelopedPlots = 0;
            estate.RemoveProject(EstateProjects.LandClearance);
            _store.Save(estate);
            return seized;
        }

        /// <summary>
        /// Advances the running project by one hour; called on every hourly campaign tick.
        /// </summary>
        /// <param name="durationHours">Hours a project takes to finish; must be positive.</param>
        /// <returns><c>true</c> when a Land Clearance finished and cleared a plot.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="durationHours"/> is zero or negative.</exception>
        public bool AdvanceProject(int durationHours)
        {
            if (durationHours <= 0)
                throw new ArgumentOutOfRangeException(nameof(durationHours));
            EstateState estate = _store.Load();
            bool clearedLand = EstateProjects.Advance(estate, durationHours);
            _store.Save(estate);
            return clearedLand;
        }

        /// <summary>
        /// Returns how many projects can wait in the queue: 10, plus 1 per 10 Steward skill.
        /// </summary>
        public static int QueueLimit(int stewardSkill) => 10 + Math.Max(0, stewardSkill) / 10;
    }
}
