using Microsoft.Xna.Framework.Graphics;
using global::CAmod.Graphics.Rendering;
using CAmod.Graphics.Particles;
using Terraria.ModLoader;

namespace CAmod.Particles
{
    public class FlameWardSpiralSystem : ModSystem
    {
        public static GpuParticleBuffer<FlameWardProfile> Buffer;
        public static GpuParticleBuffer<FlameWardProfile> FrontBuffer;

        public override void OnModLoad()
        {
            if (Terraria.Main.dedServ) return;
            Buffer = new GpuParticleBuffer<FlameWardProfile>(3072)
                .SetBlendState(BlendState.Additive);
            GpuParticleManager.RegisterUpdatable(Buffer);
            GpuParticleManager.RegisterRenderable(Layer.BeforeNPCsBehindTiles, Buffer);

            FrontBuffer = new GpuParticleBuffer<FlameWardProfile>(1024)
                .SetBlendState(BlendState.Additive);
            GpuParticleManager.RegisterUpdatable(FrontBuffer);
            GpuParticleManager.RegisterRenderable(Layer.BeforeItems, FrontBuffer);
        }

        public override void Unload()
        {
            Buffer = null;
            FrontBuffer = null;
        }
    }
}
