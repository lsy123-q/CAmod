using System;
using System.Collections.Generic;
using CalamityMod.Projectiles.Magic;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Systems
{
    public sealed class MagicAcceleratorMagnetSystem : ModSystem
    {
        private readonly List<ILHook> hooks = new();

        // Exclude the orbs and their beams, including Void Vortex's secondary orbs.
        public static bool IsMagnetProjectile(Projectile p) => p.ModProjectile is
            MagneticOrb or MagneticBeam or ClimaxProj or ClimaxBeam or VoidVortexProj;

        public override void Load()
        {
            Patch<MagneticOrb>(550f);
            Patch<ClimaxProj>(800f);
            Patch<VoidVortexProj>(1000f);
        }

        private void Patch<T>(float originalRange) where T : ModProjectile
        {
            hooks.Add(new ILHook(typeof(T).GetMethod(nameof(ModProjectile.AI)), il =>
            {
                var cursor = new ILCursor(il);
                bool patched = false;
                while (cursor.TryGotoNext(MoveType.After, i => i.MatchLdcR4(originalRange)))
                {
                    // Only change target acquisition, preserving unrelated homing and movement.
                    bool targetSearch = false;
                    for (int j = cursor.Index; j < Math.Min(cursor.Index + 10, il.Body.Instructions.Count); j++)
                    {
                        var instruction = il.Body.Instructions[j];
                        if (instruction.OpCode.FlowControl == FlowControl.Call)
                        {
                            targetSearch = instruction.Operand is MethodReference method && method.Name == "ClosestNPCAt";
                            break;
                        }
                    }
                    if (!targetSearch) continue;
                    cursor.Emit(OpCodes.Ldarg_0);
                    cursor.EmitDelegate<Func<float, ModProjectile, float>>((range, modProjectile) =>
                    {
                        int owner = modProjectile.Projectile.owner;
                        return owner >= 0 && owner < Main.maxPlayers && Main.player[owner].active
                            && Main.player[owner].GetModPlayer<Players.MagicAcceleratorPlayer>().Equipped
                            ? range * 1.5f : range;
                    });
                    patched = true;
                }
                if (!patched) throw new InvalidOperationException("Magic Accelerator: target range not found in " + typeof(T).Name);
            }));
        }

        public override void Unload()
        {
            foreach (var hook in hooks) hook.Dispose();
            hooks.Clear();
        }
    }
}
