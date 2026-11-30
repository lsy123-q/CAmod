using Microsoft.Xna.Framework;
using Terraria.ModLoader;

namespace CAmod.Players
{
    // Editor-friendly settings. Speeds: px/tick; lifetimes: ticks; angles: radians.
    public sealed class BrimstoneTomePlayer : ModPlayer
    {
        public int BBBProjectileHitboxWidth = 48, BBBProjectileHitboxHeight = 48;
        public float BBBProjectileInitialSpeed = .1f, BBBProjectileMaximumSpeed = 25f;
        public float BBBProjectileAccelerationPerTick = .5f;
        public int BBBProjectileAccelerationTicks = 30, BBBProjectileLifetime = 180;
        public float BBBProjectileHitSpeedMultiplier = .1f;

        public bool BBBHomingEnabled = true;
        public float BBBHomingRange = 500f, BBBHomingTurnRadians = .05f;

        public bool BBBParticlesEnabled = true, BBBInterpolateParticles = true;
        public float BBBParticleSpacing = 2.5f;
        public int BBBInterpolationLimit = 100, BBBParticlesPerSample = 100;
        public float BBBSpawnWidth = 0f, BBBSpawnHeight = 0f;
        public float BBBSpiralSpeedMin = 1f, BBBSpiralSpeedMax = 2f;
        public float BBBSpiralRadiusMin = 8f, BBBSpiralRadiusMultiplier = 3f;
        public float BBBSpiralAngularMultiplier = 125f;
        public float BBBSpawnOffsetX = 0f, BBBSpawnOffsetY = 0f;
        public float BBBParticleSizeMin = 30f, BBBParticleSizeMax = 35f;
        public int BBBParticleLifetimeMin = 5, BBBParticleLifetimeMax = 10;
        public float BBBSpiralTurns = .1f, BBBSpiralEasePower = 1.001f;
        public float BBBSpiralRadialGrowth = 15f, BBBSpiralRiseSpeed = 0f;
        public float BBBParticleStretch = 0f, BBBParticleEndScale = 0f;
        public float BBBParticleFadeInFraction = .1f;

        // Straight central trail: independent of the BBB spiral, distances in px, life in ticks.
        public bool CCCParticlesEnabled = true, CCCInterpolateParticles = true;
        public float CCCParticleSpacing = 2.5f;
        public int CCCInterpolationLimit = 100, CCCParticlesPerSample = 1;
        public float CCCParticleSizeMin = 15f, CCCParticleSizeMax = 15f;
        public int CCCParticleLifetimeMin = 20, CCCParticleLifetimeMax = 20;
        public float CCCSpawnOffsetX = 0f, CCCSpawnOffsetY = 0f;
        public float CCCBackwardOffset = 0f;
        // Scale = end + (1-end) * (1-age/lifetime)^power. >1: fast early shrink.
        public float CCCShrinkPower = 2f, CCCParticleEndScale = 0f;
        public float CCCParticleFadeInFraction = .1f, CCCParticleOpacity = 1f;

        // CalamitasMetaball: original layer ranges approximately (21,0,7)..(70,0,23).
        public Color BBBLayerDarkColor = new(21, 0, 7), BBBLayerColor = new(125, 0, 23);
        public Color BBBEdgeColor = Color.Crimson;
        public float BBBLayerScrollSpeed = 25f, BBBLayerTextureScale = .1f;
        public float BBBEdgeThickness = 2f, BBBMaskOpacity = 1f;
    }
}
