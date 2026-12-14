using System.ComponentModel;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
namespace CAmod.Internal.ParticleLibrary;
public enum ParticleLimit { None, Low, Medium, High, Unlimited }
public sealed class InternalParticleConfig : ModConfig {
 public override ConfigScope Mode => ConfigScope.ClientSide;
 [DefaultValue(ParticleLimit.High), ReloadRequired]
 public ParticleLimit Detail = ParticleLimit.High;
}
internal static class VendorRuntime {
 internal static log4net.ILog Log => ModLoader.GetMod("CAmod").Logger;
 internal static ParticleLimit Limit => ModContent.GetInstance<InternalParticleConfig>().Detail;
}
