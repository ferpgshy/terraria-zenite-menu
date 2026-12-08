using System;
using System.Linq;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.DataStructures;
using Terraria.UI;
using Terraria.Utilities;
using TranscendPlugins.Shared.Content;

namespace TranscendPlugins
{
    [PluginDescription("The thirty relics of the Zênite's creatures: weapons, tools, accessories and armour. Each is saved as one of " +
                       "the game's own items with a prefix number the game never gives, so saves stay safe and load without the " +
                       "mod as the plain item.")]
    public class ZeniteRelics : PluginBase, IPluginInitialize, IPluginPreUpdate, IPluginUpdate, IPluginPlayerUpdateEquips, IPluginPlayerUpdateArmorSets,
        IPluginItemRollAPrefix, IPluginPlayerHurt, IPluginPlayerPickTile, IPluginChatCommand, IPluginPlayerPreUpdate
    {
        private readonly GameInterfaceLayer world;
        private readonly GameInterfaceLayer cursor;

        /// <summary>
        /// Always on: switched off, every relic would be its plain carrier.
        /// </summary>
        public ZeniteRelics() : base(true, Keys.None)
        {
            world = new LegacyGameInterfaceLayer("Zenite: Reliquias", DrawWorld, InterfaceScaleType.Game);
            cursor = new LegacyGameInterfaceLayer("Zenite: Reliquia no mouse", DrawCursor, InterfaceScaleType.UI);

            // Every frame, the title screen included: the game's prefix lists must hold the relics' numbers before any
            // character or world is loaded, or the game takes the numbers away.
            var tick = typeof(Main).GetEvent("OnTickForThirdPartySoftwareOnly");
            if (tick != null)
                tick.AddEventHandler(null, new Action(() =>
                {
                    Always("prefixos", () => Relics.Prepare(Enabled));
                    // The armour's pictures, in place before any character is drawn.
                    Guard("armadura", RelicArmor.Ensure);
                }));
        }

        /// <summary>
        /// Before any world is loaded, the server's too: the server hosting a world loads it (and saves it) with the
        /// game's rules, which take away a prefix the game does not know, so a relic kept in a chest, a frame, a rack or
        /// on a doll would come back as its plain item.
        /// </summary>
        public void OnInitialize()
        {
            Always("prefixos", () => Relics.Prepare(Enabled));
        }

        public void OnPreUpdate()
        {
            Relics.On = Enabled;
            var layers = Main.instance._gameInterfaceLayers;
            if (layers == null) return;

            if (!layers.Contains(world))
            {
                var creatures = layers.FindIndex(found => found.Name == "Zenite: Criaturas");
                layers.Insert(creatures >= 0 ? creatures + 1 : 0, world);
            }

            if (!layers.Contains(cursor))
            {
                var text = layers.FindIndex(found => found.Name == "Vanilla: Mouse Text");
                if (text >= 0) layers.Insert(text, cursor);
            }
        }

        /// <summary>
        /// The others' relics, online: read as soon as the game has taken in the messages, before it moves anything.
        /// </summary>
        public void OnPlayerPreUpdate(Player player)
        {
            if (player.whoAmI == Main.myPlayer) Guard("ecos", Echoes.Receive);
        }

        public void OnUpdate()
        {
            Guard("atualizar", Relics.Update);
        }

        public void OnPlayerUpdateEquips(Player player)
        {
            Guard("equipamento", () => Relics.UpdateEquips(player));
        }

        public void OnPlayerUpdateArmorSets(Player player)
        {
            Guard("conjunto", () => Relics.UpdateArmorSet(player));
        }

        public void OnPlayerPickTile(Player player, int x, int y, int pickPower)
        {
            Guard("picareta", () => Relics.PickTile(player, x, y));
        }

        /// <summary>
        /// The prefix is what makes a relic, so no roll ever changes it, and no roll ever makes one.
        /// </summary>
        public bool OnItemRollAPrefix(Item item, UnifiedRandom random, ref int rolledPrefix, out bool result)
        {
            result = false;
            if (!Relics.Roll(item, random, ref rolledPrefix)) return false;
            result = true;
            return true;
        }

        public bool OnPlayerHurt(Player player, PlayerDeathReason damageSource, int damage, int hitDirection, bool pvp, bool quiet,
            bool crit, int cooldownCounter, bool dodgeable, out double result)
        {
            result = 0;
            try
            {
                return Relics.BeforeHurt(player, damageSource, damage, hitDirection, pvp, quiet, crit, cooldownCounter, dodgeable, out result);
            }
            catch (Exception ex)
            {
                Fx.Report("dano", ex);
                return false;
            }
        }

        private bool DrawWorld()
        {
            Guard("desenho das reliquias", Relics.DrawWorld);
            return true;
        }

        private bool DrawCursor()
        {
            Guard("reliquia no mouse", Relics.DrawCursorItem);
            return true;
        }

        /// <summary>
        /// Also on the server: what keeps the relics in the world.
        /// </summary>
        private static void Always(string where, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Fx.Report(where, ex);
            }
        }

        private static void Guard(string where, Action action)
        {
            try
            {
                if (!Main.dedServ) action();
            }
            catch (Exception ex)
            {
                Fx.Report(where, ex);
            }
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "reliquias" && command != "relíquias" && command != "reliquia" && command != "relíquia") return false;

            Main.NewText("Relíquias Zênite: cada criatura do Zênite pode deixar a sua. Veja o Guia, livro Zênite.", 255, 206, 72);
            return true;
        }
    }
}
