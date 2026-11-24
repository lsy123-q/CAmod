using System;
using System.Collections.Generic;
using System.Reflection;
using CAmod.Players;
using CalamityMod.CalPlayer;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Systems
{
    public sealed class LumenAegisCalamitySystem : ModSystem
    {
        private readonly List<IDisposable> hooks = new();
        internal static int AdrenalinePauseAfterHit { get; private set; } = 60;
        private delegate void LoseAdrenalineOriginal(CalamityPlayer cal, Player.HurtInfo info, bool shield);

        public override void Load()
        {
            try
            {
                // Calamity keeps this balancing value internal; resolve it once at load.
                var pause = typeof(CalamityMod.Balancing.BalancingConstants).GetField("AdrenalinePauseAfterDamage",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (pause?.GetValue(null) is int pauseTicks)
                    AdrenalinePauseAfterHit = pauseTicks;
                const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                foreach (string name in new[] { "ModifyHitByNPC", "ModifyHitByProjectile" })
                {
                    MethodInfo method = typeof(CalamityPlayer).GetMethod(name, flags)
                        ?? throw new MissingMethodException(typeof(CalamityPlayer).FullName, name);
                    hooks.Add(new ILHook(method, ExcludeLumenFromAdrenalineDR));
                }
                MethodInfo loss = typeof(CalamityPlayer).GetMethod("LoseAdrenalineOnHurt", flags)
                    ?? throw new MissingMethodException(typeof(CalamityPlayer).FullName, "LoseAdrenalineOnHurt");
                hooks.Add(new Hook(loss, (Action<LoseAdrenalineOriginal, CalamityPlayer, Player.HurtInfo, bool>)FilterLoss));
            }
            catch
            {
                DisposeHooks();
                throw;
            }
        }

        private static void ExcludeLumenFromAdrenalineDR(ILContext il)
        {
            var cursor = new ILCursor(il);
            bool found = false;
            while (cursor.TryGotoNext(MoveType.After, instruction => instruction.OpCode == OpCodes.Call
                && instruction.Operand is MethodReference method && method.Name == "GetAdrenalineDR"
                && method.DeclaringType.FullName == "CalamityMod.CalamityUtils"))
            {
                cursor.Emit(OpCodes.Ldarg_0);
                cursor.EmitDelegate<Func<float, CalamityPlayer, float>>((dr, cal) =>
                    cal.Player.GetModPlayer<LumenAegisPlayer>().HasReadyOrActiveShield ? 0f : dr);
                found = true;
            }
            if (!found) throw new InvalidOperationException("Calamity adrenaline DR call changed.");
        }

        private static void FilterLoss(LoseAdrenalineOriginal original, CalamityPlayer cal,
            Player.HurtInfo info, bool shield)
        {
            // Lumen already deducted exactly half for this hit, including shield overflow.
            if (!cal.Player.GetModPlayer<LumenAegisPlayer>().LumenAdrenalineHandled)
                original(cal, info, shield);
        }

        public override void Unload() => DisposeHooks();
        private void DisposeHooks()
        {
            for (int i = hooks.Count - 1; i >= 0; i--)
            {
                try { hooks[i].Dispose(); }
                catch (Exception exception) { Mod.Logger.Warn("Could not detach Lumen compatibility hook.", exception); }
            }
            hooks.Clear();
        }
    }
}
