using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using CAmod.Systems;

namespace CAmod.Players
{
    public sealed class RecoveryGrowthPlayer : ModPlayer
    {
        public bool hhhParticlesEnabled = true;
        public Color hhhMaskColor = new Color(184, 255, 107);
        public Color hhhEdgeColor = new Color(129, 255, 127);
        public float hhhLayerSpeed = 25f;
        public float hhhParticlesPerHP = 15f;
        public int hhhMaxParticlesPerHeal = 30;
        public int hhhLifetimeMin = 20, hhhLifetimeMax = 30;
        public float hhhSizeMin = 3f, hhhSizeMax = 6f;
        public float hhhSpawnRangeX = 40f, hhhSpawnRangeY = 40f;
        public float hhhSpeedMin = 2f, hhhSpeedMax = 4f;
        public float hhhAttraction = .16f;
        public float hhhVelocityDamping = .96f;
        public float hhhStretch = .25f;
        public float hhhShrinkPower = .5f;
        public float hhhOpacity = .33f;
        public float hhhStartAlpha = 0f;
        public int hhhFadeInTicks = 5;
        public float hhhFrontChance = .15f;
        private static float Safe(float value, float fallback, float min, float max)
            => float.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
        private float LeafGrowth => Player.GetModPlayer<LeafWardPlayer>().leafShieldEquipped
            ? LeafWardSystem.GetLeafShieldStage(Player) / 40f : 0f;
        private bool LumenRecovery
        {
            get
            {
                var l = Player.GetModPlayer<LumenAegisPlayer>();
                return l.lumenAegisEquipped && l.lumenAegisCooldown > 0 && l.lumenAegisShield <= 0;
            }
        }
        public float TimerBonus => LeafGrowth + (LumenRecovery ? 1f : 0f);
        internal float BaseNaturalRegen;
        internal float NaturalRegenBonus => Math.Max(.5f * LeafGrowth, LumenRecovery ? .75f : 0f);
        internal void EmitRecovery(int healed)
        {
            if (Main.dedServ || !hhhParticlesEnabled || Player.statLife >= Player.statLifeMax2) return;
            int count = Math.Min(Math.Clamp(hhhMaxParticlesPerHeal, 0, 2000),
                (int)MathF.Round(healed * Safe(hhhParticlesPerHP, 15f, 0f, 2000f)));
            if (LeafGrowth <= 0f) return;
            int lifeMin = Math.Clamp(hhhLifetimeMin, 1, 3600);
            int lifeMax = Math.Clamp(hhhLifetimeMax, lifeMin, 3600);
            float sizeMin = Safe(hhhSizeMin, 3f, .1f, 500f);
            float sizeMax = Safe(hhhSizeMax, 6f, sizeMin, 500f);
            float speedMin = Safe(hhhSpeedMin, 2f, 0f, 100f);
            float speedMax = Safe(hhhSpeedMax, 4f, speedMin, 100f);
            for (int i = 0; i < count; i++)
            {
                if (Main.rand.NextFloat() > LeafGrowth) continue;
                float rangeX = Safe(hhhSpawnRangeX, 40f, 0f, 2000f);
                float rangeY = Safe(hhhSpawnRangeY, 40f, 0f, 2000f);
                Vector2 offset = Main.rand.NextVector2Square(-rangeX, rangeX);
                offset.Y = Main.rand.NextFloat(-rangeY, rangeY);
                float speed = Main.rand.NextFloat(speedMin, speedMax);
                var position = Player.Center + offset;
                var velocity = (-offset).SafeNormalize(Vector2.UnitY) * speed;
                Particles.LeafRecoveryMaskSystem.Create(new global::CAmod.Internal.ParticleLibrary.Core.V3.Particles.ParticleInfo(
                    new System.Numerics.Vector2(position.X, position.Y),
                    new System.Numerics.Vector2(velocity.X, velocity.Y), 0f,
                    new System.Numerics.Vector2(Main.rand.NextFloat(sizeMin, sizeMax)), Color.White,
                    Main.rand.Next(lifeMin, lifeMax + 1), Player.whoAmI, speed,
                    Safe(hhhAttraction, .16f, 0f, 1f), Safe(hhhVelocityDamping, .96f, 0f, 1f),
                    Safe(hhhStretch, .25f, 0f, 10f), Safe(hhhShrinkPower, .5f, .01f, 10f),
                    Safe(hhhOpacity, .33f, 0f, 1f), Safe(hhhStartAlpha, 0f, 0f, 1f),
                    Math.Clamp(hhhFadeInTicks, 0, 3600), Player.Center.X, Player.Center.Y),
                    front: Main.rand.NextFloat() < Safe(hhhFrontChance, .15f, 0f, 1f));
            }
        }
    }
}
