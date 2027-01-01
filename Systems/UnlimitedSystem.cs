using System;
using System.Reflection;
using CAmod.Players;
using CalamityMod;
using CalamityMod.CalPlayer;
using CalamityMod.UI.Rippers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Systems
{
    public sealed class UnlimitedSystem : ModSystem
    {
        private ILHook damageHook, variationHook;
        private Hook drawHook, barHook, shakeHook;
        private Asset<Texture2D> bar, fullAnimation;
        private static FieldInfo barField, animationField;
        private static bool drawingUnlimited;
        [ThreadStatic] private static int pendingOwner;
        [ThreadStatic] private static int pendingTarget;
        [ThreadStatic] private static bool pendingHit;
        [ThreadStatic] private static Action<float> pendingVariation;
        [ThreadStatic] private static bool pendingAdrenaline;
        [ThreadStatic] private static int adrenalineOwner, adrenalineTarget;
        [ThreadStatic] private static float adrenalineFraction;
        internal static void PrepareAdrenalineHit(int owner, int target, float fraction)
        { pendingAdrenaline = true; adrenalineOwner = owner; adrenalineTarget = target; adrenalineFraction = fraction; }
        private delegate void HitCapture(ref NPC.HitModifiers modifiers, float damage, bool variation);
        private delegate void DrawOrig(SpriteBatch batch, Player player);
        private delegate void BarOrig(SpriteBatch batch, CalamityPlayer player, Vector2 position);
        private delegate Vector2 ShakeOrig();

        internal static void PrepareHit(int owner, int target)
        { pendingOwner = owner; pendingTarget = target; pendingHit = true; }

        public override void Load()
        {
            variationHook = new ILHook(typeof(NPC.HitModifiers).GetMethod(nameof(NPC.HitModifiers.GetDamage)), PatchVariation);
            damageHook = new ILHook(typeof(NPC.HitModifiers).GetMethod(nameof(NPC.HitModifiers.ToHitInfo)), PatchHit);
            if (Main.dedServ) return;
            bar = ModContent.Request<Texture2D>("CAmod/UI/UnlimitedBar");
            fullAnimation = ModContent.Request<Texture2D>("CAmod/UI/UnlimitedFullAnimation");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            barField = typeof(RipperUI).GetField("adrenBarTex", flags);
            animationField = typeof(RipperUI).GetField("adrenAnimTex", flags) ?? throw new MissingFieldException("RipperUI.adrenAnimTex");
            if (barField == null) throw new MissingFieldException("RipperUI.adrenBarTex");
            drawHook = new Hook(typeof(RipperUI).GetMethod("Draw", flags), (Action<DrawOrig, SpriteBatch, Player>)Draw);
            barHook = new Hook(typeof(RipperUI).GetMethod("DrawAdrenalineBar", flags), (Action<BarOrig, SpriteBatch, CalamityPlayer, Vector2>)DrawBar);
            shakeHook = new Hook(typeof(RipperUI).GetMethod("GetShakeOffset", flags), (Func<ShakeOrig, Vector2>)Shake);
        }

        private static void PatchHit(ILContext il)
        {
            var cursor = new ILCursor(il);
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.Emit(OpCodes.Ldarg_1);
            cursor.Emit(OpCodes.Ldarg_S, (byte)4);
            cursor.EmitDelegate<HitCapture>(CaptureHit);
        }

        private static void PatchVariation(ILContext il)
        {
            var cursor = new ILCursor(il);
            if (!cursor.TryGotoNext(MoveType.Before, i => i.MatchCall(typeof(Main), nameof(Main.DamageVar))))
                throw new InvalidOperationException("Unlimited: damage variation call not found.");
            cursor.Remove();
            cursor.EmitDelegate<Func<float, int, float, int>>((damage, percent, luck) =>
            {
                int result = Main.DamageVar(damage, percent, luck);
                var capture = pendingVariation; pendingVariation = null;
                capture?.Invoke(damage != 0f ? result / damage : 1f);
                return result;
            });
        }

        private static void CaptureHit(ref NPC.HitModifiers modifiers, float baseDamage, bool damageVariation)
        {
            GodSlayerScorchPlayer.Capture(ref modifiers, baseDamage);
            bool unlimited = pendingHit, adrenaline = pendingAdrenaline;
            pendingHit = pendingAdrenaline = false;
            if (!unlimited && !adrenaline) return;
            int owner = unlimited ? pendingOwner : adrenalineOwner;
            int target = unlimited ? pendingTarget : adrenalineTarget;
            float removedFraction = adrenalineFraction;
            if (owner < 0 || owner >= Main.maxPlayers) return;
            var state = Main.player[owner].GetModPlayer<UnlimitedPlayer>();
            unlimited &= state.Active && modifiers.DamageType.CountsAsClass(DamageClass.Magic);
            adrenaline &= !unlimited;
            if (!unlimited && !adrenaline) return;
            float variation = 1f;
            pendingVariation = damageVariation && !modifiers.SuperArmor ? value => variation = value : null;
            var original = modifiers;
            var alternative = modifiers;
            alternative.SourceDamage *= unlimited ? 1f + state.ProcDamageMultiplier : 1f - removedFraction;
            modifiers.ModifyHitInfo += (ref NPC.HitInfo hit) =>
            {
                pendingVariation = null;
                var current = original; var counterfactual = alternative;
                current.TargetDamageMultiplier *= variation;
                counterfactual.TargetDamageMultiplier *= variation;
                int normal = current.GetDamage(baseDamage, hit.Crit);
                int other = counterfactual.GetDamage(baseDamage, hit.Crit);
                int damage = Math.Max(0, unlimited ? other - normal : normal - other);
                // Both counterfactual hits can clamp to 1 under high defense/DR.
                // A successful Unlimited proc still deals the minimum hit, rather than disappearing.
                if (unlimited) damage = Math.Max(1, damage);
                if (hit.InstantKill || hit.Damage <= 0) damage = 0;
                if (unlimited) state.StoreBonus(target, damage);
                else Main.player[owner].GetModPlayer<BossFightTimerPlayer>().StoreAdrenalineDamage(target, damage);
            };
        }
        private void Draw(DrawOrig orig, SpriteBatch batch, Player player)
        {
            var state = player.GetModPlayer<UnlimitedPlayer>();
            if (!state.Equipped) { orig(batch, player); return; }
            var cal = player.Calamity();
            float value = cal.adrenaline;
            bool active = cal.adrenalineModeActive;
            bool? enabled = cal.externalAdrenalineEnabled;
            try
            {
                // Display-only bridge. Native adrenaline remains disabled outside this call.
                cal.externalAdrenalineEnabled = true;
                cal.adrenaline = MathHelper.Clamp(state.Gauge, 0f, 1f) * cal.adrenalineMax;
                cal.adrenalineModeActive = state.Active;
                orig(batch, player);
            }
            finally
            {
                cal.adrenaline = value;
                cal.adrenalineModeActive = active;
                cal.externalAdrenalineEnabled = enabled;
            }
        }

        private void DrawBar(BarOrig orig, SpriteBatch batch, CalamityPlayer player, Vector2 position)
        {
            var state = player.Player.GetModPlayer<UnlimitedPlayer>();
            if (!state.Equipped) { orig(batch, player, position); return; }
            object texture = barField.GetValue(null);
            object animation = animationField.GetValue(null);
            bool heart = player.draedonsHeart;
            try
            {
                barField.SetValue(null, bar.Value);
                animationField.SetValue(null, fullAnimation.Value);
                player.draedonsHeart = false;
                drawingUnlimited = true;
                orig(batch, player, position);
            }
            finally
            {
                drawingUnlimited = false;
                player.draedonsHeart = heart;
                barField.SetValue(null, texture);
                animationField.SetValue(null, animation);
            }
        }

        private static Vector2 Shake(ShakeOrig orig)
        {
            Vector2 offset = orig();
            return drawingUnlimited ? offset * Main.LocalPlayer.GetModPlayer<UnlimitedPlayer>().ShakeScale : offset;
        }

        public override void Unload()
        {
            variationHook?.Dispose(); variationHook = null; pendingVariation = null;
            damageHook?.Dispose(); drawHook?.Dispose(); barHook?.Dispose(); shakeHook?.Dispose();
            damageHook = null; drawHook = barHook = shakeHook = null;
            barField = animationField = null; bar = fullAnimation = null; pendingHit = drawingUnlimited = false;
        }
    }
}
