using System;
using CAmod.Players;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Systems
{
    public sealed class BloodMageRegenTracking : ModSystem
    {
        public override void Load() => IL_Player.UpdateLifeRegen += TrackRegenWrites;
        public override void Unload() => IL_Player.UpdateLifeRegen -= TrackRegenWrites;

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