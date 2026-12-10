namespace AgricultureEstate.Domain
{
    /// <summary>
    /// Who owns an estate. An owner is a player ID string: <see cref="Host"/> for the campaign's main
    /// hero (single player and the Coop host), or a Coop guest's controller ID.
    /// </summary>
    public static class EstateOwners
    {
        /// <summary>The main hero's owner ID, in single player and for the Coop host.</summary>
        public const string Host = "host";
    }
}
