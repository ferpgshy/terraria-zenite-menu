using PluginLoader;
using Terraria;

namespace TranscendPlugins
{
    [PluginDescription("Lets you do as many of the Angler's quests a day as you like. In single player he asks for " +
                       "something else each time. On a server he asks for the same fish until morning, since the " +
                       "server picks it, but still takes it again and gives a reward.")]
    public class AnglerQuests : PluginBase, IPluginPreUpdate
    {
        public AnglerQuests() : base(enabledByDefault: false)
        { }

        /// <summary>
        /// Done here because this still runs while the game is paused, as it can be when talking to the Angler.
        /// </summary>
        public void OnPreUpdate()
        {
            if (!Main.anglerQuestFinished) return;

            // This also clears the list of who is done for the day. A server only sends each player whether they
            // are done, and never checks it when a quest is handed in.
            if (Main.netMode == 0) Main.AnglerQuestSwap();
            else Main.anglerQuestFinished = false;
        }
    }
}
