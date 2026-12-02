using PluginLoader;
using Terraria;

namespace TranscendPlugins
{
    [PluginDescription("Makes the sword you swing bigger, so that it reaches further and hits more at once, and " +
                       "whips longer. Swords whose swing is a projectile, such as the Night's Edge, grow as well. " +
                       "Spears, flails, yoyos, boomerangs and tools stay the same, and so does everything while you " +
                       "have PvP on.")]
    public class BiggerWeapons : PluginBase, IPluginPlayerUpdateArmorSets, IPluginPlayerUpdate
    {
        [SettingRange(SmallestSize, LargestSize)]
        [SettingDescription("How many times bigger they are.")]
        private static readonly Setting<float> Size = 2f;

        private const float SmallestSize = 1.5f;
        private const float LargestSize = 5f;

        /// <summary>
        /// The weapon made bigger for the length of one update, with what to give it back. Null when there is none.
        /// </summary>
        private Item weapon;

        private int type;
        private float before;
        private float after;

        public BiggerWeapons() : base(enabledByDefault: false)
        {
            EnabledChanged += PutBack;
        }

        public void OnPlayerUpdateArmorSets(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            PutBack();

            if (player.hostile) return;

            var size = ReadSize();
            player.whipRangeMultiplier *= size;

            var held = player.HeldItem;
            if (!GrowsWhenSwung(held)) return;

            weapon = held;
            type = held.type;
            before = held.scale;
            after = before * size;

            held.scale = after;
        }

        /// <summary>
        /// Gives the weapon its size back as soon as the player is done with it for the frame. It is still drawn
        /// bigger, because what is drawn is a copy the game makes of it while it is being used.
        /// </summary>
        public void OnPlayerUpdate(Player player)
        {
            if (player.whoAmI == Main.myPlayer) PutBack();
        }

        private void PutBack()
        {
            if (weapon == null) return;

            PutBack(weapon);

            // While an item on the cursor is used, the game copies it, as it was changed, over the one it came from.
            PutBack(Main.mouseItem);

            weapon = null;
        }

        /// <summary>
        /// Whatever no longer has the size it was given has been changed since, by a reforge for one, and that newer
        /// size is the one to keep.
        /// </summary>
        private void PutBack(Item item)
        {
            if (item != null && item.type == type && item.scale == after) item.scale = before;
        }

        /// <summary>
        /// Tools are left out because nothing but their looks would change while mining.
        /// </summary>
        private static bool GrowsWhenSwung(Item item)
        {
            return item != null && item.melee && item.damage > 0 && item.pick <= 0 && item.axe <= 0 && item.hammer <= 0;
        }

        private static float ReadSize()
        {
            var size = Size.Value;

            // Written this way around so that something that is not a number counts as too small.
            if (!(size >= SmallestSize)) return SmallestSize;

            return size > LargestSize ? LargestSize : size;
        }
    }
}
