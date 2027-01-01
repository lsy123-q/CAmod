using System;
using Terraria;
using CAmod.Graphics.Particles;
using Terraria.ModLoader;
using global::CAmod.Graphics.Rendering;

namespace CAmod.Particles
{
    public class FireParticleSystem : ModSystem
    {
        private const int CapacityPerBuffer = 10000;
        private const double NormalLoad = 10000d;
        public static int ActiveParticleCount { get; private set; }
        public static float TimeAcceleration { get; private set; } = 1f;
        internal static int LifetimeSteps { get; private set; } = 1;
        private static ulong lastUpdateTick = ulong.MaxValue;
        private static double lifetimeCredit;

        internal static void ParticleCreated()
        {
            ActiveParticleCount++;
        }

        internal static void ParticleExpired()
        {
            ActiveParticleCount = Math.Max(0, ActiveParticleCount - 1);
        }

        internal static void PrepareUpdate()
        {
            if (lastUpdateTick == Main.GameUpdateCount)
                return;
            lastUpdateTick = Main.GameUpdateCount;
            // Snapshot once for all six buffers, after emission and before their updates.
            double acceleration = Math.Max(1d, ActiveParticleCount / NormalLoad);
            TimeAcceleration = (float)acceleration;
            lifetimeCredit += acceleration;
            LifetimeSteps = Math.Max(1, (int)Math.Floor(lifetimeCredit + 1e-9));
            lifetimeCredit = Math.Max(0d, lifetimeCredit - LifetimeSteps);
        }

        private static void ResetLoadTracking()
        {
            ActiveParticleCount = 0;
            TimeAcceleration = 1f;
            LifetimeSteps = 1;
            lifetimeCredit = 0d;
            lastUpdateTick = ulong.MaxValue;
        }

        public static GpuParticleBuffer<FireProfile> Buffer1;
        public static GpuParticleBuffer<Fire2Profile> Buffer2;
        public static GpuParticleBuffer<Fire3Profile> Buffer3;

        public static GpuParticleBuffer<AdditiveFireProfile> AdditiveBuffer1;
        public static GpuParticleBuffer<AdditiveFire2Profile> AdditiveBuffer2;
        public static GpuParticleBuffer<AdditiveFire3Profile> AdditiveBuffer3;

        public override void OnModLoad()
        {
            ResetLoadTracking();
            Buffer1 = new GpuParticleBuffer<FireProfile>(CapacityPerBuffer)
                .SetBlendState(Microsoft.Xna.Framework.Graphics.BlendState.NonPremultiplied);

            Buffer2 = new GpuParticleBuffer<Fire2Profile>(CapacityPerBuffer)
                .SetBlendState(Microsoft.Xna.Framework.Graphics.BlendState.NonPremultiplied);

            Buffer3 = new GpuParticleBuffer<Fire3Profile>(CapacityPerBuffer)
                .SetBlendState(Microsoft.Xna.Framework.Graphics.BlendState.NonPremultiplied);

            // Same textures and motion; additive variants retain the original long gray palette.
            AdditiveBuffer1 = new GpuParticleBuffer<AdditiveFireProfile>(CapacityPerBuffer)
                .SetBlendState(Microsoft.Xna.Framework.Graphics.BlendState.Additive);
            AdditiveBuffer2 = new GpuParticleBuffer<AdditiveFire2Profile>(CapacityPerBuffer)
                .SetBlendState(Microsoft.Xna.Framework.Graphics.BlendState.Additive);
            AdditiveBuffer3 = new GpuParticleBuffer<AdditiveFire3Profile>(CapacityPerBuffer)
                .SetBlendState(Microsoft.Xna.Framework.Graphics.BlendState.Additive);

            GpuParticleManager.RegisterUpdatable(AdditiveBuffer1);
            GpuParticleManager.RegisterUpdatable(AdditiveBuffer2);
            GpuParticleManager.RegisterUpdatable(AdditiveBuffer3);

            GpuParticleManager.RegisterUpdatable(Buffer1);
            GpuParticleManager.RegisterUpdatable(Buffer2);
            GpuParticleManager.RegisterUpdatable(Buffer3);

            GpuParticleManager.RegisterRenderable(
    Layer.BeforeNPCsBehindTiles,
    Buffer1
);

            GpuParticleManager.RegisterRenderable(
                Layer.BeforeNPCsBehindTiles,
                Buffer2
            );

            GpuParticleManager.RegisterRenderable(
                Layer.BeforeNPCsBehindTiles,
                Buffer3
            );
            // Draw the glowing particles after the translucent particles on the same layer.
            GpuParticleManager.RegisterRenderable(Layer.BeforeNPCsBehindTiles, AdditiveBuffer1);
            GpuParticleManager.RegisterRenderable(Layer.BeforeNPCsBehindTiles, AdditiveBuffer2);
            GpuParticleManager.RegisterRenderable(Layer.BeforeNPCsBehindTiles, AdditiveBuffer3);
        }

        public override void Unload()
        {
            ResetLoadTracking();
            Buffer1 = null;
            Buffer2 = null;
            Buffer3 = null;
            AdditiveBuffer1 = null;
            AdditiveBuffer2 = null;
            AdditiveBuffer3 = null;
        }
    }
}
