using System;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared;
using Terraria.ID;
using Keys = Microsoft.Xna.Framework.Input.Keys;

namespace TranscendPlugins
{
    [PluginDescription("Controls monster spawning and spawns them on demand. SpawnLimit is how many can be alive at once " +
                       "and SpawnRate is a percentage of the vanilla rate; hotkeys adjust both, and Toggle stops spawning " +
                       "entirely and clears what is already out. /npc spawns any NPC by id or name, and /npc search " +
                       "finds an NPC's id. Single player only, apart from /npc search: a server owns every NPC, so none " +
                       "of the spawn settings, the hotkeys or /npc spawning reach it.")]
    public class NPC : PluginBase, IPluginChatCommand
    {
        private static readonly Setting<int> SpawnLimit = 5;
        private static readonly Setting<int> SpawnRate = 100;

        private static Shared.IdLookup npcs;

        private static Shared.IdLookup Npcs
        {
            get { return npcs ?? (npcs = new Shared.IdLookup(typeof(NPCID))); }
        }

        private static readonly HotkeySetting Toggle = new Hotkey { Action = ToggleSpawning };
        private static readonly HotkeySetting Increase = new Hotkey { Action = () => ModifySpawnRate(20) };
        private static readonly HotkeySetting IncreaseLimit = new Hotkey { Action = () => ModifySpawnLimit(1) };
        private static readonly HotkeySetting Decrease = new Hotkey { Action = () => ModifySpawnRate(-20) };
        private static readonly HotkeySetting DecreaseLimit = new Hotkey { Action = () => ModifySpawnLimit(-1) };

        private static readonly FieldInfo defaultMaxSpawns;
        private static readonly FieldInfo defaultSpawnRate;

        private static int previousSpawnLimit = 5;
        private static int previousSpawnRate = 100;

        private bool cnpc;

        static NPC()
        {
            var npc = Assembly.GetEntryAssembly().GetType("Terraria.NPC");
            defaultMaxSpawns = npc.GetField("defaultMaxSpawns", BindingFlags.Static | BindingFlags.NonPublic);
            defaultSpawnRate = npc.GetField("defaultSpawnRate", BindingFlags.Static | BindingFlags.NonPublic);
        }

        public NPC()
        {
            Apply();

            SpawnLimit.Changed += Apply;
            SpawnRate.Changed += Apply;
        }

        /// <summary>
        /// Pushes the settings into Terraria's own spawn fields, which hold a delay rather than a percentage.
        /// </summary>
        private static void Apply()
        {
            defaultMaxSpawns.SetValue(null, SpawnLimit.Value);
            defaultSpawnRate.SetValue(null, SpawnRate.Value == 0 ? int.MaxValue : 60000 / SpawnRate.Value);
        }

        /// <summary>
        /// Everything about an NPC belongs to the server: NPC.SpawnNPC only runs where netMode is not 1, NPC.NewNPC only
        /// marks a spawn for syncing where netMode is 2, and an NPC killed on a client is sent straight back by the next
        /// update. There is no packet a client can send to ask for any of it.
        /// </summary>
        private static bool ServerOwnsNpcs()
        {
            if (Main.netMode != 1 || ServerLink.Active) return false;

            Main.NewText("Só o servidor controla os inimigos.");
            return true;
        }

        private static void ToggleSpawning()
        {
            if (ServerLink.Forward("NPC", "Toggle")) return;

            if (ServerOwnsNpcs()) return;

            if (SpawnLimit.Value > 0)
            {
                previousSpawnLimit = SpawnLimit.Value;
                previousSpawnRate = SpawnRate.Value;
                SpawnLimit.Value = 0;
                SpawnRate.Value = 0;
                RemoveAllNPCs();
            }
            else
            {
                SpawnLimit.Value = previousSpawnLimit;
                SpawnRate.Value = previousSpawnRate;
            }

            Announce();
        }

        private static void ModifySpawnRate(int rate)
        {
            if (ServerOwnsNpcs()) return;

            SpawnRate.Value = Clamp(SpawnRate.Value + rate, 0, 1000);
            Announce();
        }

        private static void ModifySpawnLimit(int limit)
        {
            if (ServerOwnsNpcs()) return;

            SpawnLimit.Value = Clamp(SpawnLimit.Value + limit, 0, 150);

            if (SpawnLimit.Value == 0 && Main.netMode != 1)
                RemoveAllNPCs();

            Announce();
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        private static void Announce()
        {
            var purple = Color.Purple;
            Main.NewText("Taxa de surgimento: " + SpawnRate.Value + "%", purple.R, purple.G, purple.B);
            Main.NewText("Limite de inimigos: " + SpawnLimit.Value, purple.R, purple.G, purple.B);
        }

        private static void RemoveAllNPCs()
        {
            for (int i = 0; i < Main.npc.Length; i++)
            {
                var npc = Main.npc[i];
                if (npc != null && npc.active && !npc.townNPC)
                {
                    // Taken away rather than killed, which would drop their items and count bosses as beaten.
                    npc.life = 0;
                    npc.active = false;
                    if (Main.netMode == 2)
                        NetMessage.SendData(23, -1, -1, null, i);
                }
            }
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "npc") return false;

            var option = args.Length > 0 ? args[0].ToLower() : "";

            if (args.Length < 1 || option == "help" || option == "ajuda")
            {
                Main.NewText("Como usar:");
                Main.NewText("  /npc ID [quantidade]");
                Main.NewText("  /npc nome [quantidade]");
                Main.NewText("  /npc cursor (liga ou desliga invocar no cursor)");
                Main.NewText("  /npc buscar nome");
                Main.NewText("  /npc ajuda");
                Main.NewText("Exemplos:");
                Main.NewText("  /npc 21");
                Main.NewText("  /npc 21 20");
                Main.NewText("  /npc Esqueleto 20");
                Main.NewText("  /npc buscar goblin");
                return true;
            }

            if (option == "cnpc" || option == "cursor")
            {
                cnpc = !cnpc;
                Main.NewText("Invocar no cursor: " + (cnpc ? "ligado" : "desligado"));
                return true;
            }

            if (option == "search" || option == "buscar")
            {
                if (args.Length < 2)
                {
                    Main.NewText("Como usar: /npc buscar nome");
                    return true;
                }

                Shared.IdLookup.Report(Npcs.Search(string.Join(" ", args, 1, args.Length - 1)), "NPCs");
                return true;
            }

            if (ServerLink.ForwardCommand("NPC", "npc", args)) return true;
            if (ServerOwnsNpcs()) return true;

            string name;
            int count;
            if (!Shared.IdLookup.TryReadNameAndCount(args, out name, out count))
            {
                Main.NewText("Quantidade inválida.");
                return true;
            }

            int npcId;
            if ((!int.TryParse(name, out npcId) && !Npcs.TryGetId(name, out npcId)) || npcId == 0)
            {
                Main.NewText("NPC não encontrado. Para procurar, use /npc buscar nome");
                return true;
            }

            int x, y;
            if (cnpc)
            {
                x = (int)(Main.mouseX + Main.screenPosition.X);
                y = (int)(Main.mouseY + Main.screenPosition.Y);
            }
            else
            {
                x = (int)Player.Center.X;
                y = (int)Player.Center.Y - 150;
            }
            for (int i = 0; i < count; i++)
            {
                Terraria.NPC.NewNPC(Terraria.NPC.GetSpawnSourceForNaturalSpawn(), x, y, npcId);
            }
            return true;
        }
    }
}
