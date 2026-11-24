using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace CAmod.Configs
{
    public sealed class LanguageConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ClientSide;

        [DefaultValue(true)]
        [ReloadRequired]
        public bool UseKorean = true;
    }
}
