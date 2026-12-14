using System;
using CAmod.Particles;
using CAmod.Players;
using Microsoft.Xna.Framework;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Particles;
using global::CAmod.Internal.ParticleLibrary.Utilities;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
namespace CAmod.Projectiles
{
    public sealed class BrimstoneFlower : ModProjectile
    {
        private float bloomRadius;
        private const int BloomGrowthTicks = 15;
        private float CurrentBloomRadius => bloomRadius * Math.Clamp(Projectile.ai[0] / BloomGrowthTicks, 0f, 1f);
        private bool IsBloom => Projectile.ai[1] == 1f;
        public override string Texture => "Terraria/Images/Projectile_0";
        private static float Safe(float value, float fallback, float min, float max)
            => BrimstoneTomeBolt.Safe(value, fallback, min, max);
        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 16;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 1;
            Projectile.penetrate = -1;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }
        public override void OnSpawn(IEntitySource source)
        {
            var s = Main.player[Projectile.owner].GetModPlayer<BrimstoneFlowerPlayer>();
            Projectile.timeLeft = Math.Clamp(s.iiProjectileLifetime, 1, 3600);
            Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * Safe(s.iiProjectileSpeed, 0f, 0f, 100f);
            if (IsBloom)
            {
                Projectile.timeLeft = BloomGrowthTicks;
                Projectile.friendly = true;
                Projectile.velocity = Vector2.Zero;
                bloomRadius = Safe(s.iiRadius, 48f, 0f, 2000f) * Math.Max(1f, Safe(s.iiHypoScale, 1.1f, 0f, 10f));
                Vector2 center = Projectile.Center;
                Projectile.width = Projectile.height = 1;
                Projectile.Center = center;
            }
            global::CAmod.Systems.BrimstoneFlowerSoundSystem.Schedule(Projectile.Center, s.iiSoundDelayFrames, s.iiSoundVolume);
        }
        public override bool PreDraw(ref Color lightColor) => false;
        public override bool? CanDamage() => IsBloom ? null : false;
        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) => modifiers.DisableCrit();
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // Count each actual AoE hit once, on the owning client, after defense/DR.
            if (IsBloom && Projectile.owner == Main.myPlayer)
                Main.player[Projectile.owner].GetModPlayer<BossFightTimerPlayer>()
                    .RecordBrimstoneFlowerDamage(damageDone);
        }
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (!IsBloom) return false;
            Vector2 nearest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
            float radius = CurrentBloomRadius;
            return Vector2.DistanceSquared(Projectile.Center, nearest) <= radius * radius;
        }
        public override void AI()
        {
            Projectile.ai[0]++;
            if (IsBloom)
            {
                Vector2 center = Projectile.Center;
                Projectile.width = Projectile.height = Math.Max(1, (int)MathF.Ceiling(CurrentBloomRadius * 2f));
                Projectile.Center = center;
                // localNPCHitCooldown = -1 keeps each NPC immune for this bloom's lifetime.
            }
            if (!Main.dedServ && (!IsBloom || Projectile.ai[0] == 1f))
                EmitFlower(Main.player[Projectile.owner].GetModPlayer<BrimstoneFlowerPlayer>());
        }
        private void EmitFlower(BrimstoneFlowerPlayer s)
        {
            if (!s.iiEnabled || ((int)Projectile.ai[0] - 1) % Math.Clamp(s.iiEmissionInterval, 1, 3600) != 0) return;
            int petals = Math.Clamp(s.iiPetals, 3, 64);
            int samples = Math.Clamp(s.iiSamples, 3, 2400);
            float valley = Safe(s.iiValleyRadius, .45f, 0f, 1f);
            float blendStart = Safe(s.iiBlendStart, .55f, 0f, .9999f);
            float blendEnd = Safe(s.iiBlendEnd, 1f, blendStart + .0001f, 1f);
            float radius = Safe(s.iiRadius, 48f, 0f, 2000f);
            float hypoScale = Safe(s.iiHypoScale, 1.1f, 0f, 10f);
            float rotation = Main.rand.NextFloat(MathHelper.TwoPi) + Safe(s.iiRotationRadians, 0f, -10000f, 10000f)
                + Projectile.ai[0] * Safe(s.iiRotationPerTick, 0f, -10f, 10f);
            Vector2 center = Projectile.Center + new Vector2(Safe(s.iiOffsetX, 0f, -2000f, 2000f), Safe(s.iiOffsetY, 0f, -2000f, 2000f));
            float sizeMin = Safe(s.iiParticleSizeMin, 30f, .1f, 500f);
            float sizeMax = Safe(s.iiParticleSizeMax, 35f, sizeMin, 500f);
            int lifeMin = Math.Clamp(s.iiParticleLifetimeMin, 1, 3600);
            int lifeMax = Math.Clamp(s.iiParticleLifetimeMax, lifeMin, 3600);
            float minRadius = petals / (petals + 2f);
            float halfPetal = MathHelper.Pi / petals;
            var points = new (Vector2 Offset, float Weight)[samples];
            for (int i = 0; i < samples; i++)
            {
                // Exclude the duplicate 2pi endpoint, otherwise the seam receives twice the particles.
                float theta = MathHelper.TwoPi * i / samples;
                Vector2 epi = ((petals + 1f) * theta.ToRotationVector2()
                    - ((petals + 1f) * theta).ToRotationVector2()) / (petals + 2f);
                float epiRadius = epi.Length();
                float radialT = Math.Clamp((epiRadius - minRadius) / (1f - minRadius), 0f, 1f);
                Vector2 deep = epi * (MathHelper.Lerp(valley, 1f, radialT) / epiRadius);
                float shifted = theta - halfPetal;
                Vector2 hypo = (((petals - 1f) * shifted.ToRotationVector2()
                    + (-(petals - 1f) * shifted).ToRotationVector2()) / petals).RotatedBy(halfPetal) * hypoScale;
                float t = Math.Clamp((radialT - blendStart) / (blendEnd - blendStart), 0f, 1f);
                float weight = t * t * t * (t * (6f * t - 15f) + 10f);
                Vector2 unrotated = Vector2.Lerp(deep, hypo, weight) * radius;
                // Explicit 2x2 rotation matrix, one random angle shared by the entire flower.
                float c = MathF.Cos(rotation), sn = MathF.Sin(rotation);
                Vector2 offset = new(c * unrotated.X - sn * unrotated.Y, sn * unrotated.X + c * unrotated.Y);
                points[i] = (offset, weight);
            }
            int duration = Math.Clamp(s.iiEffectDuration, 1, 3600);
            float nearest = float.MaxValue, farthest = 0f;
            foreach (var point in points)
            {
                float distance = point.Offset.Length();
                nearest = Math.Min(nearest, distance);
                farthest = Math.Max(farthest, distance);
            }
            for (int i = 0; i < samples; i++)
            {
                var point = points[i];
                float radialProgress = farthest > nearest + .0001f
                    ? Math.Clamp((point.Offset.Length() - nearest) / (farthest - nearest), 0f, 1f) : 0f;
                int delay = (int)MathF.Round(radialProgress * Math.Clamp(s.iiPlacementDelayTicks, 0, 3600));
                int life = (int)MathF.Round(MathHelper.Lerp(lifeMin, lifeMax,
                    MathF.Pow(point.Weight, Safe(s.iiLifetimeWeightPower, 1f, .01f, 20f))));
                BrimstoneTomeMaskSystem.Create(new ParticleInfo(center.ToNumerics(), Vector2.Zero.ToNumerics(),
                    0f, new System.Numerics.Vector2(Main.rand.NextFloat(sizeMin, sizeMax)), delay > 0 ? Color.Transparent : Color.White, life + delay,
                    Safe(s.iiShrinkPower, 2f, 1f, 20f), Safe(s.iiEndScale, 0f, 0f, 1f),
                    Safe(s.iiFadeInFraction, .1f, .001f, 1f), Safe(s.iiOpacity, 1f, 0f, 1f),
                    center.X, center.Y, point.Offset.X, point.Offset.Y,
                    duration, Safe(s.iiExpansionPower, 1f, .01f, 20f), delay));
            }
        }
    }
}
