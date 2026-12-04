using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.Localization;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
    [PluginDescription("Starts and stops parties, lantern nights, sandstorms and nights full of falling stars. " +
                       " Also moves the Moon to its next phase, calls the Travelling Merchant, changes " +
                       "what he sells, brings the residents to you and clears items on the ground. On a server only " +
                       "the party works in full. What the Merchant sells only changes for you, and only the items " +
                       "the server has set aside for you are cleared.")]
    public class WorldActions : PluginBase
    {
        private static readonly HotkeySetting Party = new Hotkey { Action = ToggleParty };
        private static readonly HotkeySetting Lanterns = new Hotkey { Action = ToggleLanterns };
        private static readonly HotkeySetting Sandstorms = new Hotkey { Action = ToggleSandstorm };
        private static readonly HotkeySetting Stars = new Hotkey { Action = ToggleStars };

        private static readonly HotkeySetting MoonPhase = new Hotkey { Action = NextMoonPhase };
        private static readonly HotkeySetting CallMerchant = new Hotkey { Action = CallTheMerchant };
        private static readonly HotkeySetting NewGoods = new Hotkey { Action = ChangeGoods };
        private static readonly HotkeySetting BringResidents = new Hotkey { Action = BringTheResidents };
        private static readonly HotkeySetting ClearItems = new Hotkey { Action = ClearTheItems };

        /// <summary>
        /// The strongest wind there is, not counting what rain adds to it.
        /// </summary>
        private const float StrongWind = 0.8f;

        /// <summary>
        /// The best a night does by itself is five times the usual number of stars.
        /// </summary>
        private const float ManyStars = 20f;

        /// <summary>
        /// Six in the evening, counted from dawn, when the Travelling Merchant leaves.
        /// </summary>
        private const double ClosingTime = 48600.0;

        /// <summary>
        /// How long there is to ask for something that cannot be undone a second time, in milliseconds.
        /// </summary>
        private const int TimeToConfirm = 5000;

        private static readonly Stopwatch sinceAsked = new Stopwatch();

        /// <summary>
        /// The names of the phases in the game's own texts, in the order the game numbers them.
        /// </summary>
        private static readonly string[] moonPhases =
        {
            "FullMoon", "WaningGibbous", "ThirdQuarter", "WaningCrescent", "NewMoon", "WaxingCrescent", "FirstQuarter",
            "WaxingGibbous"
        };

        /// <summary>
        /// There is nothing here to switch on, only things to do.
        /// </summary>
        public override bool RespondsWhileDisabled
        {
            get { return true; }
        }

        public WorldActions() : base(enabledByDefault: false)
        { }

        private static void Say(string text)
        {
            Panel.Tell(text);
        }

        private static void Refuse(string text)
        {
            Panel.Tell(text, true);
        }

        private static bool ServerOwnsWorld()
        {
            if (Main.netMode != 1) return false;

            Refuse("Só funciona no singleplayer.");
            return true;
        }

        #region Events

        /// <summary>
        /// On a server this is the same request a Party Center makes. The server only has that one switch, so it
        /// cannot stop a party the residents are throwing.
        /// </summary>
        private static void ToggleParty()
        {
            if (Main.netMode == 0 && BirthdayParty.PartyIsUp)
            {
                BirthdayParty.ManualParty = false;
                BirthdayParty.GenuineParty = false;
                BirthdayParty.CelebratingNPCs.Clear();
            }
            else
            {
                BirthdayParty.ToggleManualParty();
            }

            Say(Main.netMode != 0 ? "Pedido de festa enviado ao servidor."
                : BirthdayParty.PartyIsUp ? "A festa começou." : "A festa acabou.");
        }

        /// <summary>
        /// Starts the kind of lantern night that comes by itself, which the game ends at dawn or when a boss or
        /// another event comes.
        /// </summary>
        private static void ToggleLanterns()
        {
            if (ServerLink.Forward("WorldActions", "Lanterns")) return;

            if (ServerOwnsWorld()) return;

            if (LanternNight.LanternsUp)
            {
                LanternNight.ManualLanterns = false;
                LanternNight.GenuineLanterns = false;
                Say("A Noite das Lanternas acabou.");
            }
            else if (Main.dayTime)
            {
                Refuse("A Noite das Lanternas só começa à noite.");
            }
            else if (!LanternNight.LanternsCanStart())
            {
                Refuse("Não dá para começar durante outro evento ou com um chefe por perto.");
            }
            else
            {
                LanternNight.GenuineLanterns = true;
                Say("A Noite das Lanternas começou.");
            }
        }

        private static void ToggleSandstorm()
        {
            if (ServerLink.Forward("WorldActions", "Sandstorms")) return;

            if (ServerOwnsWorld()) return;

            if (Sandstorm.Happening)
            {
                Sandstorm.Happening = false;
                Sandstorm.TimeLeft = 0;
                Sandstorm.IntendedSeverity = 0f;
                Say("A Tempestade de Areia acabou.");
                return;
            }

            // With less wind than this it would be over in a minute or two. The wind is then left alone for as long
            // as the game leaves one this strong.
            Main.windSpeedTarget = Main.windSpeedTarget < 0f ? -StrongWind : StrongWind;
            Main.windSpeedCurrent = Main.windSpeedTarget;
            Main.ResetWindCounter(true);
            Main.extremeWindCounter += Main.rand.Next(30, 61);

            // What the game's own private method does, in the same numbers.
            Sandstorm.Happening = true;
            Sandstorm.TimeLeft = Main.rand.Next(28800, 86401);
            Sandstorm.IntendedSeverity = 0.4f + Main.rand.NextFloat();
            Say("A Tempestade de Areia começou no deserto.");
        }

        /// <summary>
        /// The game goes back to the usual number of stars, or draws another, at the next dusk. It is not saved.
        /// </summary>
        private static void ToggleStars()
        {
            if (ServerLink.Forward("WorldActions", "Stars")) return;

            if (ServerOwnsWorld()) return;

            if (Main.dayTime && !Main.remixWorld)
            {
                Refuse("As Estrelas Cadentes só caem à noite.");
            }
            else if (Star.starfallBoost >= ManyStars)
            {
                Star.starfallBoost = 1f;
                Say("A chuva de estrelas parou.");
            }
            else
            {
                Star.starfallBoost = ManyStars;
                Say("A chuva de estrelas começou.");
            }
        }

        #endregion

        private static void NextMoonPhase()
        {
            if (ServerLink.Forward("WorldActions", "MoonPhase")) return;

            if (ServerOwnsWorld()) return;

            Main.moonPhase = (Math.Max(Main.moonPhase, 0) + 1) % moonPhases.Length;
            Say("Fase da Lua: " + Language.GetTextValue("GameUI." + moonPhases[Main.moonPhase]) + ".");
        }

        #region Residents

        private static void CallTheMerchant()
        {
            if (ServerLink.Forward("WorldActions", "CallMerchant")) return;

            if (ServerOwnsWorld()) return;

            if (Terraria.NPC.AnyNPCs(NPCID.TravellingMerchant))
            {
                Refuse("O Caixeiro-viajante já está no mundo.");
            }
            else if (!Main.dayTime || Main.time > ClosingTime)
            {
                Refuse("O Caixeiro-viajante só vem de dia, antes das 18h.");
            }
            else if (Main.eclipse || Main.invasionType > 0)
            {
                Refuse("O Caixeiro-viajante não vem durante um eclipse ou uma invasão.");
            }
            else
            {
                // The game announces him, and does nothing if there is nobody to visit.
                WorldGen.SpawnTravelNPC();

                if (!Terraria.NPC.AnyNPCs(NPCID.TravellingMerchant))
                    Refuse("O Caixeiro-viajante só vem se algum morador tiver casa.");
            }
        }

        /// <summary>
        /// Works on a server too, where the shop is put together from a list the server only sends when he arrives
        /// or the player joins.
        /// </summary>
        private static void ChangeGoods()
        {
            if (!Terraria.NPC.AnyNPCs(NPCID.TravellingMerchant))
            {
                Refuse("O Caixeiro-viajante não está no mundo.");
                return;
            }

            Chest.SetupTravelShop();
            Say("O Caixeiro-viajante trocou os produtos. Abra a loja dele de novo.");
        }

        /// <summary>
        /// Whether residents would be fine where the player is. Unlike the player, they can never go through blocks
        /// or stand on liquids, they drown, lava kills them and Shimmer changes how they look.
        /// </summary>
        private static bool IsOnDryGround()
        {
            // All of them are this wide, and none is taller.
            const int width = 18, height = 40;

            var place = Player.Bottom - new Vector2(width / 2, height);

            // Going through blocks never counts as standing still, but standing on a liquid does, so there has to be
            // a block right under the feet. The feet are left out of the rest because slopes count as whole blocks.
            return Player.velocity.Y == 0f &&
                   Collision.SolidCollision(place + new Vector2(0, height), width, 1, true) &&
                   !Collision.SolidCollision(place, width, height - 16) &&
                   !Collision.LavaCollision(place, width, height) &&
                   !Collision.WetCollision(place, width, height);
        }

        /// <summary>
        /// Stands every resident where the player is. The Old Man, the Skeleton Merchant and whoever still has to be
        /// rescued belong where they are.
        /// </summary>
        private static void BringTheResidents()
        {
            if (ServerLink.Forward("WorldActions", "BringResidents")) return;

            if (ServerOwnsWorld()) return;

            if (!IsOnDryGround())
            {
                Refuse("Fique em pé em chão firme e seco, com Atravessar blocos desligado.");
                return;
            }

            var count = 0;

            foreach (var npc in Main.npc)
            {
                if (npc == null || !npc.active || !npc.townNPC || npc.type == NPCID.OldMan ||
                    npc.type == NPCID.SkeletonMerchant || NPCID.Sets.BoundTownNPCs[npc.type])
                    continue;

                npc.Bottom = Player.Bottom;
                npc.velocity = Vector2.Zero;
                npc.netUpdate = true;
                count++;
            }

            if (count == 0) Refuse("Este mundo não tem moradores.");
            else Say("Moradores trazidos: " + count + ". À noite, eles voltam para casa.");
        }

        #endregion

        /// <summary>
        /// Keeps boss bags. On a server an item can only be removed by whoever the server has set it aside for, which
        /// is the player it is about to be pulled to. Items that only exist for one player, as boss bags do there,
        /// are not on the server at all.
        /// </summary>
        private static void ClearTheItems()
        {
            if (!ServerLink.IsServer && (!sinceAsked.IsRunning || sinceAsked.ElapsedMilliseconds > TimeToConfirm))
            {
                sinceAsked.Restart();
                Refuse("Isso apaga os itens do chão. Use de novo para confirmar.");
                return;
            }

            sinceAsked.Reset();

            if (ServerLink.Forward("WorldActions", "ClearItems")) return;

            var count = 0;

            for (var i = 0; i < Main.maxItems; i++)
            {
                var item = Main.item[i];
                if (item == null || item.IsAir || ItemID.Sets.RecoverableImportantItem[item.type]) continue;

                if (Main.netMode == 1 && !item.instanced && item.playerIndexTheItemIsReservedFor != Main.myPlayer)
                    continue;

                item.TurnToAirAndSync();
                count++;
            }

            if (count == 0) Refuse("Nenhum item para limpar.");
            else Say("Itens do chão apagados: " + count + ".");
        }
    }
}
