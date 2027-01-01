using System;
using System.Collections.Generic;

using CAmod.Projectiles;
using CAmod.Internal.ParticleLibrary.Core;
using CAmod.Internal.ParticleLibrary.Core.V3;
using CAmod.Internal.ParticleLibrary.Core.V3.Interfaces;
using CAmod.Internal.ParticleLibrary.Core.V3.Particles;
using CalamityMod.Enums;
using CalamityMod.Graphics.Metaballs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using NVector2 = System.Numerics.Vector2;

namespace CAmod.Particles
{
    public sealed class PrometheusMaskSystem : ModSystem, IUpdatable
    {
        internal static ParticleBuffer<PrometheusTrailBehavior> Buffer;
        internal static bool Clearing;
        private static bool pendingClear;
        private static ulong visibleUntil;
        internal static bool HasTrail => Buffer != null && Main.GameUpdateCount < visibleUntil;
        public override void OnModLoad()
        {
            if (Main.dedServ) return;
            Buffer = new ParticleBuffer<PrometheusTrailBehavior>(30000)
                .SetBlendState(BlendState.AlphaBlend).SetSamplerState(SamplerState.LinearClamp);
            ParticleManagerV3.RegisterUpdatable(this);
        }
        public static void EmitExplosion(Projectile projectile)
        {
            if (Main.dedServ || Buffer == null) return;
            FlushClear();

            if (!PrometheusSettings.PrometheusExplosionEnabled) return;
            float sizeMin = Safe(PrometheusSettings.PrometheusExplosionSizeMin, 8, 1, 200);
            float sizeMax = Safe(PrometheusSettings.PrometheusExplosionSizeMax, 8, sizeMin, 200);
            int lifeMin = Math.Clamp(PrometheusSettings.PrometheusExplosionLifetimeMin, 1, 300);
            int lifeMax = Math.Clamp(PrometheusSettings.PrometheusExplosionLifetimeMax, lifeMin, 300);
            float speedMin = Safe(PrometheusSettings.PrometheusExplosionSpeedMin, 3, 0, 100);
            float speedMax = Safe(PrometheusSettings.PrometheusExplosionSpeedMax, 3, speedMin, 100);
            float radius = Safe(PrometheusSettings.PrometheusExplosionSpawnRadius, 2, 0, 500);
            for (int i = 0; i < Math.Clamp(PrometheusSettings.PrometheusExplosionCount, 0, 1000); i++)
            {
                Vector2 position = projectile.Center + Main.rand.NextVector2Circular(radius, radius);
                Vector2 velocity = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2()
                    * Main.rand.NextFloat(speedMin, speedMax);
                Buffer.Create(new ParticleInfo(new NVector2(position.X, position.Y),
                    new NVector2(velocity.X, velocity.Y), MathF.Atan2(velocity.Y, velocity.X),
                    new NVector2(Main.rand.NextFloat(sizeMin, sizeMax)), Color.White,
                    Main.rand.Next(lifeMin, lifeMax + 1),
                    Safe(PrometheusSettings.PrometheusExplosionShrinkPower, 1, .01f, 10),
                    Safe(PrometheusSettings.PrometheusExplosionOpacity, 1, 0, 1),
                    Safe(PrometheusSettings.PrometheusExplosionFadeOutPower, 1, .01f, 10),
                    Safe(PrometheusSettings.PrometheusExplosionVelocityDamping, .94f, 0, 1),
                    Safe(PrometheusSettings.PrometheusExplosionStretch, .25f, 0, 10),
                    Safe(PrometheusSettings.PrometheusExplosionStretchMax, 3, 1, 20)));
            }
            visibleUntil = Math.Max(visibleUntil, Main.GameUpdateCount + (ulong)lifeMax + 2);
        }
        public static void EmitHolyAsteroidExplosion(Projectile projectile)
        {
            if (Main.dedServ || Buffer == null) return;
            FlushClear();

            var settings = Main.player[projectile.owner].GetModPlayer<global::CAmod.Players.HolyAsteroidPlayer>();
            bool small = projectile.ai[2] != 0f;
            float sizeMin = Safe((small ? settings.HolyAsteroidSmallParticleSize : settings.HolyAsteroidParticleSize), 8, 1, 200);
            float sizeMax = Safe((small ? settings.HolyAsteroidSmallParticleSize : settings.HolyAsteroidParticleSize), 8, sizeMin, 200);
            int lifeMin = Math.Clamp((small ? settings.HolyAsteroidSmallParticleLifetime : settings.HolyAsteroidParticleLifetime), 1, 300);
            int lifeMax = Math.Clamp((small ? settings.HolyAsteroidSmallParticleLifetime : settings.HolyAsteroidParticleLifetime), lifeMin, 300);
            // Same contour density for all scales; the configured count is for the large astroid.
            float largeScale = Safe(settings.HolyAsteroidLargeScale, 1, .05f, 5);
            int count = Math.Clamp(small ? settings.HolyAsteroidSmallParticleCount : settings.HolyAsteroidParticleCount, 4, 2000);
            float radius = Safe(small ? settings.HolyAsteroidSmallRadius : settings.HolyAsteroidRadius, 80, 1, 2000) * projectile.scale;
            for (int i = 0; i < count; i++)
            {
                float angle = MathHelper.TwoPi * i / count;
                float c = MathF.Cos(angle), sn = MathF.Sin(angle);
                Vector2 offset = new Vector2(c*c*c, sn*sn*sn).RotatedBy(small ? settings.HolyAsteroidSmallRotation : settings.HolyAsteroidRotation) * radius;
                // All particles begin at the same point. Their displacement follows cos^3/sin^3.
                Vector2 position = projectile.Center;
                float damping = Safe((small ? settings.HolyAsteroidSmallParticleDamping : settings.HolyAsteroidParticleDamping), .94f, 0, 1);
                // Behavior moves first, then damps. Normalize the geometric sum so radius
                // is the final axis extent, rather than an initial spawn radius.
                float travel = damping >= .99999f ? lifeMax : (1f - MathF.Pow(damping, lifeMax)) / (1f - damping);
                Vector2 velocity = offset / Math.Max(.0001f, travel);
                Buffer.Create(new ParticleInfo(new NVector2(position.X, position.Y),
                    new NVector2(velocity.X, velocity.Y), MathF.Atan2(velocity.Y, velocity.X),
                    new NVector2(Main.rand.NextFloat(sizeMin, sizeMax)), Color.White,
                    Main.rand.Next(lifeMin, lifeMax + 1),
                    Safe((small ? settings.HolyAsteroidSmallParticleShrinkPower : settings.HolyAsteroidParticleShrinkPower), 1, .01f, 10),
                    Safe((small ? settings.HolyAsteroidSmallParticleOpacity : settings.HolyAsteroidParticleOpacity), 1, 0, 1),
                    Safe((small ? settings.HolyAsteroidSmallParticleFadePower : settings.HolyAsteroidParticleFadePower), 1, .01f, 10),
                    Safe((small ? settings.HolyAsteroidSmallParticleDamping : settings.HolyAsteroidParticleDamping), .94f, 0, 1),
                    Safe((small ? settings.HolyAsteroidSmallParticleStretch : settings.HolyAsteroidParticleStretch), .25f, 0, 10),
                    Safe((small ? settings.HolyAsteroidSmallParticleStretchMax : (small ? settings.HolyAsteroidSmallParticleStretchMax : settings.HolyAsteroidParticleStretchMax)), 3, 1, 20)));
            }
            visibleUntil = Math.Max(visibleUntil, Main.GameUpdateCount + (ulong)lifeMax + 2);
        }
        public static void EmitHolyRandom(Projectile projectile)
        {
            if (Main.dedServ || Buffer == null) return;
            var s = Main.player[projectile.owner].GetModPlayer<global::CAmod.Players.HolyAsteroidPlayer>();
            int life = Math.Clamp(s.HolyAsteroidRandomLifetime, 1, 300);
            for (int i=0;i<Math.Clamp(s.HolyAsteroidRandomCount,0,2000);i++) {
                Vector2 v = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2() * Main.rand.NextFloat(Safe(s.HolyAsteroidRandomSpeedMin,1,0,100),Safe(s.HolyAsteroidRandomSpeedMax,5,Safe(s.HolyAsteroidRandomSpeedMin,1,0,100),100));
                Buffer.Create(new ParticleInfo(new NVector2(projectile.Center.X,projectile.Center.Y),new NVector2(v.X,v.Y),v.ToRotation(),
                    new NVector2(Main.rand.NextFloat(Safe(s.HolyAsteroidRandomSizeMin,3,1,200),Safe(s.HolyAsteroidRandomSizeMax,8,Safe(s.HolyAsteroidRandomSizeMin,3,1,200),200))),Color.White,life,
                    Safe(s.HolyAsteroidRandomShrinkPower,1,.01f,10),Safe(s.HolyAsteroidRandomOpacity,1,0,1),Safe(s.HolyAsteroidRandomFadePower,1,.01f,10),Safe(s.HolyAsteroidRandomDamping,.94f,0,1),Safe(s.HolyAsteroidRandomStretch,1,0,10),Safe(s.HolyAsteroidRandomStretchMax,3,1,20)));
            }
            KeepVisible(life);
        }
        internal static float ExpireScale(Projectile projectile)
        {
            int ticks = Math.Clamp(PrometheusSettings
                .PrometheusExpireShrinkTicks, 1, 120);
            // timeLeft is consumed on every extra update; expose this duration in game ticks.
            return Math.Clamp(projectile.timeLeft / (float)(ticks * projectile.MaxUpdates), 0f, 1f);
        }
        internal static void KeepVisible(int ticks)
            => visibleUntil = Math.Max(visibleUntil, Main.GameUpdateCount + (ulong)ticks + 2);
        internal static float Safe(float value, float fallback, float min, float max)
            => float.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
        public void Update() { FlushClear(); Buffer?.Update(); }
        internal static void Clear() { visibleUntil = 0; pendingClear = true; }
        private static void FlushClear()
        {
            if (!pendingClear || Buffer == null) return;
            Clearing = true;
            Buffer.Update(); Buffer.Update();
            Clearing = false; pendingClear = false;
        }
        public override void OnWorldUnload() => Clear();
        public override void Unload()
        {
            if (!Main.dedServ) ParticleManagerV3.UnregisterUpdatable(this);
            Buffer = null; visibleUntil = 0; pendingClear = Clearing = false;
        }
    }
    public sealed class PrometheusTrailBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "CalamityMod/ExtraTextures/BasicCircle";
        public override void Update(ref ParticleInfo info)
        {
            // Explosion particles keep their independent velocity, shrink, alpha and stretch.
            if (PrometheusMaskSystem.Clearing || ParticleCulling.Cull(ref info))
            { info.Time = 0; info.Color = Color.Transparent; return; }
            info.Position += info.Velocity;
            info.Velocity *= info.Data[3];
            float remaining = Math.Clamp(info.Time / (float)info.Duration, 0f, 1f);
            float speed = info.Velocity.Length();
            float stretch = Math.Min(1f + speed * info.Data[4], info.Data[5]);
            info.Scale = info.InitialScale * MathF.Pow(remaining, info.Data[0]) * new NVector2(stretch, 1f);
            if (speed > .0001f) info.Rotation = MathF.Atan2(info.Velocity.Y, info.Velocity.X);
            float fade = Math.Clamp((info.Time - 1f) / Math.Max(1, info.Duration - 1), 0f, 1f);
            float alphaFade = info.Data[2] == 0f ? 1f : MathF.Pow(fade, info.Data[2]);
            info.Color = Color.White * (info.Data[1] * alphaFade);
            info.Time--;
        }
    }
    public class PrometheusMetaball : Metaball
    {
        private Asset<Texture2D> layer;
        private Asset<Texture2D> nightLayer;
        private Asset<Effect> effect;
        public override bool AnythingToDraw => HasSpears() || PrometheusMaskSystem.HasTrail || PrometheusRibbonSystem.HasDetached;
        public override GeneralDrawLayer DrawLayer => GeneralDrawLayer.BeforeProjectiles;
        public override Color EdgeColor => Color.Lerp(
            PrometheusSettings.PrometheusEdgeColor,
            PrometheusSettings.PrometheusNightEdgeColor,
            Systems.PrometheusAppearanceSystem.NightBlend);
        public override IEnumerable<Texture2D> Layers
        {
            get { yield return layer.Value; yield return layer.Value; }
        }
        private static bool HasSpears()
        {
            int type = ModContent.ProjectileType<DivineRetributionSpear>();
            foreach (Projectile p in Main.ActiveProjectiles) if (p.type == type) return true;
            return false;
        }
        public override void Load()
        {
            LayerColors = new List<Vector4> { Color.White.ToVector4() };
            if (Main.dedServ) return;
            layer = ModContent.Request<Texture2D>("CAmod/Particles/PrometheusHolyFireLayer");
            nightLayer = ModContent.Request<Texture2D>("CAmod/Particles/PrometheusHolyFireLayerNight");
            effect = ModContent.Request<Effect>("CAmod/Effects/PrometheusMask");
        }
        public override void PrepareShaderForTarget(int layerIndex)
        {

            Effect shader = effect.Value;
            // Like Unlimited: alpha composite first, then RGB-only additive light.
            shader.Parameters["AdditiveMode"].SetValue(layerIndex == 1 ? 1f : 0f);
            shader.Parameters["ScreenSize"].SetValue(new Vector2(Main.screenWidth, Main.screenHeight));
            shader.Parameters["LayerSize"].SetValue(layer.Value.Size());
            shader.Parameters["NightLayerSize"].SetValue(nightLayer.Value.Size());
            shader.Parameters["NightBlend"].SetValue(Systems.PrometheusAppearanceSystem.NightBlend);
            shader.Parameters["DaySaturation"].SetValue(PrometheusMaskSystem.Safe(
                PrometheusSettings.PrometheusDaySaturation,
                1f, 0f, 4f));
            shader.Parameters["WorldOffset"].SetValue(Main.screenLastPosition);
            shader.Parameters["LayerTravel"].SetValue(Main.GlobalTimeWrappedHourly * PrometheusMaskSystem.Safe(PrometheusSettings.PrometheusLayerSpeed, 125, -1000, 1000));
            shader.Parameters["LayerTextureScale"].SetValue(PrometheusMaskSystem.Safe(PrometheusSettings.PrometheusLayerScale, 1, .01f, 10));
            shader.Parameters["EdgeTint"].SetValue(EdgeColor.ToVector4());
            shader.Parameters["EdgeThickness"].SetValue(PrometheusMaskSystem.Safe(PrometheusSettings.PrometheusEdgeThickness, 2, .1f, 10));
            shader.Parameters["OuterEdgeTint"].SetValue(PrometheusSettings.PrometheusDayOuterEdgeColor.ToVector4());
            shader.Parameters["NightAdditiveEdgeTint"].SetValue(PrometheusSettings.PrometheusNightAdditiveEdgeColor.ToVector4());
            shader.Parameters["DayAdditiveEdgeTint"].SetValue(PrometheusSettings.PrometheusDayAdditiveEdgeColor.ToVector4());
            shader.Parameters["LayerTint"].SetValue(Color.Lerp(PrometheusSettings.PrometheusLayerColor,
                PrometheusSettings.PrometheusNightLayerColor, Systems.PrometheusAppearanceSystem.NightBlend).ToVector4());
            shader.Parameters["CompositeOpacity"].SetValue(PrometheusMaskSystem.Safe(PrometheusSettings.PrometheusMaskOpacity, .85f, 0, 1));
            Main.graphics.GraphicsDevice.Textures[1] = layer.Value;
            Main.graphics.GraphicsDevice.SamplerStates[1] = SamplerState.PointWrap;
            Main.graphics.GraphicsDevice.Textures[2] = nightLayer.Value;
            Main.graphics.GraphicsDevice.SamplerStates[2] = SamplerState.PointWrap;
            shader.CurrentTechnique.Passes[0].Apply();
        }
        public override void ClearInstances() => PrometheusMaskSystem.Clear();
        public override void DrawInstances()
        {
            // The complete spear and V3 parts share a filled mask with a plain exterior line.
            int type = ModContent.ProjectileType<DivineRetributionSpear>();
            foreach (Projectile p in Main.ActiveProjectiles)
                if (p.type == type) DivineRetributionSpear.DrawBody(Main.spriteBatch, p);
            var state = new SpriteBatchState(Main.spriteBatch);
            if (state.BeginCalled) Main.spriteBatch.End();
            try
            {
                ParticleManagerV3.InstancedParticleEffect.UseOffScreenRange = false;
                PrometheusRibbonSystem.Draw(state.Matrix);
                PrometheusMaskSystem.Buffer?.Render();
            }
            finally { if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state); }
        }
    }
}


