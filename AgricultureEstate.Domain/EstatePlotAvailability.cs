using System;

namespace AgricultureEstate.Domain
{
    /// <summary>
    /// Keeps a village's purchasable plots in line with the "available plots per village" settings.
    /// </summary>
    public static class EstatePlotAvailability
    {
        /// <summary>
        /// Returns the new number of available plots after the per-village setting changed,
        /// shifting availability by the same amount as the setting without touching owned land.
        /// Never returns less than zero.
        /// </summary>
        /// <param name="available">Plots currently available to buy.</param>
        /// <param name="previousSetting">The setting value last applied to this village.</param>
        /// <param name="currentSetting">The setting value now configured.</param>
        public static int Adjust(int available, int previousSetting, int currentSetting) =>
            Math.Max(0, available + currentSetting - previousSetting);
    }
}
