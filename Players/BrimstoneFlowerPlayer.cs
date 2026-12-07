using Terraria.ModLoader;
namespace CAmod.Players {
public sealed class BrimstoneFlowerPlayer : ModPlayer {
        // Epi/hypocycloid flower outline emitted at the projectile. Lengths: px; times: ticks.
        public bool iiEnabled = true;
        public int iiPetals = 5, iiSamples = 200, iiEmissionInterval = 6;
        public float iiValleyRadius = .45f, iiBlendStart = .55f, iiBlendEnd = 1f;
        public float iiHypoScale = 1.1f, iiRadius = 48f;
        public float iiRotationRadians = 0f, iiRotationPerTick = 0f;
        public float iiOffsetX = 0f, iiOffsetY = 0f;
        public float iiParticleSizeMin = 25f, iiParticleSizeMax = 25f;
        public int iiParticleLifetimeMin = 60, iiParticleLifetimeMax = 90;
        public float iiLifetimeWeightPower = 1f;
        public int iiEffectDuration = 15;
        public int iiPlacementDelayTicks = 5;
        public int iiSoundDelayFrames = 15;
        public float iiSoundVolume = 1f;
        public float iiExpansionPower = 1f;
        public float iiShrinkPower = 2f, iiEndScale = 0f;
        public float iiFadeInFraction = .1f, iiOpacity = 1f;

public int iiProjectileLifetime = 1;
public float iiProjectileSpeed = 0f;
}}
