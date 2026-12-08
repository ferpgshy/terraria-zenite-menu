using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.ID;
using TranscendPlugins.Shared;

namespace TranscendPlugins
{
    [PluginDescription("Takes you to a teammate in multiplayer, the way a Wormhole Potion does from the map, without " +
                       "the potion. The key goes to the next teammate each time, and /aliado <name> to one by name. " +
                       "Also takes you back to where you last died, with its own key or /morte.")]
    public class Allies : PluginBase, IPluginChatCommand
    {
        [SettingDescription("Goes to the next teammate, a different one each time.")]
        private readonly HotkeySetting NextAllyKey = new Hotkey();

        [SettingDescription("Goes back to where you last died.")]
        private readonly HotkeySetting DeathKey = new Hotkey();

        /// <summary>
        /// The teammate gone to last, so that the next press goes to another one.
        /// </summary>
        private static int last = -1;

        public Allies() : base(true, Keys.None)
        {
            NextAllyKey.Value.Action = GoToNext;
            DeathKey.Value.Action = GoToDeath;
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command == "morte" || command == "morri")
            {
                GoToDeath();
                return true;
            }

            if (command != "aliado" && command != "aliados") return false;

            int slot;
            if (args.Length == 0) GoToNext();
            else if (args.Length == 1 && args[0].StartsWith("#") && int.TryParse(args[0].Substring(1), out slot)) GoToSlot(slot);
            else GoTo(string.Join(" ", args));

            return true;
        }

        /// <summary>
        /// Whether a player can be gone to. In the Light, as with the Wormhole Potion, only someone on your team.
        /// </summary>
        public static string CannotGoTo(Player other)
        {
            if (Main.netMode != 1) return "Só no multiplayer.";
            if (other == null || !other.active) return "Saiu do mundo.";
            if (other.dead || other.ghost) return other.name + " está morto agora.";
            // The Legit, and the Full's Legit mode, go only as far as a Wormhole Potion would.
            var me = Main.LocalPlayer;
            if (TranscendPlugins.Shared.Edition.Legit && (me.team == 0 || other.team != me.team))
                return "Só alguém do seu time, como a Poção do Buraco de Minhoca. Escolha a bandeira do time de " +
                       other.name + " no inventário.";
            return null;
        }

        private static void GoToSlot(int slot)
        {
            if (slot < 0 || slot >= Main.maxPlayers || slot == Main.myPlayer) return;

            var other = Main.player[slot];
            var why = CannotGoTo(other);
            if (why != null) Tell(why);
            else Go(other);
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

            if (TranscendPlugins.Shared.Edition.Legit && Main.LocalPlayer.team == 0)
            {
                why = "Entre num time para ir até um aliado: no inventário, clique numa das bandeiras coloridas.";
                return list;
            }

            for (var i = 0; i < Main.maxPlayers; i++)
            {
                var other = Main.player[i];
                if (i == Main.myPlayer || other == null || !other.active || other.dead || other.ghost) continue;
                if (CannotGoTo(other) == null) list.Add(other);
            }

            if (list.Count == 0) why = TranscendPlugins.Shared.Edition.Legit ? "Ninguém do seu time está no mundo agora." : "Ninguém mais está no mundo agora.";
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

        #region Where you died

        /// <summary>
        /// The size of a player standing, to find room for one.
        /// </summary>
        private const int Width = 20, Height = 42;

        /// <summary>
        /// Goes back beside where the game marks the last death on the map, which is where the middle of the player
        /// was, and may have been lava or a hole: the nearest place a player fits, out of lava, up to 15 blocks away.
        /// </summary>
        private static void GoToDeath()
        {
            var me = Main.LocalPlayer;

            if (Main.gameMenu) return;

            if (!me.showLastDeath)
            {
                TellDeath("Você ainda não morreu desde que entrou neste mundo.");
                return;
            }

            if (me.dead || me.ghost)
            {
                TellDeath("Espere renascer.");
                return;
            }

            var spot = Room(me.lastDeathPostion);
            if (!spot.HasValue)
            {
                TellDeath("Não achei lugar seguro perto de onde você morreu, longe de lava e de blocos.");
                return;
            }

            if (WallOfFlesh.IsCaughtAt(me, spot.Value))
            {
                TellDeath(WallOfFlesh.Refusal);
                return;
            }

            me.UnityTeleport(spot.Value);
            TellDeath("Voltando para onde você morreu.");
        }

        private static Vector2? Room(Vector2 middle)
        {
            var start = middle - new Vector2(Width / 2f, Height / 2f);

            for (var reach = 0; reach <= 15; reach++)
            {
                for (var dx = -reach; dx <= reach; dx++)
                {
                    for (var dy = -reach; dy <= reach; dy++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != reach) continue;

                        var place = start + new Vector2(dx * 16, dy * 16);
                        if (Fits(place) && !Collision.LavaCollision(place, Width, Height)) return place;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Whether there are no solid blocks where the player's body would be. Online, the part of the world there
        /// may not have come yet; then it is taken as free, and the server sends it on arrival.
        /// </summary>
        private static bool Fits(Vector2 place)
        {
            var left = (int) (place.X / 16f);
            var top = (int) (place.Y / 16f);
            var right = (int) ((place.X + Width - 1) / 16f);
            var bottom = (int) ((place.Y + Height - 1) / 16f);

            if (!WorldGen.InWorld(left, top, 10) || !WorldGen.InWorld(right, bottom, 10)) return false;

            for (var x = left; x <= right; x++)
            {
                for (var y = top; y <= bottom; y++)
                {
                    var tile = Main.tile[x, y];
                    if (tile == null || !tile.nactive() || tile.type == TileID.Bubble) continue;
                    if (Main.tileSolid[tile.type] && !Main.tileSolidTop[tile.type]) return false;
                }
            }

            return true;
        }

        private static void TellDeath(string text)
        {
            Main.NewText("Onde morri: " + text, 120, 200, 255);
        }

        #endregion

        private static void Tell(string text)
        {
            Main.NewText("Aliados: " + text, 120, 200, 255);
        }
    }
}
