using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.ModLoader;
using CAmod.Players;
using CAmod.Particles;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Particles;
using global::CAmod.Internal.ParticleLibrary.Utilities;

namespace CAmod.Projectiles
{
    public class BloodHealOrb : ModProjectile
    {
        private float particleDistanceRemainder;

        public override void SetDefaults()
        {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.timeLeft = 1000;
            Projectile.penetrate = -1;

            Projectile.friendly = false;
            Projectile.hostile = false;

            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            // 오브 자체가 선혈색 광원을 낸다
            Lighting.AddLight(
                Projectile.Center,
                0.9f,
                0.1f,
                0.1f
            );

            Projectile.extraUpdates = 3;
            // 이동 보간 밀도를 높인다

            int ownerIndex = (int)Projectile.ai[0];
            int healPotential = (int)Projectile.ai[1];

            if (ownerIndex < 0 || ownerIndex >= Main.maxPlayers)
            {
                Projectile.Kill();
                return;
            }

            Player player = Main.player[ownerIndex];

            if (player.statLifeMax2 == player.statLife)
            {
                Projectile.Kill();
            }

            if (!player.active || player.dead)
            {
                Projectile.Kill();
                return;
            }

            healPotential = Math.Min(
                healPotential,
                player.statLifeMax2 - player.statLife
            );

            Vector2 oldPos = Projectile.Center;

            Vector2 toTarget = GetHomingOffset(Projectile, player);
            float dist = toTarget.Length();

            if (dist < 25f)
            {
                int healed = Math.Min(
                    healPotential,
                    player.statLifeMax2 - player.statLife
                );

                float healRatio =
                    (float)healed / player.statLifeMax2;

                float scale = MathHelper.Lerp(
                    0.5f,
                    1.75f,
                    healRatio
                );

                GetParticleAppearance(healed, out float burstParticleSize, out int burstDuration);

                for (int i = 0; i < 35; i++)
                {
                    Vector2 vel =
                        Main.rand.NextVector2Circular(2f, 2f) * scale;

                    BloodOrbMaskSystem.Create(
                        new ParticleInfo(
                            position: Projectile.Center.ToNumerics(),
                            velocity: vel.ToNumerics(),
                            rotation: 0f,
                            scale: new System.Numerics.Vector2(
                                burstParticleSize,
                                burstParticleSize
                            ),
                            depth: 1f,
                            color: Color.White,
                            duration: burstDuration
                        )
                    );
                }

                var bmp = player.GetModPlayer<BloodMagePlayer>();
                bmp.allowBloodHeal = true;

                player.statLife += healed;
                bmp.lastLife = player.statLife;

                int manaToStore = healed;
                bmp.manaHealBuffer += manaToStore;

                // 체력 회복량과 동일한 양만큼 마나를 회복한다
                if (healed != 0)
                {
                    CombatText.NewText(
                        player.getRect(),
                        new Color(180, 30, 30),
                        "+" + healed
                    );
                }

                Projectile.Kill();
                return;
            }

            SteerTowards(Projectile, toTarget);

            // 혈액 파티클 연출
            Vector2 nextPos =
                Projectile.Center + Projectile.velocity;

            float distMove =
                Vector2.Distance(oldPos, nextPos);

            if (distMove > 0f)
            {
                const float particleSpacing = 2.5f;

                // 이전 프레임에서 남은 거리를 이번 이동거리에 합산한다
                float previousRemainder = particleDistanceRemainder;
                float totalDistance =
                    previousRemainder + distMove;

                int stepCount =
                    (int)(totalDistance / particleSpacing);

                // 이번 프레임에서 사용하지 못한 거리를 다음 프레임으로 넘긴다
                particleDistanceRemainder =
                    totalDistance - stepCount * particleSpacing;

                if (Projectile.localAI[0] == 0f)
                {
                    Projectile.localAI[0] = 1f;
                }

                int healed = Math.Min(
                    healPotential,
                    player.statLifeMax2 - player.statLife
                );

                GetParticleAppearance(healed, out float particleSize, out int trailDuration);

                if (stepCount > 0)
                {
                    // 파티클이 실제 이동 경로를 따라 균등하게 배치되도록 한다
                    float distanceToFirst = particleSpacing - previousRemainder;

                    for (int i = 0; i < stepCount; i++)
                    {
                        float distanceFromStart =
                            distanceToFirst + i * particleSpacing;

                        if (distanceFromStart > distMove)
                            distanceFromStart = distMove;

                        float t =
                            distanceFromStart / distMove;

                        Vector2 particlePos =
                            Vector2.Lerp(oldPos, nextPos, t);

                        BloodOrbMaskSystem.Create(
                            new ParticleInfo(
                                position: particlePos.ToNumerics(),
                                velocity: Vector2.Zero.ToNumerics(),
                                rotation: 0f,
                                scale: new System.Numerics.Vector2(
                                    particleSize,
                                    particleSize
                                ),
                                depth: 1f,
                                color: Color.White,
                                duration: trailDuration
                            )
                        );
                    }
                }
            }
        }

        // Both trail and arrival particles use the original trail's size and lifetime.
        private static void GetParticleAppearance(int healed, out float size, out int duration)
        {
            size = Math.Min(0.15f + MathF.Sqrt(Math.Max(0, healed)) * 0.14f, 1.75f) * 8f;
            duration = (int)(45f * (1f + MathHelper.Clamp(healed / 1000f, 0f, 1.5f)));
            duration = (duration * 3 + 1) / 2; // 기존 수명의 1.5배, 반 틱은 올림.
        }
        internal static Vector2 GetHomingOffset(Projectile projectile, Player player)
        {
            Vector2 target = player.position + new Vector2(
                Main.rand.NextFloat(player.width), Main.rand.NextFloat(player.height));
            return target - projectile.Center;
        }

        internal static void SteerTowards(Projectile projectile, Vector2 offset)
        {
            const float acceleration = 1.02f;
            const float damping = 0.92f;
            const float maxSpeed = 14f;

            if (offset.LengthSquared() == 0f) return;

            projectile.velocity = projectile.velocity * damping + Vector2.Normalize(offset) * acceleration;
            if (projectile.velocity.LengthSquared() > maxSpeed * maxSpeed)
                projectile.velocity = Vector2.Normalize(projectile.velocity) * maxSpeed;
        }

    }
}