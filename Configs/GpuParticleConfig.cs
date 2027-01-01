using System.ComponentModel;
using Terraria.ModLoader.Config;
namespace CAmod.Configs;
public sealed class GpuParticleConfig:ModConfig
{
 public override ConfigScope Mode=>ConfigScope.ClientSide;
 [DefaultValue(250000),Range(0,250000),Increment(1000)]
 public int ParticleLimit=250000;
}
