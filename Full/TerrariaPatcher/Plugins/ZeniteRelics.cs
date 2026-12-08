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

#if !LIGHT
        /// <summary>
        /// For making the relic armour: which armour numbers no item of the game uses, and the game's body and armour
        /// pictures as files, to draw ours on the same frames.
        /// </summary>
        private static void DumpArt()
        {
            var folder = System.IO.Path.Combine(Environment.CurrentDirectory, "ZeniteArte");
            System.IO.Directory.CreateDirectory(folder);
            var report = new System.Text.StringBuilder();
            var heads = new System.Collections.Generic.HashSet<int>();
            var bodies = new System.Collections.Generic.HashSet<int>();
            var legs = new System.Collections.Generic.HashSet<int>();
            var deprecated = new System.Text.StringBuilder();
            for (var type = 1; type < Terraria.ID.ItemID.Count; type++)
            {
                var item = new Item();
                item.SetDefaults(type);
                if (Terraria.ID.ItemID.Sets.Deprecated[type] && (item.headSlot > 0 || item.bodySlot > 0 || item.legSlot > 0))
                    deprecated.Append(type + ":h" + item.headSlot + "/b" + item.bodySlot + "/l" + item.legSlot + " ");
                else
                {
                    if (item.headSlot > 0) heads.Add(item.headSlot);
                    if (item.bodySlot > 0) bodies.Add(item.bodySlot);
                    if (item.legSlot > 0) legs.Add(item.legSlot);
                }
            }

            report.AppendLine("deprecados com armadura: " + deprecated);
            report.Append("cabeças sem item: ");
            for (var i = 1; i < Terraria.ID.ArmorIDs.Head.Count; i++) if (!heads.Contains(i)) report.Append(i + " ");
            report.AppendLine();
            report.Append("corpos sem item: ");
            for (var i = 1; i < Terraria.ID.ArmorIDs.Body.Count; i++) if (!bodies.Contains(i)) report.Append(i + " ");
            report.AppendLine();
            report.Append("pernas sem item: ");
            for (var i = 1; i < Terraria.ID.ArmorIDs.Legs.Count; i++) if (!legs.Contains(i)) report.Append(i + " ");
            report.AppendLine();

            var player = Main.LocalPlayer;
            report.AppendLine("jogador: skin " + player.skinVariant + " head " + player.head + " body " + player.body + " legs " + player.legs);
            for (var part = 0; part < 16; part++)
                Save(Terraria.GameContent.TextureAssets.Players[player.skinVariant, part], System.IO.Path.Combine(folder, "jogador_" + part + ".png"), report);
            Main.instance.LoadArmorHead(1);
            Main.instance.LoadArmorBody(1);
            Main.instance.LoadArmorLegs(1);
            Save(Terraria.GameContent.TextureAssets.ArmorHead[1], System.IO.Path.Combine(folder, "cabeca_1.png"), report);
            Save(Terraria.GameContent.TextureAssets.ArmorBodyComposite[1], System.IO.Path.Combine(folder, "corpo_1.png"), report);
            Save(Terraria.GameContent.TextureAssets.ArmorLeg[1], System.IO.Path.Combine(folder, "pernas_1.png"), report);
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "relatorio.txt"), report.ToString());
        }

        private static void Save(ReLogic.Content.Asset<Microsoft.Xna.Framework.Graphics.Texture2D> asset, string path, System.Text.StringBuilder report)
        {
            if (asset == null) return;
            var texture = asset.Value;
            if (texture == null) return;
            using (var file = System.IO.File.Create(path)) texture.SaveAsPng(file, texture.Width, texture.Height);
            report.AppendLine(System.IO.Path.GetFileName(path) + " " + texture.Width + "x" + texture.Height);
        }
#endif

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

#if !LIGHT
            // Only the full version hands one out, for trying them out. Not in its Legit mode.
            if (TranscendPlugins.Shared.Edition.Legit) args = new string[0];
            int id;
            if (args.Length > 0 && int.TryParse(args[0], out id))
            {
                var relic = Relics.Get(id);
                if (relic == null)
                {
                    Main.NewText("Relíquias vão de 1 a " + Relics.All.Count + ".", 255, 206, 72);
                    return true;
                }

                Creatures.Drop(Main.LocalPlayer.Center, relic.Carrier, 1, relic.Prefix);
                Main.NewText(relic.Name + " caiu aos seus pés.", 255, 206, 72);
                return true;
            }

            if (args.Length > 0 && args[0] == "diag")
            {
                var held = Main.LocalPlayer.HeldItem;
                Main.NewText("Relíquias: ligado=" + Relics.On + " lista=" + Relics.All.Count + " na mão: tipo " + held.type + " prefixo " +
                             held.prefix + " = " + (Relics.Of(held) == null ? "nenhuma" : Relics.Of(held).Name) + " | " +
                             typeof(Relics).Assembly.GetName().Name, 255, 206, 72);
                return true;
            }

            if (args.Length > 0 && args[0] == "arte")
            {
                Guard("arte", DumpArt);
                Main.NewText("Relíquias: relatório e imagens gravados em ZeniteArte.", 255, 206, 72);
                return true;
            }

            if (args.Length > 0 && args[0] == "todas")
            {
                foreach (var relic in Relics.All) Creatures.Drop(Main.LocalPlayer.Center, relic.Carrier, 1, relic.Prefix);
                Main.NewText("As " + Relics.All.Count + " relíquias caíram aos seus pés.", 255, 206, 72);
                return true;
            }
#endif

            Main.NewText("Relíquias Zênite: cada criatura do Zênite pode deixar a sua. Veja o Guia, livro Zênite.", 255, 206, 72);
            return true;
        }
    }
}
