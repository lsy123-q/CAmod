using CAmod.Graphics.Particles;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.ModLoader;
using global::CAmod.Graphics.Rendering;

namespace CAmod.Particles
{
    public class CosmicParticleSystem : ModSystem
    {
        public static GpuParticleBuffer<CosmicProfile> Buffer;

        public override void OnModLoad()
        {
            Buffer = new GpuParticleBuffer<CosmicProfile>(50000)
    .SetBlendState(Microsoft.Xna.Framework.Graphics.BlendState.Additive);

            GpuParticleManager.RegisterUpdatable(Buffer);
            GpuParticleManager.RegisterRenderable(
    Layer.BeforeDust,
    Buffer
);
        }

        public override void Unload()
        {
            Buffer = null;
        }
    }
}
