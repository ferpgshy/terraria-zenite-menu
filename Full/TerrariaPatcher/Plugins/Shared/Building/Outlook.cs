namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// What would happen to a block if the player went ahead.
    /// </summary>
    public enum Outlook : byte
    {
        /// <summary>
        /// It has not been worked out yet.
        /// </summary>
        Unknown,

        /// <summary>
        /// There is nothing to do.
        /// </summary>
        Nothing,

        /// <summary>
        /// There is something, but it is to be left alone.
        /// </summary>
        Kept,

        /// <summary>
        /// It would be built or broken.
        /// </summary>
        Changes
    }
}
