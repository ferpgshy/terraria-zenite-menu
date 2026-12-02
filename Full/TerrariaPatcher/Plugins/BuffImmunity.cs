using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.ID;
using TranscendPlugins.Shared;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
    [PluginDescription("Makes you permanently immune to the listed debuffs, and strips them if you already have them.")]
    public class BuffImmunity : PluginBase, IPluginPlayerUpdateBuffs, IPresetList
    {
        [SettingIds(typeof(BuffID))]
        [SettingDescription("The debuffs you are permanently immune to.")]
        private static readonly Setting<int[]> Buffs = new[]
        {
            BuffID.ManaSickness, BuffID.Blackout, BuffID.Darkness, BuffID.Webbed
        };

        private static readonly string[] Names = { "Todos os ruins", "Nenhum" };
        private static readonly int[][] Presets = { HarmfulBuffs.All.ToArray(), new int[0] };

        public BuffImmunity() : base(false, Keys.None)
        { }

        public bool Takes(int id)
        {
            return HarmfulBuffs.All.Contains(id);
        }

        public string[] PresetNames
        {
            get { return Names; }
        }

        public int Preset
        {
            get { return Array.FindIndex(Presets, preset => new HashSet<int>(preset).SetEquals(Buffs.Value)); }
            set { if (value >= 0 && value < Presets.Length) Buffs.Value = Presets[value]; }
        }

        public void OnPlayerUpdateBuffs(Player player)
        {
            // What other players are immune to is up to their own game.
            if (player.whoAmI != Main.myPlayer) return;

            foreach (var type in Buffs.Value)
            {
                if (type <= 0 || type >= player.buffImmune.Length) continue;

                for (int j = player.buffType.Length - 1; j >= 0; j--)
                {
                    if (player.buffType[j] == type)
                        player.DelBuff(j);
                }
                player.buffImmune[type] = true;
            }
        }
    }
}
