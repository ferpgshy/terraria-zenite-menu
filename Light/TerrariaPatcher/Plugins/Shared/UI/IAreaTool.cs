namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// What the tool for marking areas is being used for.
    /// </summary>
    public enum AreaWork
    {
        None,
        Build,
        Break
    }

    /// <summary>
    /// The plugin that has the tool for marking areas.
    /// </summary>
    /// <remarks>
    /// This is not a setting, so that the tool is never still in the player's hands when the game is opened again.
    /// </remarks>
    public interface IAreaTool
    {
        AreaWork Work { get; set; }
    }
}
