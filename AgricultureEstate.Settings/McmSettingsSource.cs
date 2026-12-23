namespace AgricultureEstate
{
    /// <summary>
    /// Hands MCM's current <see cref="Settings"/> to AgricultureEstate. Created by <c>McmIntegration</c>
    /// through reflection, so keep the name and the public parameterless constructor.
    /// </summary>
    public sealed class McmSettingsSource : IEstateSettingsSource
    {
        /// <inheritdoc />
        public IEstateSettings? Current => Settings.Instance;
    }
}
