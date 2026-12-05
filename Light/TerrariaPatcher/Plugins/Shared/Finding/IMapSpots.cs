using Microsoft.Xna.Framework;

namespace TranscendPlugins.Shared.Finding
{
    /// <summary>
    /// A plugin that marks places on the map which can be gone to.
    /// </summary>
    /// <remarks>
    /// Plugins only reach each other through the loader. When one of them has been compiled apart from the others
    /// this is not the same type in both, and whoever asks just does not find it.
    /// </remarks>
    public interface IMapSpots
    {
        /// <summary>
        /// The tiles of the place under the mouse on the fullscreen map.
        /// </summary>
        bool TryGetSpot(out Rectangle tiles);
    }
}
