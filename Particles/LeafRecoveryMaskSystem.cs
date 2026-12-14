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
    public sealed class LeafRecoveryMaskSystem : ModSystem, IUpdatable
    {
        public static ParticleBuffer<LeafRecoveryMaskBehavior> Buffer { get; private set; }
        public static ParticleBuffer<LeafRecoveryMaskBehavior> FrontBuffer { get; private set; }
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
            Buffer = new ParticleBuffer<LeafRecoveryMaskBehavior>(8192)
                .SetBlendState(BlendState.AlphaBlend)
                .SetSamplerState(SamplerState.LinearClamp);
            FrontBuffer = new ParticleBuffer<LeafRecoveryMaskBehavior>(8192)
                .SetBlendState(BlendState.AlphaBlend)
                .SetSamplerState(SamplerState.LinearClamp);
            ParticleManagerV3.RegisterUpdatable(this);
        }

        public static void Create(ParticleInfo info, bool front = false)
        {
            if (Main.dedServ || Buffer == null) return;
            FlushClear();
            visibleUntil = System.Math.Max(visibleUntil,
                Main.GameUpdateCount + (ulong)System.Math.Max(1, info.Duration) + 2);
            if (ActiveParticleCount >= 8192) return;
            if (front) FrontBuffer.Create(info);
            else Buffer.Create(info);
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
            FrontBuffer?.Update();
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
            FrontBuffer?.Update();
            FrontBuffer?.Update();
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
            FrontBuffer = null;
            visibleUntil = 0;
            pendingClear = false;
            ResetLifetimeLoad();
            Clearing = false;
        }
    }

    public sealed class LeafRecoveryMaskBehavior : Behavior<ParticleInfo>
    {
        internal static float OpacityAt(float start, float target, float age, float fadeTicks)
            => MathHelper.Lerp(start, target, fadeTicks <= 0f ? 1f : MathHelper.Clamp(age / fadeTicks, 0f, 1f));
        public override string Texture => "CalamityMod/ExtraTextures/BasicCircle";

        public override void Initialize(ref ParticleInfo info)
        {
            LeafRecoveryMaskSystem.ParticleCreated();
            info.Color = Color.White * OpacityAt(info.Data[7], info.Data[6], 0f, info.Data[8]);
        }

        public override void Update(ref ParticleInfo info)
        {
            if (LeafRecoveryMaskSystem.Clearing)
            {
                LeafRecoveryMaskSystem.ParticleExpired();
                info.Time = 0;
                info.Color = Color.Transparent;
                return;
            }
            int owner = (int)info.Data[0];
            if (owner < 0 || owner >= Main.maxPlayers || !Main.player[owner].active || Main.player[owner].dead)
            {
                LeafRecoveryMaskSystem.ParticleExpired();
                info.Time = 0; info.Color = Color.Transparent; return;
            }
            var player = Main.player[owner];
            var target = new System.Numerics.Vector2(player.Center.X, player.Center.Y);
            float remaining = MathHelper.Clamp(info.Time / (float)System.Math.Max(1, info.Duration), 0f, 1f);
            // Translation compensation is independent of the particle's own velocity/attraction.
            var previousCenter = new System.Numerics.Vector2(info.Data[9], info.Data[10]);
            info.Position += (target - previousCenter) * remaining;
            info.Data[9] = target.X;
            info.Data[10] = target.Y;
            if (ParticleCulling.Cull(ref info))
            {
                LeafRecoveryMaskSystem.ParticleExpired();
                info.Time = 0; info.Color = Color.Transparent; return;
            }
            var delta = target - info.Position;
            if (delta.LengthSquared() <= 4f)
            {
                LeafRecoveryMaskSystem.ParticleExpired();
                info.Time = 0; info.Color = Color.Transparent; return;
            }
            var desired = System.Numerics.Vector2.Normalize(delta) * info.Data[1];
            info.Velocity = System.Numerics.Vector2.Lerp(info.Velocity, desired, info.Data[2]) * info.Data[3];
            info.Position += info.Velocity;
            float shrink = MathHelper.SmoothStep(0f, 1f, System.MathF.Pow(remaining, info.Data[5]));
            float stretch = 1f + info.Velocity.Length() * info.Data[4];
            info.Scale = info.InitialScale * new System.Numerics.Vector2(stretch, 1f) * shrink;
            if (info.Velocity.LengthSquared() > .0001f)
                info.Rotation = System.MathF.Atan2(info.Velocity.Y, info.Velocity.X);
            info.Color = Color.White * OpacityAt(info.Data[7], info.Data[6], info.Duration - info.Time, info.Data[8]);
            info.Time -= LeafRecoveryMaskSystem.LifetimeSteps;
            if (info.Time <= 0) LeafRecoveryMaskSystem.ParticleExpired();
        }
    }

    public class LeafRecoveryMetaball : Metaball
    {
        protected virtual bool IsFront => false;
        private Asset<Texture2D> bloodLayer;
        private Asset<Effect> layerShader;
        private static readonly Color DefaultColor = new Color(184, 255, 107);
        public override bool AnythingToDraw => LeafRecoveryMaskSystem.Active;
        public override GeneralDrawLayer DrawLayer => IsFront ? GeneralDrawLayer.AfterPlayers : GeneralDrawLayer.BeforeProjectiles;
        public override Color EdgeColor => Main.LocalPlayer.GetModPlayer<global::CAmod.Players.RecoveryGrowthPlayer>().hhhEdgeColor;
        public override IEnumerable<Texture2D> Layers
        {
            get { yield return bloodLayer.Value; }
        }

        public override void Load()
        {
            LayerColors = new List<Vector4> { DefaultColor.ToVector4() };
            if (!Main.dedServ)
            {
                bloodLayer = ModContent.Request<Texture2D>("CAmod/Particles/BloodOrbMaskLayer");
                layerShader = ModContent.Request<Effect>("CAmod/Effects/BloodOrbThreeWay");
            }
        }

        public override void PrepareShaderForTarget(int layerIndex)
        {
            var player = Main.LocalPlayer.GetModPlayer<global::CAmod.Players.RecoveryGrowthPlayer>();
            float speed = float.IsFinite(player.hhhLayerSpeed) ? player.hhhLayerSpeed : 0f;
            Effect shader = layerShader.Value;
            shader.Parameters["ScreenSize"].SetValue(new Vector2(Main.screenWidth, Main.screenHeight));
            shader.Parameters["LayerSize"].SetValue(bloodLayer.Value.Size());
            shader.Parameters["WorldOffset"].SetValue(Main.screenLastPosition);
            shader.Parameters["LayerTravel"].SetValue(Main.GlobalTimeWrappedHourly * speed);
            shader.Parameters["LayerTint"].SetValue(player.hhhMaskColor.ToVector4());
            shader.Parameters["EdgeTint"].SetValue(EdgeColor.ToVector4());
            var device = Main.graphics.GraphicsDevice;
            device.Textures[1] = bloodLayer.Value;
            device.SamplerStates[1] = SamplerState.LinearWrap;
            shader.CurrentTechnique.Passes[0].Apply();
        }
        public override void ClearInstances() => LeafRecoveryMaskSystem.Clear();

        public override void DrawInstances()
        {
            // Flush Calamity's mask batch before drawing V3 instanced geometry into its target.
            var state = new SpriteBatchState(Main.spriteBatch);
            if (state.BeginCalled) Main.spriteBatch.End();
            try
            {
                ParticleManagerV3.InstancedParticleEffect.UseOffScreenRange = false;
                if (IsFront) LeafRecoveryMaskSystem.FrontBuffer?.Render();
                else LeafRecoveryMaskSystem.Buffer?.Render();
            }
            finally
            {
                if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state);
            }
        }
    }
    public sealed class LeafRecoveryFrontMetaball : LeafRecoveryMetaball
    {
        protected override bool IsFront => true;
    }
}
