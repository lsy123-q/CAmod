// Finalized weapon tuning and colors. No runtime player editor fields.
namespace CAmod.Projectiles
{
    internal static class PrometheusSettings
    {
        internal const float PrometheusWeaponDistance = -25f;
        internal const float PrometheusWeaponOffsetY = -5f;
        internal const float PrometheusAimLerpSpeed = 0.3f;
        internal const bool PrometheusRibbonEnabled = true;
        internal const int PrometheusRibbonHistoryLength = 45;
        internal const int PrometheusRibbonSamples = 64;
        internal const float PrometheusRibbonMaxLength = 550f;
        internal const float PrometheusRibbonWidth = 20f;
        internal const float PrometheusRibbonBulgePosition = 0f;
        internal const float PrometheusRibbonFrontRoundPower = 0.5f;
        internal const float PrometheusRibbonTailTaperPower = 3f;
        internal const float PrometheusRibbonSlowTailTaperPower = 8f;
        internal const float PrometheusRibbonTaperSpeedMin = 0f;
        internal const float PrometheusRibbonTaperSpeedMax = 38f;
        internal const float PrometheusRibbonHeadWidthRatio = 0f;
        internal const float PrometheusRibbonTailWidthRatio = 0f;
        internal const float PrometheusRibbonSplineStrength = 1f;
        internal const float PrometheusRibbonHeadTangentAlign = 1f;
        internal const float PrometheusRibbonOpacity = 1f;
        internal const float PrometheusRibbonAlphaTaperPower = 4f;
        internal const float PrometheusRibbonOffsetAlongAim = 0f;
        internal const float PrometheusRibbonOffsetY = 0f;
        internal const float PrometheusRibbonBreakDistance = 240f;
        internal const float PrometheusRibbonCullMargin = 500f;
        internal const float PrometheusRibbonExpireLengthPower = 1f;
        internal const float PrometheusRibbonExpireWidthPower = 1f;
        internal const int PrometheusRibbonDetachFadeTicks = 10;
        internal const float PrometheusRibbonDetachFadePower = 1f;
        internal const bool PrometheusExplosionEnabled = true;
        internal const int PrometheusExplosionCount = 26;
        internal const float PrometheusExplosionSizeMin = 8f;
        internal const float PrometheusExplosionSizeMax = 8f;
        internal const int PrometheusExplosionLifetimeMin = 35;
        internal const int PrometheusExplosionLifetimeMax = 35;
        internal const float PrometheusExplosionSpeedMin = 3f;
        internal const float PrometheusExplosionSpeedMax = 3f;
        internal const float PrometheusExplosionSpawnRadius = 2f;
        internal const float PrometheusExplosionVelocityDamping = 0.94f;
        internal const float PrometheusExplosionShrinkPower = 1f;
        internal const float PrometheusExplosionOpacity = 1f;
        internal const float PrometheusExplosionFadeOutPower = 1f;
        internal const float PrometheusExplosionStretch = 0.25f;
        internal const float PrometheusExplosionStretchMax = 3f;
        internal const float PrometheusLayerSpeed = 125f;
        internal const float PrometheusLayerScale = 1f;
        internal const float PrometheusEdgeThickness = 2f;
        internal static readonly Microsoft.Xna.Framework.Color PrometheusEdgeColor = new(210, 150, 70);
        internal const float PrometheusProjectileVisualScale = 0.9f;
        internal const float PrometheusProjectileOpacity = 1f;
        internal const int PrometheusExpireShrinkTicks = 5;
        internal const float PrometheusMaskOpacity = 0.85f;
        internal const int PrometheusDayNightFadeTicks = 30;
        internal static readonly Microsoft.Xna.Framework.Color PrometheusNightEdgeColor = new(140, 140, 255);
        internal static readonly Microsoft.Xna.Framework.Color PrometheusLightColor = new(255, 109, 0);
        internal static readonly Microsoft.Xna.Framework.Color PrometheusNightLightColor = new(140, 235, 255);
        internal const float PrometheusLightIntensity = 0.7f;
        internal static readonly Microsoft.Xna.Framework.Color PrometheusLayerColor = new(150, 125, 100, 0);
        internal static readonly Microsoft.Xna.Framework.Color PrometheusNightLayerColor = new(165, 185, 205, 0);
        internal static readonly Microsoft.Xna.Framework.Color PrometheusNightAdditiveEdgeColor = new(110, 155, 255);
        internal static readonly Microsoft.Xna.Framework.Color PrometheusDayAdditiveEdgeColor = new(255, 125, 70);
        internal static readonly Microsoft.Xna.Framework.Color PrometheusDayOuterEdgeColor = new(110, 75, 45);
        internal const float PrometheusDaySaturation = 0.85f;
        internal const float WeaponDistance = PrometheusWeaponDistance;
        internal const float WeaponOffsetY = PrometheusWeaponOffsetY;
        internal const float AimLerpSpeed = PrometheusAimLerpSpeed;
    }
}
