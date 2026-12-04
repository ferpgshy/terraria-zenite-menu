using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared;

namespace TranscendPlugins
{
    [PluginDescription("Takes you to a teammate in multiplayer, the way a Wormhole Potion does from the map, without " +
                       "the potion. The key goes to the next teammate each time, and /aliado <name> to one by name.")]
    public class Allies : PluginBase, IPluginChatCommand
    {
        [SettingDescription("Goes to the next teammate, a different one each time.")]
        private readonly HotkeySetting NextAllyKey = new Hotkey();

        /// <summary>
        /// The teammate gone to last, so that the next press goes to another one.
        /// </summary>
        private static int last = -1;

        public Allies() : base(true, Keys.None)
        {
            NextAllyKey.Value.Action = GoToNext;
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "aliado" && command != "aliados") return false;

            if (args.Length == 0) GoToNext();
            else GoTo(string.Join(" ", args));

            return true;
        }

        /// <summary>
        /// The players on the local player's team, as the game counts a team for the Wormhole Potion.
        /// </summary>
        private static List<Player> Teammates(out string why)
        {
            var list = new List<Player>();
            why = null;

            if (Main.netMode != 1)
            {
                why = "Ir até um aliado só funciona no multiplayer.";
                return list;
            }

            var me = Main.LocalPlayer;
            if (me.team == 0)
            {
                why = "Entre num time para ir até um aliado: no inventário, clique numa das bandeiras coloridas.";
                return list;
            }

            for (var i = 0; i < Main.maxPlayers; i++)
            {
                var other = Main.player[i];
                if (i == Main.myPlayer || other == null || !other.active || other.dead || other.ghost) continue;
                if (other.team == me.team) list.Add(other);
            }

            if (list.Count == 0) why = "Ninguém do seu time está no mundo agora.";
            return list;
        }

        private static void GoToNext()
        {
            string why;
            var allies = Teammates(out why);

            if (allies.Count == 0)
            {
                Tell(why);
                return;
            }

            // The first teammate after the last one gone to, going round.
            var next = allies[0];
            foreach (var ally in allies)
            {
                if (ally.whoAmI <= last) continue;

                next = ally;
                break;
            }

            Go(next);
        }

        private static void GoTo(string name)
        {
            string why;
            var allies = Teammates(out why);

            if (allies.Count == 0)
            {
                Tell(why);
                return;
            }

            foreach (var ally in allies)
            {
                if (ally.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0) continue;

                Go(ally);
                return;
            }

            Tell("Nenhum aliado com \"" + name + "\" no nome.");
        }

        private static void Go(Player ally)
        {
            var me = Main.LocalPlayer;

            if (me.dead || me.ghost)
            {
                Tell("Espere renascer para ir até um aliado.");
                return;
            }

            // Away from the Wall of Flesh while it has you, the game kills you at once.
            if (WallOfFlesh.IsCaughtAt(me, ally.position))
            {
                Tell("A Parede de Carne não deixa você ir até " + ally.name + " agora.");
                return;
            }

            last = ally.whoAmI;
            me.UnityTeleport(ally.position);
            Tell("Indo até " + ally.name + ".");
        }

        private static void Tell(string text)
        {
            Main.NewText("Aliados: " + text, 120, 200, 255);
        }
    }
}
