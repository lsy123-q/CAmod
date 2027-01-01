using System;
using System.Collections.Generic;
using CAmod.Players;
using CalamityMod.Enums;
using CalamityMod.Graphics.Metaballs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using global::CAmod.Graphics.Rendering;
using CAmod.Graphics.Particles;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Particles
{
    public sealed class BrimstoneTomeMaskSystem : ModSystem, IGpuUpdatable
    {
        internal static GpuParticleBuffer<BrimstoneTomeProfile> Buffer;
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
            Buffer = new GpuParticleBuffer<BrimstoneTomeProfile>(ParticleLimit)
                .SetBlendState(BlendState.AlphaBlend).SetSamplerState(SamplerState.LinearClamp);
            GpuParticleManager.RegisterUpdatable(this);
        }
        public static void Create(GpuParticleSpawn info)
        {
            if (Buffer == null || Main.dedServ) return;
            FlushClear();
            visibleUntil = Math.Max(visibleUntil, Main.GameUpdateCount + (ulong)info.Duration + 2);
            if (info.Duration <= 0) return;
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
            if (!Main.dedServ) GpuParticleManager.UnregisterUpdatable(this);
            Buffer = null; visibleUntil = 0; pendingClear = Clearing = false;
            ResetLifetimeLoad();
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
                GpuParticleManager.UseOffScreenRange = false;
                BrimstoneTomeMaskSystem.Buffer?.Render();
            }
            finally { if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state); }
        }
    }
}
