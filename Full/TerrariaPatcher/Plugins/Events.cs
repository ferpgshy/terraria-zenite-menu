using PluginLoader;
using Terraria;
using TranscendPlugins.Shared;
using Terraria.GameContent.Achievements;
using Terraria.GameContent.Events;
using Terraria.ID;
using Keys = Microsoft.Xna.Framework.Input.Keys;

namespace TranscendPlugins
{
    [PluginDescription("Starts and stops world events from the number pad: meteors, blood moons, eclipses, the goblin, " +
                       "frost, pirate and martian invasions, the pumpkin and frost moons, the lunar apocalypse and the Moon Lord. " +
                       "Works in multiplayer, where starting an event is a request the server may refuse and only the server " +
                       "can stop an event. The meteor and starting the lunar apocalypse are single player only.")]
    public class Events : PluginBase
    {
        public Events() : base(enabledByDefault: false)
        { }

        private static readonly HotkeySetting Meteor = new Hotkey
        {
            Key = Keys.NumPad0,
            Action = () =>
            {
                if (ServerLink.Forward("Events", "Meteor")) return;

                // WorldGen.dropMeteor writes tiles, which on a client only exist until the server sends the area back,
                // and message 61 has no id for asking the server to drop one.
                if (Main.netMode == 1)
                {
                    Main.NewText("Só o servidor pode fazer um meteorito cair.", 50, 255, 130);
                    return;
                }

                WorldGen.spawnMeteor = false;
                WorldGen.dropMeteor();
            }
        };
        
        private static readonly HotkeySetting BloodMoon = new Hotkey { Key = Keys.NumPad1, Action = ToggleBloodMoon };
        private static readonly HotkeySetting GoblinArmy = new Hotkey { Key = Keys.NumPad2, Action = () => ToggleInvasion(InvasionID.GoblinArmy) };
        private static readonly HotkeySetting FrostLegion = new Hotkey { Key = Keys.NumPad3, Action = () => ToggleInvasion(InvasionID.SnowLegion) };
        private static readonly HotkeySetting PirateInvasion = new Hotkey { Key = Keys.NumPad4, Action = () => ToggleInvasion(InvasionID.PirateInvasion) };
		private static readonly HotkeySetting SolarEclipse = new Hotkey { Key = Keys.NumPad5, Action = ToggleSolarEclipse };
		private static readonly HotkeySetting PumpkinMoon = new Hotkey { Key = Keys.NumPad6, Action = TogglePumpkinMoon };
		private static readonly HotkeySetting FrostMoon = new Hotkey { Key = Keys.NumPad7, Action = ToggleFrostMoon };
		private static readonly HotkeySetting MartianMadness = new Hotkey { Key = Keys.NumPad8, Action = () => ToggleInvasion(InvasionID.MartianMadness) };
		private static readonly HotkeySetting LunarApocalypse = new Hotkey { Key = Keys.NumPad9, Action = ToggleLunarApocalypse };
		private static readonly HotkeySetting MoonLord = new Hotkey { Key = Keys.Add, Action = ToggleMoonLord };


        
        /// <summary>
        /// The world event ids a client can ask the server to start through message 61. The server applies these
        /// itself and broadcasts the result, which is the only way a client can change world state in multiplayer.
        /// </summary>
        private const int RequestPumpkinMoon = -4, RequestFrostMoon = -5, RequestEclipse = -6, RequestMartianMadness = -7, RequestMoonLord = -8, RequestBloodMoon = -10;

        /// <summary>
        /// The key that starts an invasion, for sending it to the server.
        /// </summary>
        private static string KeyOf(int type)
        {
            if (type == InvasionID.SnowLegion) return "FrostLegion";
            if (type == InvasionID.PirateInvasion) return "PirateInvasion";
            if (type == InvasionID.MartianMadness) return "MartianMadness";
            return "GoblinArmy";
        }

        private static void RequestFromServer(int what)
        {
	        NetMessage.SendData(61, -1, -1, null, Main.myPlayer, what, 0f, 0f, 0, 0, 0);
        }

        private static void RequestFromServer(int what, string refusal)
        {
	        if (refusal != null)
	        {
		        Main.NewText(refusal, 255, 50, 50);
		        return;
	        }

	        RequestFromServer(what);
        }

        private static void ToggleInvasion(int type)
        {
            if (ServerLink.Forward("Events", KeyOf(type))) return;

	        if (Main.invasionType > 0)
            {
	            if (Main.netMode != 1)
	            {
		            // Left with nobody to beat, the game would count it as beaten. The world can be saved by another thread
		            // in the middle of this, so the type comes first.
		            Main.invasionType = 0;
		            Main.invasionSize = 0;
		            Main.invasionDelay = 0;
		            Main.NewText("Invasão parada!", 50, 255, 130);
	            }
	            else
		            Main.NewText("Só o servidor pode parar uma invasão.", 50, 255, 130);
	            return;
            }

	        if (Main.netMode != 1)
		        Main.StartInvasion(type);
	        else
	        {
		        // The server takes an invasion request as the negated invasion id, except for Martian Madness: -4 is
		        // already the Pumpkin Moon, so that one has its own id.
		        RequestFromServer(type == InvasionID.MartianMadness ? RequestMartianMadness : -type);
	        }
        }

