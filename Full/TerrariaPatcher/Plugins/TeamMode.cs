using System;
using System.IO;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared.Team;

namespace TranscendPlugins
{
    [PluginDescription("Modo Zênite: everyone with the menu in the same world shares one room on the Zênite server, " +
                       "and the base's protection, the Pilha Rápida's chests and the trash list they follow stay the " +
                       "same for all of them, as anyone changes them.")]
    public class TeamMode : PluginBase, IPluginPreUpdate, IPluginChatCommand, IPluginPlayerPreUpdate, IPluginPlayerUpdate
    {
        [SettingDescription("Whether the Modo Zênite is on: in the room of the world being played.")]
        private static readonly Setting<bool> Active = false;

        [SettingDescription("Keeps the base's protection the same as the room's.")]
        private static readonly Setting<bool> FollowProtection = true;

        [SettingDescription("Keeps which chest takes which kind the same as the room's.")]
        private static readonly Setting<bool> FollowChests = true;

        [SettingDescription("Keeps the automatic trash's list the same as the room's.")]
        private static readonly Setting<bool> FollowTrash = false;

        private static bool reported;

        /// <summary>
        /// Always on, as the menu's service: a plugin that is off has no updates, and could never leave the room.
        /// </summary>
        public TeamMode() : base(true, Keys.None)
        {
        }

        public void OnPreUpdate()
        {
            if (Main.dedServ) return;

            try
            {
                TeamSync.Follow[TeamSync.Protection] = FollowProtection.Value;
                TeamSync.Follow[TeamSync.Chests] = FollowChests.Value;
                TeamSync.Follow[TeamSync.Trash] = FollowTrash.Value;
                TeamSync.Update(Enabled && Active.Value);
            }
            catch (Exception ex)
            {
                // A hook that throws switches the plugin off for good.
                if (reported) return;

                reported = true;
                File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " " + ex + Environment.NewLine);
            }
        }

        /// <summary>
        /// Before each other player's update: their sword at the size their game has it.
        /// </summary>
        public void OnPlayerPreUpdate(Player player)
        {
            if (Main.dedServ) return;

            try
            {
                TeamLook.BeforeUpdate(player);
            }
            catch (Exception ex)
            {
                Report(ex);
            }
        }

        /// <summary>
        /// After each player's update: this player's swing noted for the others, and on the others what they have on.
        /// </summary>
        public void OnPlayerUpdate(Player player)
        {
            if (Main.dedServ) return;

            try
            {
                if (player.whoAmI == Main.myPlayer) TeamLook.Noticed(player);
                else TeamLook.AfterUpdate(player, TeamSync.MemberNamed(player.name));
            }
            catch (Exception ex)
            {
                Report(ex);
            }
        }

        private static void Report(Exception ex)
        {
            if (reported) return;

            reported = true;
            File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " " + ex + Environment.NewLine);
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "zenite" && command != "zênite") return false;

            Active.Value = !Active.Value;
            Main.NewText(Active.Value ? "Modo Zênite ligado. " + TeamSync.Status : "Modo Zênite desligado.", 120, 200, 255);
            return true;
        }
    }
}
