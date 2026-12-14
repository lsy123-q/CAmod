using System;
using System.Collections.Generic;
using CAmod.Players;
using CalamityMod.Enums;
using CalamityMod.Graphics.Metaballs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using global::CAmod.Internal.ParticleLibrary.Core;
using global::CAmod.Internal.ParticleLibrary.Core.V3;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Interfaces;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Particles;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Particles
{
    public sealed class BrimstoneTomeMaskSystem : ModSystem, IUpdatable
    {
        internal static ParticleBuffer<BrimstoneTomeSpiralBehavior> Buffer;
        internal static bool Clearing;
        public const int ParticleLimit = 30000;
        public static int ActiveParticleCount { get; private set; }
        public static float LifetimeAcceleration { get; private set; } = 1f;
        internal static int LifetimeSteps { get; private set; } = 1;
        private static double lifetimeCredit;

        internal static float AccelerationForCount(int count) =>
            1f + Math.Clamp((count - 20000) / 5000f, 0f, 2f);
        internal static void ParticleCreated() => ActiveParticleCount++;
        internal static void ParticleExpired() => ActiveParticleCount = Math.Max(0, ActiveParticleCount - 1);
        private static void ResetLifetimeLoad()
        {
            ActiveParticleCount = 0; LifetimeAcceleration = 1f;
            LifetimeSteps = 1; lifetimeCredit = 0d;
        }
        private static bool pendingClear;
        private static ulong visibleUntil;
        internal static bool Active => Buffer != null && Main.GameUpdateCount < visibleUntil;
        public override void OnModLoad()
        {
            ResetLifetimeLoad();
            if (Main.dedServ) return;
            Buffer = new ParticleBuffer<BrimstoneTomeSpiralBehavior>(ParticleLimit)
                .SetBlendState(BlendState.AlphaBlend).SetSamplerState(SamplerState.LinearClamp);
            ParticleManagerV3.RegisterUpdatable(this);
        }
        public static void Create(ParticleInfo info)
        {
            if (Buffer == null || Main.dedServ) return;
            FlushClear();
            visibleUntil = Math.Max(visibleUntil, Main.GameUpdateCount + (ulong)info.Duration + 2);
            if (ActiveParticleCount >= ParticleLimit || info.Duration <= 0) return;
            Buffer.Create(info);
        }
        public void Update()
        {
            FlushClear();
            // Snapshot the live count once, so every particle ages by the same amount.
            LifetimeAcceleration = AccelerationForCount(ActiveParticleCount);
            lifetimeCredit += LifetimeAcceleration;
            LifetimeSteps = Math.Max(1, (int)Math.Floor(lifetimeCredit + 1e-9));
            lifetimeCredit -= LifetimeSteps;
            Buffer?.Update();
        }
        internal static void Clear() { visibleUntil = 0; pendingClear = true; }
        private static void FlushClear()
        {
            if (!pendingClear || Buffer == null) return;
            Clearing = true;
            Buffer.Update(); Buffer.Update();
            ResetLifetimeLoad();
            Clearing = false; pendingClear = false;
        }
        public override void OnWorldUnload() => Clear();
        public override void Unload()
        {
            if (!Main.dedServ) ParticleManagerV3.UnregisterUpdatable(this);
            Buffer = null; visibleUntil = 0; pendingClear = Clearing = false;
            ResetLifetimeLoad();
        }
    }
    public sealed class BrimstoneTomeSpiralBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "CalamityMod/ExtraTextures/BasicCircle";
        public override void Initialize(ref ParticleInfo info) => BrimstoneTomeMaskSystem.ParticleCreated();
        private static void Age(ref ParticleInfo info)
        {
            info.Time -= BrimstoneTomeMaskSystem.LifetimeSteps;
            if (info.Time <= 0) BrimstoneTomeMaskSystem.ParticleExpired();
        }
        public override void Update(ref ParticleInfo info)
        {
            if (BrimstoneTomeMaskSystem.Clearing || ParticleCulling.Cull(ref info))
            { BrimstoneTomeMaskSystem.ParticleExpired(); info.Time = 0; info.Color = Color.Transparent; return; }
            var d = info.Data;
            // Flower firework: shared origin and expansion time preserve the curve as it spreads.
            if (d != null && d.Length == 11)
            {
                float elapsed = info.Duration - info.Time;
                if (elapsed < d[10])
                {
                    info.Color = Color.Transparent;
                    Age(ref info);
                    return;
                }
                float lifetime = info.Duration - d[10];
                float ticks = elapsed - d[10] + 1f;
                float expansion = MathF.Pow(Math.Clamp(ticks / d[8], 0f, 1f), d[9]);
                var flowerPosition = new System.Numerics.Vector2(d[4] + d[6] * expansion, d[5] + d[7] * expansion);
                info.Velocity = flowerPosition - info.Position;
                info.Position = flowerPosition;
                float age = Math.Clamp((ticks - 1f) / lifetime, 0f, 1f);
                info.Scale = info.InitialScale * MathHelper.Lerp(d[1], 1f, MathF.Pow(1f - age, d[0]));
                info.Color = Color.White * Math.Min(1f, ticks / lifetime / d[2]) * (1f - age) * d[3];
                Age(ref info);
                return;
            }
            // Four values identify the stationary central trail; never rotate or drift.
            if (d != null && d.Length == 4)
            {
                float age = Math.Clamp((info.Duration - info.Time) / (float)info.Duration, 0f, 1f);
                float scale = MathHelper.Lerp(d[1], 1f, MathF.Pow(1f - age, d[0]));
                info.Scale = info.InitialScale * scale;
                float fadeIn = Math.Min(1f, (age + 1f / info.Duration) / d[2]);
                info.Color = Color.White * fadeIn * (1f - age) * d[3];
                Age(ref info);
                return;
            }
            // The muzzle astroid shares this mask, but retains its outward trajectory.
            if (d == null || d.Length == 0)
            {
                info.Position += info.Velocity;
                info.Velocity *= .94f;
                float remaining = info.Time / (float)info.Duration;
                info.Scale = info.InitialScale * remaining;
                info.Color = Color.White * remaining;
                if (info.Velocity.LengthSquared() > .0001f)
                    info.Rotation = MathF.Atan2(info.Velocity.Y, info.Velocity.X);
                Age(ref info);
                return;
            }
            float progress = Math.Clamp((info.Duration - info.Time + 1f) / info.Duration, 0f, 1f);
            float turn = MathHelper.TwoPi * d[5] * (1f - MathF.Pow(1f - progress, d[6]));
            d[1] -= d[8];
            float radius = d[3] * MathF.Exp(Math.Clamp(d[7] * turn, -10f, 10f));
            float angle = d[2] + turn * d[4] * d[12];
            var next = new System.Numerics.Vector2(d[0] + MathF.Cos(angle) * radius, d[1] + MathF.Sin(angle) * radius);
            info.Velocity = next - info.Position;
            info.Position = next;
            info.Rotation = MathF.Atan2(info.Velocity.Y, info.Velocity.X);
            float shrink = MathHelper.Lerp(1f, d[10], progress);
            info.Scale = info.InitialScale * new System.Numerics.Vector2(1f + info.Velocity.Length() * d[9], 1f) * shrink;
            info.Color = Color.White * Math.Min(1f, progress / d[11]) * (info.Time / (float)info.Duration);
            Age(ref info);
        }
    }
    public sealed class BrimstoneTomeMetaball : Metaball
    {
        private Asset<Texture2D> layer;
        private Asset<Effect> effect;
        public override bool AnythingToDraw => BrimstoneTomeMaskSystem.Active;
        public override GeneralDrawLayer DrawLayer => GeneralDrawLayer.BeforeProjectiles;
        public override Color EdgeColor => Main.LocalPlayer.GetModPlayer<BrimstoneTomePlayer>().BBBEdgeColor;
        public override IEnumerable<Texture2D> Layers { get { yield return layer.Value; } }
        public override void Load()
        {
            LayerColors = new List<Vector4> { Color.White.ToVector4() };
            if (Main.dedServ) return;
            layer = ModContent.Request<Texture2D>("CAmod/Particles/BrimstoneTomeLayer");
            effect = ModContent.Request<Effect>("CAmod/Effects/BrimstoneTomeMask");
        }
        public override void PrepareShaderForTarget(int layerIndex)
        {
            var p = Main.LocalPlayer.GetModPlayer<BrimstoneTomePlayer>();
            var shader = effect.Value;
            shader.Parameters["ScreenSize"].SetValue(new Vector2(Main.screenWidth, Main.screenHeight));
            shader.Parameters["LayerSize"].SetValue(layer.Value.Size());
            shader.Parameters["WorldOffset"].SetValue(Main.screenLastPosition);
            shader.Parameters["LayerTravel"].SetValue(Main.GlobalTimeWrappedHourly * Projectiles.BrimstoneTomeBolt.Safe(p.BBBLayerScrollSpeed, 25, -1000, 1000));
            shader.Parameters["LayerTextureScale"].SetValue(Projectiles.BrimstoneTomeBolt.Safe(p.BBBLayerTextureScale, .1f, .001f, 10));
            shader.Parameters["LayerDarkTint"].SetValue(p.BBBLayerDarkColor.ToVector4());
            shader.Parameters["LayerTint"].SetValue(p.BBBLayerColor.ToVector4());
            shader.Parameters["EdgeTint"].SetValue(EdgeColor.ToVector4());
            shader.Parameters["EdgeThickness"].SetValue(Projectiles.BrimstoneTomeBolt.Safe(p.BBBEdgeThickness, 2, .1f, 20));
            shader.Parameters["CompositeOpacity"].SetValue(Projectiles.BrimstoneTomeBolt.Safe(p.BBBMaskOpacity, 1, 0, 1));
            Main.graphics.GraphicsDevice.Textures[1] = layer.Value;
            Main.graphics.GraphicsDevice.SamplerStates[1] = SamplerState.LinearWrap;
            shader.CurrentTechnique.Passes[0].Apply();
        }
        public override void ClearInstances() => BrimstoneTomeMaskSystem.Clear();
        public override void DrawInstances()
        {
            var state = new SpriteBatchState(Main.spriteBatch);
            if (state.BeginCalled) Main.spriteBatch.End();
            try
            {
                ParticleManagerV3.InstancedParticleEffect.UseOffScreenRange = false;
                BrimstoneTomeMaskSystem.Buffer?.Render();
            }
            finally { if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state); }
        }
    }
}
