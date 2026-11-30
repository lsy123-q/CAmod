using System;
using System.Reflection;
using CAmod.Players;
using CalamityMod.CalPlayer;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Systems
{
    public sealed class UnlimitedAccessoryCompatibilitySystem : ModSystem
    {
        private Hook freeDodgeHook, consumableDodgeHook;
        private delegate bool DodgeOrig(CalamityPlayer cal, Player.HurtInfo info);
        public override void Load()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public;
            freeDodgeHook = new Hook(typeof(CalamityPlayer).GetMethod("FreeDodge", flags),
                (Func<DodgeOrig, CalamityPlayer, Player.HurtInfo, bool>)FreeDodge);
            consumableDodgeHook = new Hook(typeof(CalamityPlayer).GetMethod("ConsumableDodge", flags),
                (Func<DodgeOrig, CalamityPlayer, Player.HurtInfo, bool>)ConsumableDodge);
        }
        private static bool FreeDodge(DodgeOrig original, CalamityPlayer cal, Player.HurtInfo info)
        {
            bool absorbed = cal.freeDodgeFromShieldAbsorption;
            bool result = original(cal, info);
            if (absorbed && result) cal.Player.GetModPlayer<UnlimitedPlayer>().NotifyShieldHit();
            return result;
        }
        private static bool ConsumableDodge(DodgeOrig original, CalamityPlayer cal, Player.HurtInfo info)
        {
            bool evolution = cal.evolution && cal.procDodgeEffects;
            bool result = original(cal, info);
            if (evolution && result) cal.Player.GetModPlayer<UnlimitedPlayer>().NotifyEvolutionDodge();
            return result;
        }
        public override void Unload()
        {
            consumableDodgeHook?.Dispose(); freeDodgeHook?.Dispose();
            consumableDodgeHook = freeDodgeHook = null;
        }
    }
}
