using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using PluginLoader;
using Terraria;

namespace TranscendPlugins.Shared
{
    /// <summary>
    /// Lets the game that hosts a world with "Criar e Jogar" reach the plugins running inside the server it started,
    /// when that server has the patch too. Both run in the same folder on the same machine, so what the player asks
    /// for is written to a file there and the server picks it up. Settings need none of this: the server reloads
    /// Plugins.ini whenever the game saves it.
    /// </summary>
    public static class ServerLink
    {
        private const string FileName = "ZeniteServidor.txt";
        private const char Separator = '\u001f';

        /// <summary>
        /// Whether this is the server, running the plugins as well.
        /// </summary>
        public static bool IsServer
        {
            get { return Main.dedServ; }
        }

        /// <summary>
        /// Whether what belongs to the world can be done here: alone, or as the server.
        /// </summary>
        public static bool OwnsWorld
        {
            get { return Main.netMode != 1; }
        }

        private static bool? serverHasPlugins;

        /// <summary>
        /// Whether the server this game started has the patch, which renames it so that the plugins find it.
        /// </summary>
        private static bool ServerHasPlugins
        {
            get
            {
                if (serverHasPlugins.HasValue) return serverHasPlugins.Value;

                try
                {
                    serverHasPlugins = File.Exists("TerrariaServer.exe") &&
                                       AssemblyName.GetAssemblyName(Path.GetFullPath("TerrariaServer.exe")).Name == "Terraria";
                }
                catch (Exception)
                {
                    serverHasPlugins = false;
                }

                return serverHasPlugins.Value;
            }
        }

        /// <summary>
        /// Whether this game is the host of a server that runs the plugins, so that what only the world's owner can
        /// do is done there.
        /// </summary>
        public static bool Active
        {
            get { return Main.netMode == 1 && Netplay.IsHostAndPlay && ServerHasPlugins; }
        }

        #region The game

        /// <summary>
        /// Sends one of a plugin's keys to the server when this game is its host, and says whether it did. A key that
        /// only works for whoever owns the world starts with this.
        /// </summary>
        public static bool Forward(string plugin, string key)
        {
            if (!Active) return false;

            Press(plugin, key);
            return true;
        }

        /// <summary>
        /// Sends one of a plugin's chat commands to the server when this game is its host, and says whether it did.
        /// </summary>
        public static bool ForwardCommand(string plugin, string command, string[] args)
        {
            if (!Active) return false;

            Command(plugin, command, args);
            return true;
        }

        /// <summary>
        /// Whether something done once an update for the world is done in this player's update: the player's own,
        /// alone, or on the server the last one of those playing, whose update comes right before the creatures'.
        /// </summary>
        public static bool IsTurnOf(Player player)
        {
            if (!IsServer) return player.whoAmI == Main.myPlayer;

            for (var i = Main.maxPlayers - 1; i >= 0; i--)
                if (Main.player[i] != null && Main.player[i].active) return i == player.whoAmI;

            return false;
        }

        /// <summary>
        /// Somebody to do something near: the player, alone, or on the server whoever is playing.
        /// </summary>
        public static Player Someone()
        {
            if (!IsServer) return Main.LocalPlayer;

            foreach (var player in Main.player)
                if (player != null && player.active) return player;

            return Main.LocalPlayer;
        }

        /// <summary>
        /// On the server, sends a message to the player something is being done for. Elsewhere it would only reach
        /// the server's own window.
        /// </summary>
        public static void Tell(string text, bool refused)
        {
            if (!IsServer || Main.myPlayer < 0 || Main.myPlayer >= Main.maxPlayers) return;

            Terraria.Chat.ChatHelper.SendChatMessageToClient(Terraria.Localization.NetworkText.FromLiteral(text),
                refused ? new Microsoft.Xna.Framework.Color(230, 190, 110) : new Microsoft.Xna.Framework.Color(170, 170, 170),
                Main.myPlayer);
        }

        /// <summary>
        /// Asks the server to press one of a plugin's keys.
        /// </summary>
        public static void Press(string plugin, string key)
        {
            Write(plugin, "key", key, new string[0]);
        }

        /// <summary>
        /// Asks the server to run one of a plugin's chat commands.
        /// </summary>
        public static void Command(string plugin, string command, string[] args)
        {
            Write(plugin, "cmd", command, args ?? new string[0]);
        }

        private static void Write(string plugin, string kind, string name, string[] args)
        {
            var parts = new List<string>
            {
                DateTime.UtcNow.Ticks.ToString(), Main.myPlayer.ToString(), plugin, kind, name
            };
            parts.AddRange(args);

            try
            {
                File.AppendAllText(FileName, string.Join(Separator.ToString(), parts.ToArray()).Replace('\n', ' ') + "\n");
            }
            catch (Exception)
            {
                Main.NewText("Não deu para falar com o servidor.", 230, 130, 130);
            }
        }

