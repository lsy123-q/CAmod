using System;
using CAmod.Players;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ModLoader;
using CalamityMod;

namespace CAmod.Systems
{
    public sealed class BloodMageRegenTracking : ModSystem
    {
        public override void Load()
        {
            On_Player.UpdateLifeRegen += UpdateRegen;
            IL_Player.UpdateLifeRegen += PatchRegen;
        }
        public override void Unload()
        {
            On_Player.UpdateLifeRegen -= UpdateRegen;
            IL_Player.UpdateLifeRegen -= PatchRegen;
        }
        private static void UpdateRegen(On_Player.orig_UpdateLifeRegen orig, Player player)
        {
            var blood = player.GetModPlayer<BloodMagePlayer>();
            var cal = player.Calamity();
            bool equipped = blood.bloodMageEquipped;
            bool suppress = blood.SuppressLifeRegen;
            bool disabled = cal.noLifeRegen;
            // Evaluate normal regen for cooldown acceleration, suppressing only its
            // HP writes below. Other healing no longer passes through rejection.
            if (suppress) cal.noLifeRegen = false;
            try { orig(player); }
            finally { cal.noLifeRegen = disabled || suppress; }
            if (equipped)
            {
                blood.cachedRegenPerSecond = player.lifeRegen / 2f;
                if (suppress && player.lifeRegen > 0) player.lifeRegen = 0;
                if (suppress && player.lifeRegenCount > 0) player.lifeRegenCount = 0;
            }
        }
        private static void PatchRegen(ILContext il)
        {
            var c = new ILCursor(il);
            if (!c.TryGotoNext(MoveType.After, i => i.MatchCall(typeof(PlayerLoader), nameof(PlayerLoader.UpdateBadLifeRegen)))
                || !c.TryGotoNext(MoveType.After, i => i.MatchStfld<Player>(nameof(Player.lifeRegenTime))))
                throw new InvalidOperationException("Recovery: regen timer write missing");
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate<Action<Player>>(p =>
            {
                p.lifeRegenTime += p.GetModPlayer<RecoveryGrowthPlayer>().TimerBonus;
            });
            PatchAdditiveNaturalRegen(il);
            c.Index = 0;
            while (c.TryGotoNext(MoveType.Before, i => i.MatchStfld<Player>(nameof(Player.statLife))))
            {
                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate<Func<int, Player, int>>((value, p) =>
                {
                    int gain = value - p.statLife;
                    if (gain <= 0) return value;
                    if (p.GetModPlayer<BloodMagePlayer>().SuppressLifeRegen) return p.statLife;
                    p.GetModPlayer<RecoveryGrowthPlayer>().EmitRecovery(gain);
                    return value;
                });
                c.Index++;
            }
        }
        private delegate void NaturalAdjustment(Player player, ref float regen);
        private static void PatchAdditiveNaturalRegen(ILContext il)
        {
            var c = new ILCursor(il);
            // First Crimson check controls the timer; the second begins natural
            // regen multipliers (Crimson, Shiny Stone, Campfire, then ModPlayers).
            if (!c.TryGotoNext(MoveType.After, i => i.MatchLdfld<Player>(nameof(Player.crimsonRegen)))
                || !c.TryGotoNext(MoveType.Before, i => i.MatchLdfld<Player>(nameof(Player.crimsonRegen))))
                throw new InvalidOperationException("Recovery: natural regen multiplier start missing");
            var scan = new ILCursor(il) { Index = c.Index + 1 };
            int regenLocal = -1;
            if (!scan.TryGotoNext(MoveType.Before, i => i.MatchLdloc(out regenLocal)))
                throw new InvalidOperationException("Recovery: natural regen local missing");
            c.Index--; // Insert before the Player instance load for the Crimson check.
            c.Emit(OpCodes.Ldarg_0);
            c.Emit(OpCodes.Ldloc, regenLocal);
            c.EmitDelegate<Action<Player, float>>((p, value) =>
                p.GetModPlayer<RecoveryGrowthPlayer>().BaseNaturalRegen = value);
            if (!c.TryGotoNext(MoveType.After,
                i => i.MatchCall(typeof(PlayerLoader), nameof(PlayerLoader.NaturalLifeRegen))))
                throw new InvalidOperationException("Recovery: natural regen hooks missing");
            c.Emit(OpCodes.Ldarg_0);
            c.Emit(OpCodes.Ldloca, regenLocal);
            c.EmitDelegate<NaturalAdjustment>((Player p, ref float regen) =>
            {
                var recovery = p.GetModPlayer<RecoveryGrowthPlayer>();
                // Respect effects such as Regenerator which intentionally erase regen.
                if (regen > 0f && recovery.NaturalRegenBonus > 0f)
                    regen = Math.Max(regen, Math.Max(0f, recovery.BaseNaturalRegen) * (1f + recovery.NaturalRegenBonus));
            });
        }
    }
}
