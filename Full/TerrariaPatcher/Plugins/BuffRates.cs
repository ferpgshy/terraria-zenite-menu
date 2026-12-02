using PluginLoader;
using Terraria;
using Terraria.ID;
using TranscendPlugins.Shared.Extensions;

namespace TranscendPlugins
{
    [PluginDescription("Rewrites how strong the combat buff potions are. Each setting is the buff's bonus as a fraction, " +
                       "so 0.1 is the vanilla 10% for Wrath. Buff and item tooltips are updated to match.")]
    public class BuffRates : PluginBase, IPluginInitialize, IPluginPlayerUpdateBuffs
    {
        public BuffRates() : base(enabledByDefault: false)
        { }

        private static class Indices
        {
            public const int Magic = 7;
            public const int IceBarrier = 62;
            public const int Endurance = 114;
            public const int Rage = 115;
            public const int Wrath = 117;
        }

        private static readonly Setting<float> Wrath = 0.1f;
        private static readonly Setting<float> Rage = 0.1f;
        private static readonly Setting<float> Endurance = 0.1f;
        private static readonly Setting<float> IceBarrier = 0.25f;
        private static readonly Setting<float> Magic = 0.2f;

        public void OnInitialize()
        {
            DescribeBuffs();

            foreach (var setting in Settings)
                setting.Changed += DescribeBuffs;
        }

        private static void DescribeBuffs()
        {
            Lang._buffDescriptionCache[Indices.Magic].SetValue((Magic * 100) + "% de aumento nos danos por magia");
            Lang._buffDescriptionCache[Indices.Endurance].SetValue("Redução de " + (Endurance * 100) + "% nos danos");
            Lang._buffDescriptionCache[Indices.IceBarrier].SetValue("Redução de " + (IceBarrier * 100) + "% nos danos sofridos");
            Lang._buffDescriptionCache[Indices.Rage].SetValue("Aumento de " + (Rage * 100) + "% na chance de acerto crítico");
            Lang._buffDescriptionCache[Indices.Wrath].SetValue((Wrath * 100) + "% de aumento nos danos");
            Lang._itemTooltipCache[ItemID.MagicPowerPotion].SetValue((Magic * 100) + "% de aumento nos danos por magia");
            Lang._itemTooltipCache[ItemID.EndurancePotion].SetValue("Danos sofridos reduzidos em " + (Endurance * 100) + "%");
            Lang._itemTooltipCache[ItemID.RagePotion].SetValue("Aumento de " + (Rage * 100) + "% na chance de acerto crítico");
            Lang._itemTooltipCache[ItemID.WrathPotion].SetValue("Aumenta os danos causados em " + (Wrath * 100) + "%");
        }

        public void OnPlayerUpdateBuffs(Player player)
        {
            for (int k = 0; k < Player.maxBuffs; k++)
            {
                if (player.buffType[k] > 0 && player.buffTime[k] > 0)
                {
                    switch (player.buffType[k])
                    {
                        case Indices.Magic:
                            player.magicDamage += Magic - 0.2f;
                            break;
                        case Indices.IceBarrier:
                            if (player.statLife <= player.statLifeMax2 * 0.5)
                            {
                                player.endurance += IceBarrier - 0.25f;
                            }
                            break;
                        case Indices.Endurance:
                            player.endurance += Endurance - 0.1f;
                            break;
                        case Indices.Rage:
                            var r = (int) (Rage * 100) - 10;
                            player.meleeCrit += r;
                            player.rangedCrit += r;
                            player.magicCrit += r;
                            break;
                        case Indices.Wrath:
                            var w = Wrath - 0.1f;
                            player.meleeDamage += w;
                            player.rangedDamage += w;
                            player.magicDamage += w;
                            player.minionDamage += w;
                            break;
                    }
                }
            }
        }
    }
}
