namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// A plugin with a list of ids that only takes some of them, and that has lists ready to fill it with.
    /// </summary>
    /// <remarks>
    /// The menu only ever reaches a plugin through the loader, so this is how it asks about the list.
    /// </remarks>
    public interface IPresetList
    {
        /// <summary>
        /// Whether the list takes an id. The ones it does not take are not offered.
        /// </summary>
        bool Takes(int id);

        string[] PresetNames { get; }

        /// <summary>
        /// Which of the ready lists is the one in use, or -1 for none of them. Setting it replaces the list.
        /// </summary>
        int Preset { get; set; }
    }
}
