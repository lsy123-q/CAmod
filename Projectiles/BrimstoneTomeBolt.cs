using System;
using System.IO;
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
    public sealed class BrimstoneTomeBolt : ModProjectile
    {
        private Vector2 direction, previousCenter;
        private bool initialized, hasPrevious, interpolationWasEnabled;
        private float previousAngle, previousSpeed;
        private Vector2 previousTrailCenter;
        private bool hasTrailCenter;
        private float trailDistanceRemainder;
        private bool hasTouchedEnemy;
        public override string Texture => "Terraria/Images/Projectile_0";
        public static float Safe(float value, float fallback, float min, float max)
            => float.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 48;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 180;
            // Deliberately retain vanilla owner immunity; no local/static immunity overrides.
        }
        public override void OnSpawn(IEntitySource source)
        {
            Projectile.ai[1] = 1f;
            var settings = Main.player[Projectile.owner].GetModPlayer<BrimstoneTomePlayer>();
            Projectile.timeLeft = Math.Clamp(settings.BBBProjectileLifetime, 1, 3600);
        }
        public override bool PreDraw(ref Color lightColor) => false;
        public override void AI()
        {
            var settings = Main.player[Projectile.owner].GetModPlayer<BrimstoneTomePlayer>();
            if (!initialized)
            {
                direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
                initialized = true;
            }
            Vector2 center = Projectile.Center;
            Projectile.width = Math.Clamp(settings.BBBProjectileHitboxWidth, 1, 512);
            Projectile.height = Math.Clamp(settings.BBBProjectileHitboxHeight, 1, 512);
            Projectile.Center = center;
            if (Projectile.ai[2] != 0f)
                Projectile.velocity = Vector2.Zero;
            else
            {
                float start = Safe(settings.BBBProjectileInitialSpeed, 6f, 0f, 100f);
                float maximum = Safe(settings.BBBProjectileMaximumSpeed, 12f, start, 200f);
                float acceleration = Safe(settings.BBBProjectileAccelerationPerTick, .2f, 0f, 20f);
                float age = Math.Min(Projectile.ai[0], Math.Clamp(settings.BBBProjectileAccelerationTicks, 0, 3600));
                float speed = Math.Min(maximum, start + acceleration * age);
                // Contact slowdown is recomputed every tick, independent of damage immunity.
                bool touchingEnemy = false;
                foreach (NPC npc in Main.ActiveNPCs)
                    if (npc.CanBeChasedBy(Projectile) && Projectile.Hitbox.Intersects(npc.Hitbox))
                    { touchingEnemy = true; break; }
                // Latch contact before steering; owner immunity must not preserve homing.
                if (touchingEnemy && !hasTouchedEnemy)
                {
                    hasTouchedEnemy = true;
                    Projectile.netUpdate = true;
                }
                UpdateHoming(settings, speed);
                Projectile.ai[1] = touchingEnemy ? Safe(settings.BBBProjectileHitSpeedMultiplier, .1f, 0f, 1f) : 1f;
                Projectile.velocity = direction * speed * Projectile.ai[1];
            }
            Projectile.ai[0]++;
            if (!Main.dedServ)
            {
                EmitParticles(settings);
                EmitStraightTrail(settings);

            }
        }
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(ModContent.BuffType<CalamityMod.Buffs.DamageOverTime.BrimstoneFlames>(), 180);

        }
        private void UpdateHoming(BrimstoneTomePlayer settings, float projectileSpeed)
        {
            if (hasTouchedEnemy || !settings.BBBHomingEnabled) return;
            float range = Safe(settings.BBBHomingRange, 500f, 0f, 3000f);
            float rangeSquared = range * range;
            NPC best = null;
            float bestDistance = float.MaxValue;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy(Projectile)) continue;
                float distance = Vector2.DistanceSquared(Projectile.Center, npc.Center);
                if (distance > rangeSquared) continue;
                if (best == null || npc.life > best.life || (npc.life == best.life && distance < bestDistance))
                { best = npc; bestDistance = distance; }
            }
            if (best == null) return;
            Vector2 relative = best.Center - Projectile.Center;
            Vector2 aimPoint = best.Center;
            // Re-solve each tick with this tick's accelerated speed. Turn rate still limits steering.
            if (global::CAmod.Utilities.InterceptPrediction.TryTime(relative.X, relative.Y,
                best.velocity.X, best.velocity.Y, projectileSpeed, out double interceptTime)
                && interceptTime <= Projectile.timeLeft)
                aimPoint += best.velocity * (float)interceptTime;
            // No reachable positive root: retain direct pursuit rather than using a negative/NaN time.
            Vector2 desired = (aimPoint - Projectile.Center).SafeNormalize(direction);
            float delta = MathHelper.WrapAngle(desired.ToRotation() - direction.ToRotation());
            float turn = Safe(settings.BBBHomingTurnRadians, .05f, 0f, MathHelper.Pi);
            direction = direction.RotatedBy(Math.Clamp(delta, -turn, turn)).SafeNormalize(direction);
        }
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(hasTouchedEnemy);
            writer.Write(direction.X);
            writer.Write(direction.Y);
        }
        public override void ReceiveExtraAI(BinaryReader reader)
        {
            hasTouchedEnemy |= reader.ReadBoolean();
            Vector2 received = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            if (float.IsFinite(received.X) && float.IsFinite(received.Y) && received.LengthSquared() > .0001f)
            { direction = received.SafeNormalize(Vector2.UnitX); initialized = true; }
        }
        // Keep the NPC damage hitbox large; tiles test only the projectile's center pixel.
        public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough,
            ref Vector2 hitboxCenterFrac)
        {
            width = height = 1;
            hitboxCenterFrac = new Vector2(.5f);
            return true;
        }
        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            Projectile.ai[2] = 1f;
            Projectile.velocity = Vector2.Zero;
            Projectile.tileCollide = false;
            Projectile.netUpdate = true;
            return false;
        }
        private void EmitStraightTrail(BrimstoneTomePlayer settings)
        {
            if (!settings.CCCParticlesEnabled)
            { hasTrailCenter = false; trailDistanceRemainder = 0f; return; }
            Vector2 current = Projectile.Center
                + new Vector2(Safe(settings.CCCSpawnOffsetX, 0, -500, 500), Safe(settings.CCCSpawnOffsetY, 0, -500, 500))
                - direction * Safe(settings.CCCBackwardOffset, 0, 0, 500);
            if (!hasTrailCenter || !settings.CCCInterpolateParticles)
            {
                SpawnStraightTrail(settings, current);
                previousTrailCenter = current; hasTrailCenter = true; trailDistanceRemainder = 0;
                return;
            }
            float distance = Vector2.Distance(previousTrailCenter, current);
            if (distance < .0001f)
                SpawnStraightTrail(settings, current);
            else
            {
                float spacing = Safe(settings.CCCParticleSpacing, 2.5f, .25f, 100f);
                float first = spacing - trailDistanceRemainder;
                int needed = (int)MathF.Floor((distance + trailDistanceRemainder) / spacing);
                int count = Math.Min(needed, Math.Clamp(settings.CCCInterpolationLimit, 1, 1000));
                for (int i = 0; i < count; i++)
                {
                    float along = needed > count ? distance * (i + 1f) / count : first + i * spacing;
                    SpawnStraightTrail(settings, Vector2.Lerp(previousTrailCenter, current, Math.Clamp(along / distance, 0f, 1f)));
                }
                trailDistanceRemainder = (distance + trailDistanceRemainder) % spacing;
            }
            previousTrailCenter = current;
        }
        private void SpawnStraightTrail(BrimstoneTomePlayer settings, Vector2 position)
        {
            float minimum = Safe(settings.CCCParticleSizeMin, 30f, .1f, 500f);
            float maximum = Safe(settings.CCCParticleSizeMax, 35f, minimum, 500f);
            int lifeMin = Math.Clamp(settings.CCCParticleLifetimeMin, 1, 3600);
            int lifeMax = Math.Clamp(settings.CCCParticleLifetimeMax, lifeMin, 3600);
            for (int i = 0; i < Math.Clamp(settings.CCCParticlesPerSample, 0, 100); i++)
                BrimstoneTomeMaskSystem.Create(new ParticleInfo(position.ToNumerics(), Vector2.Zero.ToNumerics(),
                    0f, new System.Numerics.Vector2(Main.rand.NextFloat(minimum, maximum)), Color.White,
                    Main.rand.Next(lifeMin, lifeMax + 1),
                    Safe(settings.CCCShrinkPower, 3f, 1f, 20f),
                    Safe(settings.CCCParticleEndScale, 0f, 0f, 1f),
                    Safe(settings.CCCParticleFadeInFraction, .1f, .001f, 1f),
                    Safe(settings.CCCParticleOpacity, 1f, 0f, 1f)));
        }
        private void EmitParticles(BrimstoneTomePlayer settings)
        {
            if (!settings.BBBParticlesEnabled)
            { hasPrevious = false; return; }
            // Unlimited's random endpoint / angle / speed emission, in world coordinates.
            float width = Safe(settings.BBBSpawnWidth, .5f, 0f, 20f) * Projectile.width;
            float height = Safe(settings.BBBSpawnHeight, .5f, 0f, 20f) * Projectile.height;
            Vector2 current = Projectile.Center + new Vector2(Main.rand.NextFloat(-width, width), Main.rand.NextFloat(-height, height))
                + new Vector2(Safe(settings.BBBSpawnOffsetX, 0, -500, 500), Safe(settings.BBBSpawnOffsetY, 0, -500, 500));
            float angle = Main.rand.NextFloat(MathHelper.TwoPi);
            float minimumSpeed = Safe(settings.BBBSpiralSpeedMin, .8f, 0f, 20f);
            float speed = Main.rand.NextFloat(minimumSpeed, Safe(settings.BBBSpiralSpeedMax, 1.8f, minimumSpeed, 20f));
            bool interpolate = settings.BBBInterpolateParticles && hasPrevious && interpolationWasEnabled;
            Vector2 start = interpolate ? previousCenter : current;
            float startAngle = interpolate ? previousAngle : angle;
            float startSpeed = interpolate ? previousSpeed : speed;
            int count = Math.Clamp(settings.BBBParticlesPerSample, 0, 100);
            if (count > 0)
            {
                if (interpolate)
                    count = Math.Max(count, (int)MathF.Ceiling(Vector2.Distance(start, current) / Safe(settings.BBBParticleSpacing, 2.5f, .25f, 100f)));
                count = Math.Clamp(count, 1, Math.Clamp(settings.BBBInterpolationLimit, 1, 1000));
                float delta = MathHelper.WrapAngle(angle - startAngle);
                for (int i = 1; i <= count; i++)
                {
                    float t = i / (float)count;
                    SpawnAt(settings, Vector2.Lerp(start, current, t), startAngle + delta * t,
                        MathHelper.Lerp(startSpeed, speed, t));
                }
            }
            previousCenter = current; previousAngle = angle; previousSpeed = speed;
            hasPrevious = true; interpolationWasEnabled = settings.BBBInterpolateParticles;
        }
        private void SpawnAt(BrimstoneTomePlayer settings, Vector2 position, float angle, float speed)
        {
            float radius = Math.Max(Safe(settings.BBBSpiralRadiusMin, 1f, 0f, 200f),
                speed * Safe(settings.BBBSpiralRadiusMultiplier, 2f, 0f, 100f));
            Vector2 anchor = position - angle.ToRotationVector2() * radius;
            float minimum = Safe(settings.BBBParticleSizeMin, 12f, .1f, 500f);
            float maximum = Safe(settings.BBBParticleSizeMax, 18f, minimum, 500f);
            int lifeMin = Math.Clamp(settings.BBBParticleLifetimeMin, 1, 3600);
            int lifeMax = Math.Clamp(settings.BBBParticleLifetimeMax, lifeMin, 3600);
            BrimstoneTomeMaskSystem.Create(new ParticleInfo(position.ToNumerics(), Vector2.Zero.ToNumerics(),
                angle, new System.Numerics.Vector2(Main.rand.NextFloat(minimum, maximum)), Color.White,
                Main.rand.Next(lifeMin, lifeMax + 1),
                anchor.X, anchor.Y, angle, radius, Projectile.direction,
                Safe(settings.BBBSpiralTurns, 2f, -20f, 20f),
                Safe(settings.BBBSpiralEasePower, 3f, .01f, 20f),
                Safe(settings.BBBSpiralRadialGrowth, .18f, -1f, 1f),
                Safe(settings.BBBSpiralRiseSpeed, 0f, -30f, 30f),
                Safe(settings.BBBParticleStretch, .25f, 0f, 10f),
                Safe(settings.BBBParticleEndScale, .5f, 0f, 3f),
                Safe(settings.BBBParticleFadeInFraction, .1f, .001f, 1f),
                Safe(settings.BBBSpiralAngularMultiplier, .6f, -10f, 10f)));
        }
    }
}
