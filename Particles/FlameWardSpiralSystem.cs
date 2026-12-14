using Microsoft.Xna.Framework.Graphics;
using global::CAmod.Internal.ParticleLibrary.Core;
using global::CAmod.Internal.ParticleLibrary.Core.V3;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Particles;
using Terraria.ModLoader;

namespace CAmod.Particles
{
    public class FlameWardSpiralSystem : ModSystem
    {
        public static ParticleBuffer<FlameWardSpiralBehavior> Buffer;
        public static ParticleBuffer<FlameWardSpiralBehavior> FrontBuffer;

        public override void OnModLoad()
        {
            if (Terraria.Main.dedServ) return;
            Buffer = new ParticleBuffer<FlameWardSpiralBehavior>(3072)
                .SetBlendState(BlendState.Additive);
            ParticleManagerV3.RegisterUpdatable(Buffer);
            ParticleManagerV3.RegisterRenderable(Layer.BeforeNPCsBehindTiles, Buffer);

            FrontBuffer = new ParticleBuffer<FlameWardSpiralBehavior>(1024)
                .SetBlendState(BlendState.Additive);
            ParticleManagerV3.RegisterUpdatable(FrontBuffer);
            ParticleManagerV3.RegisterRenderable(Layer.BeforeItems, FrontBuffer);
        }

        public override void Unload()
        {
            Buffer = null;
            FrontBuffer = null;
        }
    }
}
