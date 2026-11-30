using System;
using CalamityMod;
using CalamityMod.CalPlayer;
using CalamityMod.Enums;
using MonoMod.RuntimeDetour;
using CAmod.Players;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Systems
{
    public sealed class BloodMageRegenTracking : ModSystem
    {
        private ILHook bloodfinHook, candleHook;
        public override void Load()
        {
            IL_Player.UpdateLifeRegen += TrackRegenWrites;
            bloodfinHook = new ILHook(typeof(CalamityPlayer).GetMethod(nameof(CalamityPlayer.UpdateBadLifeRegen)),
                il => RedirectPeriodicHeal(il, nameof(CalamityPlayer.bloodfinBoost)));
            candleHook = new ILHook(typeof(CalamityPlayer).GetMethod(nameof(CalamityPlayer.UpdateLifeRegen)),
                il => RedirectPeriodicHeal(il, nameof(CalamityPlayer.pinkCandle)));
        }
        public override void Unload()
        {
            IL_Player.UpdateLifeRegen -= TrackRegenWrites;
            bloodfinHook?.Dispose(); bloodfinHook = null;
            candleHook?.Dispose(); candleHook = null;
        }
        private static void RedirectPeriodicHeal(ILContext il, string effectField)
        {
            var cursor = new ILCursor(il);
            if (!cursor.TryGotoNext(MoveType.After, i => i.MatchLdfld<CalamityPlayer>(effectField)) ||
                !cursor.TryGotoNext(MoveType.Before, i => i.MatchCall(typeof(CalamityUtils), nameof(CalamityUtils.HealPlayer))))
                throw new InvalidOperationException("Blood Mage: periodic heal call not found for " + effectField);
            cursor.Remove();
            cursor.EmitDelegate<Action<Player, int, HealTextType>>((player, amount, textType) =>
            {
                var blood = player.GetModPlayer<BloodMagePlayer>();
                // These two effects count as regen: their rate feeds the cooldown,
                // rather than restoring HP or producing rejected-heal text.
                if (blood.bloodMageEquipped || blood.vampCooldown > 0f) return;
                player.HealPlayer(amount, textType);
            });
        }

        private static void TrackRegenWrites(ILContext il)
        {
            var cursor = new ILCursor(il);
            int writes = 0;
            while (cursor.TryGotoNext(MoveType.Before,
                instruction => instruction.MatchStfld<Player>(nameof(Player.statLife))))
            {
                // Stack contains the player and new HP; record the native regen delta
                // without changing either the pending value or the vanilla regen formula.
                cursor.Emit(OpCodes.Ldarg_0);
                cursor.EmitDelegate<Func<int, Player, int>>((newLife, player) =>
                {
                    var blood = player.GetModPlayer<BloodMagePlayer>();
                    if (blood.bloodMageEquipped || blood.vampCooldown > 0f)
                        blood.NaturalRegenThisTick += Math.Max(0, newLife - player.statLife);
                    return newLife;
                });
                cursor.Index++; // Pass the original stfld rather than patching it again.
                writes++;
            }
            if (writes == 0)
                throw new InvalidOperationException("Blood Mage: no native life regeneration writes found.");
        }
    }
}