        private static void ToggleBloodMoon()
        {
            if (ServerLink.Forward("Events", "BloodMoon")) return;

	        if (Main.bloodMoon)
	        {
		        if (Main.netMode != 1)
			        Main.bloodMoon = false;
		        else
			        Main.NewText("Só o servidor pode parar a Lua de Sangue.", 50, 255, 130);
		        return;
	        }

	        if (Main.netMode != 1)
	        {
		        Main.bloodMoon = true;
		        AchievementsHelper.NotifyProgressionEvent(4);
		        Main.NewText(Lang.misc[8].Value, 50, byte.MaxValue, 130);
	        }
	        else
	        {
		        RequestFromServer(RequestBloodMoon,
			        Main.dayTime ? "O servidor só começa a Lua de Sangue à noite." : null);
	        }
        }

        private static void ToggleSolarEclipse()
        {
            if (ServerLink.Forward("Events", "SolarEclipse")) return;

	        if (Main.eclipse)
	        {
		        if (Main.netMode != 1)
			        Main.eclipse = false;
		        else
			        Main.NewText("Só o servidor pode parar o eclipse.", 50, 255, 130);
		        return;
	        }

	        if (Main.netMode != 1)
	        {
		        Main.eclipse = true;
		        Main.NewText(Lang.misc[20].Value, 50, 255, 130);
	        }
	        else
	        {
		        RequestFromServer(RequestEclipse,
			        Main.dayTime ? null : "O servidor só começa o eclipse de dia.");
	        }
        }

        private static void TogglePumpkinMoon()
        {
            if (ServerLink.Forward("Events", "PumpkinMoon")) return;

	        if (Main.pumpkinMoon)
	        {
		        if (Main.netMode != 1)
			        Main.stopMoonEvent();
		        else
			        Main.NewText("Só o servidor pode parar a Lua de Abóbora.", 50, 255, 130);
		        return;
	        }

	        if (Main.netMode != 1)
		        Main.startPumpkinMoon();
	        else
	        {
		        RequestFromServer(RequestPumpkinMoon,
			        Main.dayTime ? "O servidor só começa a Lua de Abóbora à noite."
			        : DD2Event.Ongoing ? "O servidor não começa a Lua de Abóbora durante o Exército do Ancião."
			        : null);
	        }
        }

        private static void ToggleFrostMoon()
        {
            if (ServerLink.Forward("Events", "FrostMoon")) return;

	        if (Main.snowMoon)
	        {
		        if (Main.netMode != 1)
			        Main.stopMoonEvent();
		        else
			        Main.NewText("Só o servidor pode parar a Lua Congelada.", 50, 255, 130);
		        return;
	        }

	        if (Main.netMode != 1)
		        Main.startSnowMoon();
	        else
	        {
		        RequestFromServer(RequestFrostMoon,
			        Main.dayTime ? "O servidor só começa a Lua Congelada à noite."
			        : DD2Event.Ongoing ? "O servidor não começa a Lua Congelada durante o Exército do Ancião."
			        : null);
	        }
        }

        private static void ToggleLunarApocalypse()
        {
            if (ServerLink.Forward("Events", "LunarApocalypse")) return;

	        if (LunarEventIsRunning())
	        {
		        if (Main.netMode != 1)
		            StopLunarEvent();
		        else
			        Main.NewText("Só o servidor pode parar os Eventos Lunares.", 50, 255, 130);
	        }
	        else
	        {
		        if (Main.netMode != 1)
		            WorldGen.TriggerLunarApocalypse();
		        else
			        Main.NewText("Só o servidor pode começar os Eventos Lunares.", 50, 255, 130);
	        }
        }

        private static void ToggleMoonLord()
        {
            if (ServerLink.Forward("Events", "MoonLord")) return;

	        if (LunarEventIsRunning())
	        {
		        if (Main.netMode != 1)
		            StopLunarEvent();
		        else
			        Main.NewText("Só o servidor pode parar os Eventos Lunares.", 50, 255, 130);
	        }
	        else
	        {
		        if (Main.netMode != 1)
		        {
			        WorldGen.StartImpendingDoom(720);
		        }
		        else
		        {
			        RequestFromServer(RequestMoonLord,
				        !Main.hardMode ? "O servidor só invoca o Senhor da Lua no modo difícil."
				        : !Terraria.NPC.downedGolemBoss ? "O servidor só invoca o Senhor da Lua depois que o Golem for derrotado."
				        : null);
		        }
	        }
        }

        /// <summary>
        /// Whether there is a lunar event to stop. The game does not count one as running during the countdown to
        /// the Moon Lord.
        /// </summary>
        private static bool LunarEventIsRunning()
        {
            return Terraria.NPC.LunarApocalypseIsUp || Terraria.NPC.MoonLordCountdown > 0 ||
                   Terraria.NPC.AnyNPCs(NPCID.MoonLordCore);
        }

        private static void StopLunarEvent()
        {
            Main.NewText("Evento lunar parado!", 50, 255, 130);
            Terraria.NPC.LunarApocalypseIsUp = false;

            // Left running, the countdown would still bring the Moon Lord once it ended.
            Terraria.NPC.MoonLordCountdown = 0;

            for (int i = 0; i < 200; i++)
            {
                if (Main.npc[i].active)
                {
                    switch (Main.npc[i].type)
                    {
                        case NPCID.MoonLordHead:
                        case NPCID.MoonLordHand:
                        case NPCID.MoonLordCore:
                        case NPCID.MoonLordFreeEye:
                        case NPCID.MoonLordLeechBlob:
                        case NPCID.LunarTowerSolar:
                        case NPCID.LunarTowerVortex:
                        case NPCID.LunarTowerNebula:
                        case NPCID.LunarTowerStardust:
                            // Taken away rather than killed, which would count as beating it.
                            Main.npc[i].life = 0;
                            Main.npc[i].active = false;
                            break;
                    }
                }
            }
        }
    }
}
