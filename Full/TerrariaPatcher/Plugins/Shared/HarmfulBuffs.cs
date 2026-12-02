using System.Collections.Generic;
using Terraria.ID;

namespace TranscendPlugins.Shared
{
    /// <summary>
    /// The effects that only ever do harm.
    /// </summary>
    /// <remarks>
    /// The game has a list of debuffs, but they are all that cannot be taken off by hand, and some of them are good.
    /// Left out are Potion Sickness, as the wait between potions is kept apart from it, and what the Wall of Flesh does
    /// to whoever tries to get away.
    /// </remarks>
    public static class HarmfulBuffs
    {
        public static readonly HashSet<int> All = new HashSet<int>
        {
            BuffID.Poisoned, BuffID.Venom, BuffID.AcceleratePoisons, BuffID.PotentAcid, BuffID.ChlorophyteSpore,
            BuffID.OnFire, BuffID.OnFire3, BuffID.Burning, BuffID.CursedInferno, BuffID.ShadowFlame, BuffID.Oiled,
            BuffID.Chilled, BuffID.Frozen, BuffID.Frostburn, BuffID.Frostburn2, BuffID.Wet, BuffID.Slimed,
            BuffID.Electrified, BuffID.BlueLightning, BuffID.RedLightning, BuffID.Bleeding, BuffID.Rabies,
            BuffID.Suffocation, BuffID.MoonLeech, BuffID.Hunger, BuffID.Starving,

            BuffID.Darkness, BuffID.Blackout, BuffID.Obstructed, BuffID.Confused, BuffID.VortexDebuff,
            BuffID.Slow, BuffID.Dazed, BuffID.OgreSpit, BuffID.Webbed, BuffID.Stoned, BuffID.WindPushed,

            BuffID.Cursed, BuffID.Silenced, BuffID.Weak, BuffID.BrokenArmor, BuffID.Ichor, BuffID.BetsysCurse,
            BuffID.WitheredArmor, BuffID.WitheredWeapon, BuffID.ManaSickness, BuffID.ChaosState,

            BuffID.Stinky, BuffID.GelBalloonBuff, BuffID.ShadowCandle
        };
    }
}
