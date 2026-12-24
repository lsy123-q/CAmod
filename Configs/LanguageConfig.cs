using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace CAmod.Configs
{
    public sealed class LanguageConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ClientSide;

        [DefaultValue("한국어")]
        [OptionStrings(new[] { "한국어", "English", "简体中文" })]
        public string Language = "한국어";

        public override void OnChanged()
            => global::CAmod.Systems.KoreanLocalizationSystem.RefreshLanguage();
    }
}