        #endregion

        #region The server

        private static long since = -1;
        private static long position;
        private static readonly System.Diagnostics.Stopwatch sinceLooked = new System.Diagnostics.Stopwatch();
        private static bool started;

        /// <summary>
        /// Starts listening inside the server. The world is only updated while somebody is connected, but the tick
        /// this hangs on comes always, so nothing asked for waits.
        /// </summary>
        public static void Start()
        {
            if (!IsServer || started) return;
            started = true;

            var tick = typeof(Main).GetEvent("OnTickForThirdPartySoftwareOnly");
            if (tick != null) tick.AddEventHandler(null, new Action(Serve));
        }

        /// <summary>
        /// Does what the host asked for since this was last called. Called in every update of the server, and only
        /// looks at the file every half second.
        /// </summary>
        public static void Serve()
        {
            if (!IsServer || sinceLooked.IsRunning && sinceLooked.ElapsedMilliseconds < 500) return;
            sinceLooked.Restart();

            ReloadSettings();

            // Only what is asked after the server started, never what an earlier one left in the file.
            if (since < 0)
            {
                since = DateTime.UtcNow.Ticks;
                Log("servidor pronto para os pedidos do host");
            }

            string text;

            try
            {
                using (var stream = new FileStream(FileName, FileMode.OpenOrCreate, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (stream.Length < position) position = 0;

                    stream.Seek(position, SeekOrigin.Begin);
                    using (var reader = new StreamReader(stream))
                    {
                        text = reader.ReadToEnd();
                    }
                }
            }
            catch (Exception)
            {
                return;
            }

            var end = text.LastIndexOf('\n');
            if (end < 0) return;

            position += System.Text.Encoding.UTF8.GetByteCount(text.Substring(0, end + 1));

            foreach (var line in text.Substring(0, end).Split('\n'))
            {
                var parts = line.Split(Separator);
                if (parts.Length < 5) continue;

                long when;
                int who;
                if (!long.TryParse(parts[0], out when) || when < since || !int.TryParse(parts[1], out who)) continue;

                var args = new string[parts.Length - 5];
                Array.Copy(parts, 5, args, 0, args.Length);

                Run(who, parts[2], parts[3], parts[4], args);
            }
        }

        private static readonly FieldInfo changedOnDisk =
            typeof(Loader).GetField("settingsChangedOnDisk", BindingFlags.NonPublic | BindingFlags.Static);

        private static readonly MethodInfo reloadSettings =
            typeof(Loader).GetMethod("ReloadSettings", BindingFlags.NonPublic | BindingFlags.Static);

        /// <summary>
        /// Reads Plugins.ini again once the game has saved it. The loader only does it in an update hook it skips
        /// inside a server, so the switches flipped in the menu would otherwise never get there.
        /// </summary>
        private static void ReloadSettings()
        {
            if (changedOnDisk == null || reloadSettings == null) return;

            try
            {
                if ((bool) changedOnDisk.GetValue(null)) reloadSettings.Invoke(null, null);
            }
            catch (Exception ex)
            {
                Log("não deu para reler o Plugins.ini: " + ex.Message);
            }
        }

        /// <summary>
        /// Notes what the server did with the host's requests, in the game's folder, since nobody sees its window.
        /// </summary>
        private static void Log(string text)
        {
            try
            {
                File.AppendAllText("ZeniteServidor.log", DateTime.Now.ToString("s") + " " + text + Environment.NewLine);
            }
            catch (Exception)
            {
                // Only for finding out why later.
            }
        }

        /// <summary>
        /// Does one thing for a player. The plugins work on "the player" as the game they were written for knows them,
        /// so for as long as this takes the server takes that player for its own.
        /// </summary>
        private static void Run(int who, string name, string kind, string what, string[] args)
        {
            if (who < 0 || who >= Main.maxPlayers || !Main.player[who].active)
            {
                Log("pedido de quem não está no mundo: " + name + " " + what);
                return;
            }

            // As in the game, where the menu and the keys reach a plugin whether or not it is on.
            var plugin = Loader.GetPlugin(name);
            if (plugin == null) return;

            var before = Main.myPlayer;
            Main.myPlayer = who;

            try
            {
                if (kind == "key")
                {
                    var setting = plugin.GetSetting(what) as Setting<Hotkey>;
                    if (setting != null && setting.Value.Action != null) setting.Value.Action();
                }
                else
                {
                    var commands = plugin as IPluginChatCommand;
                    if (commands != null) commands.OnChatCommand(what, args);
                }

                // Events, the Moon, the clock and the like are only sent to the players along with the rest of the
                // world's state.
                NetMessage.SendData(7);
            }
            catch (Exception ex)
            {
                Log(name + " " + what + " falhou: " + ex);
            }
            finally
            {
                Main.myPlayer = before;
            }
        }

        #endregion
    }
}
