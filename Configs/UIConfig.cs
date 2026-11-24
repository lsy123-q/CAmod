using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using System.ComponentModel;

namespace CAmod.Configs
{
    public class UIConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ClientSide;

        [Header("BloodMageCooldownUI")]
        [DefaultValue(16f)] [Range(0f, 1920f)]
        public float BloodMageUIPosX = 16f;
        [DefaultValue(794f)] [Range(0f, 1080f)]
        public float BloodMageUIPosY = 794f;

        [Header("DimensionGateCooldownUI")]
        [DefaultValue(16f)] [Range(0f, 1920f)]
        public float DimensionGateUIPosX = 16f;
        [DefaultValue(794f)] [Range(0f, 1080f)]
        public float DimensionGateUIPosY = 794f;

        [Header("LeafShieldCooldownUI")]
        [DefaultValue(16f)] [Range(0f, 1920f)]
        public float LeafShieldUIPosX = 16f;
        [DefaultValue(794f)] [Range(0f, 1080f)]
        public float LeafShieldUIPosY = 794f;

        [Header("LumenAegisCooldownUI")]
        [DefaultValue(16f)] [Range(0f, 1920f)]
        public float LumenAegisUIPosX = 16f;
        [DefaultValue(794f)] [Range(0f, 1080f)]
        public float LumenAegisUIPosY = 794f;

        [Header("BloodGodHeartCooldownUI")]
        [DefaultValue(16f)] [Range(0f, 1920f)]
        public float BloodGodHeartUIPosX = 16f;
        [DefaultValue(794f)] [Range(0f, 1080f)]
        public float BloodGodHeartUIPosY = 794f;

        [Header("ArcaneCooldownUI")]
        [DefaultValue(1f)] [Range(0.5f, 2f)] [Increment(0.05f)]
        public float ArcaneCooldownUIScale = 1f;
        [DefaultValue(1.35f)] [Range(0.5f, 3f)] [Increment(0.05f)]
        public float ArcaneAccessoryImageScale = 1.35f;
        [DefaultValue(0.75f)] [Range(0.25f, 2f)] [Increment(0.05f)]
        public float ArcaneAccessoryWorldScale = 0.75f;

        [DefaultValue(0.95f)] [Range(0f, 1f)] [Increment(0.05f)]
        public float CooldownUIIconAlpha = 0.95f;

        [DefaultValue(0.8f)] [Range(0f, 1f)] [Increment(0.05f)]
        public float CooldownUIOverallAlpha = 0.8f;
    }
}
