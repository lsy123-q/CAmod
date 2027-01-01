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
    public class BloodParticleSystem : ModSystem
    {
        public static GpuParticleBuffer<BloodProfile> Buffer;

        public override void OnModLoad()
        {
            Buffer = new GpuParticleBuffer<BloodProfile>(50000)
    .SetBlendState(Microsoft.Xna.Framework.Graphics.BlendState.AlphaBlend);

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
