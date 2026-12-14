using System;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using CAmod.Players;

namespace CAmod.Systems
{
    public sealed class BloodGodHeartPrioritySystem : ModSystem
    {
        private Hook preKillHook;
        private delegate bool OriginalPreKill(Player player, double damage, int hitDirection,
            bool pvp, ref bool playSound, ref bool genGore, ref PlayerDeathReason damageSource);
        private delegate bool PriorityPreKill(OriginalPreKill orig, Player player, double damage,
            int hitDirection, bool pvp, ref bool playSound, ref bool genGore,
            ref PlayerDeathReason damageSource);

        public override void Load()
        {
            // PlayerLoader aggregates every ModPlayer.PreKill with &=, so returning
            // false inside our ModPlayer alone cannot prevent other revives consuming.
            var method = typeof(PlayerLoader).GetMethod(nameof(PlayerLoader.PreKill));
            preKillHook = new Hook(method, (PriorityPreKill)PreKillFirst);
        }

        private static bool PreKillFirst(OriginalPreKill orig, Player player, double damage,
            int hitDirection, bool pvp, ref bool playSound, ref bool genGore,
            ref PlayerDeathReason damageSource)
        {
            if (player.GetModPlayer<BloodGodHeartPlayer>().TryPreventDeath(ref playSound, ref genGore))
                return false;
            return orig(player, damage, hitDirection, pvp, ref playSound, ref genGore, ref damageSource);
        }

        public override void Unload()
        {
            preKillHook?.Dispose();
            preKillHook = null;
        }
    }
}
