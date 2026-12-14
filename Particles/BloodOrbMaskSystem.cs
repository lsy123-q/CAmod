using global::CAmod.Internal.ParticleLibrary.Core;
using Terraria.GameContent;
using System.Collections.Generic;
using CalamityMod.Enums;
using CalamityMod.Graphics.Metaballs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using global::CAmod.Internal.ParticleLibrary.Core.V3;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Interfaces;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Particles;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Particles
{
    // V3 owns simulation and instanced geometry; Calamity owns the mask/composite pass.
    public sealed class BloodOrbMaskSystem : ModSystem, IUpdatable
    {
        public static ParticleBuffer<BloodOrbMaskBehavior> Buffer { get; private set; }
        internal static bool Clearing;
        public static int ActiveParticleCount { get; private set; }
        public static float LifetimeAcceleration { get; private set; } = 1f;
        internal static int LifetimeSteps { get; private set; } = 1;
        private static double lifetimeCredit;

        internal static float AccelerationForCount(int count) => count <= 5000 ? 1f
            : count <= 10000 ? 1f + (count - 5000) / 5000f
            : MathHelper.Clamp(2f + (count - 10000) / 10000f, 2f, 3f);

        internal static void ParticleCreated() => ActiveParticleCount++;
        internal static void ParticleExpired() =>
            ActiveParticleCount = System.Math.Max(0, ActiveParticleCount - 1);

        private static void ResetLifetimeLoad()
        {
            ActiveParticleCount = 0;
            LifetimeAcceleration = 1f;
            LifetimeSteps = 1;
            lifetimeCredit = 0d;
        }

        private static bool pendingClear;
        private static ulong visibleUntil;
        internal static bool Active => Buffer != null && Main.GameUpdateCount < visibleUntil;

        public override void OnModLoad()
        {
            ResetLifetimeLoad();
            if (Main.dedServ) return;
            Buffer = new ParticleBuffer<BloodOrbMaskBehavior>(20000)
                .SetBlendState(BlendState.AlphaBlend)
                .SetSamplerState(SamplerState.LinearClamp);
            ParticleManagerV3.RegisterUpdatable(this);
        }

        public static void Create(ParticleInfo info)
        {
            if (Main.dedServ || Buffer == null) return;
            FlushClear();
            visibleUntil = System.Math.Max(visibleUntil,
                Main.GameUpdateCount + (ulong)System.Math.Max(1, info.Duration) + 2);
            Buffer.Create(info);
        }

        public void Update()
        {
            FlushClear();
            // Snapshot once: every live particle receives the same lifetime step this tick.
            LifetimeAcceleration = AccelerationForCount(ActiveParticleCount);
            lifetimeCredit += LifetimeAcceleration;
            LifetimeSteps = System.Math.Max(1, (int)System.Math.Floor(lifetimeCredit + 1e-9));
            lifetimeCredit -= LifetimeSteps;
            Buffer?.Update();
        }

        internal static void Clear()
        {
            visibleUntil = 0;
            pendingClear = true;
        }

        private static void FlushClear()
        {
            if (!pendingClear || Buffer == null) return;
            Clearing = true;
            Buffer.Update(); // Mark live particles dead.
            Buffer.Update(); // Return their slots and clear the GPU instances.
            ResetLifetimeLoad();
            Clearing = false;
            pendingClear = false;
        }

        public override void OnWorldUnload() => Clear();

        public override void Unload()
        {
            if (!Main.dedServ) ParticleManagerV3.UnregisterUpdatable(this);
            // The V3 manager owns GPU buffer disposal on the graphics thread.
            Buffer = null;
            visibleUntil = 0;
            pendingClear = false;
            ResetLifetimeLoad();
            Clearing = false;
        }
    }

    public sealed class BloodOrbMaskBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "CalamityMod/ExtraTextures/BasicCircle";

        public override void Initialize(ref ParticleInfo info)
        {
            BloodOrbMaskSystem.ParticleCreated();
            info.Color = Color.White;
        }

        public override void Update(ref ParticleInfo info)
        {
            if (BloodOrbMaskSystem.Clearing || ParticleCulling.Cull(ref info))
            {
                BloodOrbMaskSystem.ParticleExpired();
                info.Time = 0;
                info.Color = Color.Transparent;
                return;
            }
            info.Position += info.Velocity;
            info.Velocity *= 0.96f;
            // Keep the mask opaque, then shrink it rather than fading the blood texture.
            float remaining = MathHelper.Clamp(info.Time / (float)System.Math.Max(1, info.Duration), 0f, 1f);
            float shrink = MathHelper.SmoothStep(0f, 1f, remaining);
            float stretch = 1f + info.Velocity.Length() * 0.25f;
            info.Scale = info.InitialScale * new System.Numerics.Vector2(stretch, 1f) * shrink;
            if (info.Velocity.LengthSquared() > 0.0001f)
                info.Rotation = System.MathF.Atan2(info.Velocity.Y, info.Velocity.X);
            info.Color = Color.White;
            info.Time -= BloodOrbMaskSystem.LifetimeSteps;
            if (info.Time <= 0) BloodOrbMaskSystem.ParticleExpired();
        }
    }

    public sealed class BloodOrbMetaball : Metaball
    {
        private Asset<Texture2D> bloodLayer;
        private Asset<Effect> layerShader;
        private static readonly Color BloodColor = new Color(247, 59, 103);
        public override bool AnythingToDraw => BloodOrbMaskSystem.Active;
        public override GeneralDrawLayer DrawLayer => GeneralDrawLayer.BeforeProjectiles;
        public override Color EdgeColor => new Color(71, 38, 51);
        public override IEnumerable<Texture2D> Layers
        {
            get { yield return bloodLayer.Value; }
        }

        public override void Load()
        {
            LayerColors = new List<Vector4> { BloodColor.ToVector4() };
            if (!Main.dedServ)
            {
                bloodLayer = ModContent.Request<Texture2D>("CAmod/Particles/BloodOrbMaskLayer");
                layerShader = ModContent.Request<Effect>("CAmod/Effects/BloodOrbThreeWay");
            }
        }

        public override void PrepareShaderForTarget(int layerIndex)
        {
            var player = Main.LocalPlayer.GetModPlayer<global::CAmod.Players.BloodMagePlayer>();
            float speed = float.IsFinite(player.BloodOrbLayerSpeed) ? player.BloodOrbLayerSpeed : 0f;
            Effect shader = layerShader.Value;
            shader.Parameters["ScreenSize"].SetValue(new Vector2(Main.screenWidth, Main.screenHeight));
            shader.Parameters["LayerSize"].SetValue(bloodLayer.Value.Size());
            shader.Parameters["WorldOffset"].SetValue(Main.screenLastPosition);
            shader.Parameters["LayerTravel"].SetValue(Main.GlobalTimeWrappedHourly * speed);
            shader.Parameters["LayerTint"].SetValue(player.BloodOrbLayerColor.ToVector4());
            shader.Parameters["EdgeTint"].SetValue(EdgeColor.ToVector4());
            var device = Main.graphics.GraphicsDevice;
            device.Textures[1] = bloodLayer.Value;
            device.SamplerStates[1] = SamplerState.LinearWrap;
            shader.CurrentTechnique.Passes[0].Apply();
        }
        public override void ClearInstances() => BloodOrbMaskSystem.Clear();

        public override void DrawInstances()
        {
            // Flush Calamity's mask batch before drawing V3 instanced geometry into its target.
            var state = new SpriteBatchState(Main.spriteBatch);
            if (state.BeginCalled) Main.spriteBatch.End();
            try
            {
                ParticleManagerV3.InstancedParticleEffect.UseOffScreenRange = false;
                BloodOrbMaskSystem.Buffer?.Render();
            }
            finally
            {
                if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state);
            }
        }
    }
}