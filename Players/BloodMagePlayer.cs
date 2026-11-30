using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using CAmod.Projectiles;
using CAmod.Particles;
using ParticleLibrary.Core.V3.Particles;
using ParticleLibrary.Utilities;
using System;
using System;
using Terraria.Audio;

namespace CAmod.Players
{
    public class BloodMagePlayer : ModPlayer
    {
        // 마스크 내부 레이어 색. 런타임에 변경하면 즉시 반영된다.
        public Color BloodOrbLayerColor = new Color(172, 43, 76);
        public float BloodOrbLayerSpeed = 25f; // 레이어 이동속도(px/초). 0이면 정지, 음수면 반대 방향.

        public double manaHealBuffer; // 마나 회복 버퍼
        public double manaHealPartial; // 소수점 누적
        private const double ManaDecay = 0.0083333333333; // Chalice 동일값

        public double lifeHealBuffer; // 체력 회복 총량을 저장한다
        public double lifeHealPartial; // 소수점 누적용 변수다
        private const double LifeHealDecay = 0.0166666666666; // 초당 50% 지수감쇠

        private float vampAccelFrozen = 1f; // 쿨 시작 시점의 가속값을 저장한다
        public float vampCooldownMax; // UI용 최대 쿨타임을 저장한다
        public bool bloodMageEquipped;
        public int def;
        public float cachedRegenPerSecond;
        // 장신구로 재생을 0으로 만들기 전에 기존 초당 재생량을 캐싱한다
        public bool allowBloodHeal;
        public float vampCooldown;
        public bool wasBloodMageEquipped;
        public int lastLife;
        internal int NaturalRegenThisTick;

        SoundStyle[] sounds =
        {
            SoundID.NPCHit9,
            SoundID.NPCDeath22,  // Drippler 사망음이다
            SoundID.NPCDeath11   // Creeper 사망음이다
        };

        public override void ResetEffects()
        {
            NaturalRegenThisTick = 0;
            wasBloodMageEquipped = bloodMageEquipped;
            bloodMageEquipped = false;
            allowBloodHeal = false;
            // 기본적으로 모든 치유를 차단한다
        }

        public override void OnEnterWorld()
        {
            lastLife = Player.statLifeMax2;
        }

        public override void OnRespawn()
        {
            lastLife = Player.statLifeMax2;
            // 부활 시 기준 체력을 최대 체력으로 재설정한다
        }

        public override void PostUpdateEquips()
        {
            if (!bloodMageEquipped)
                return;
        }

        public override void PostUpdate()
        {
            if (Player.creativeGodMode)
            {
                lastLife = Player.statLifeMax2;
            }

            if (bloodMageEquipped == true)
            {
                float regenPerSecond = Player.lifeRegen / 2f;
                var cal = Player.GetModPlayer<global::CalamityMod.CalPlayer.CalamityPlayer>();
                if (!cal.noLifeRegen)
                {
                    if (cal.bloodfinBoost)
                        regenPerSecond += 60f / Math.Max(1, global::CalamityMod.Items.Fishing.BrimstoneCragCatches.Bloodfin.FramesForExtraRegen);
                    if (cal.pinkCandle)
                        regenPerSecond += (float)(Player.statLifeMax2 * global::CalamityMod.Items.Placeables.Furniture.VigorousCandle.PercentHealthPerSecond);
                }

                cachedRegenPerSecond = (regenPerSecond > -2.5f)
                    ? regenPerSecond
                    : -2.5f;
            }

            if (bloodMageEquipped && !wasBloodMageEquipped)
            {
                lastLife = Player.statLife;
                // 장신구 착용 시점의 체력을 기준으로 저장한다
            }

            if (!bloodMageEquipped && wasBloodMageEquipped && vampCooldown > 0f)
            {
                // 쿨타임 도중 장신구를 해제하면 즉사한다
                return;
            }

            int missing = Player.statLifeMax2 - Player.statLife;

            float missingRatio = MathHelper.Clamp(
                missing / (float)Player.statLifeMax2,
                0f,
                1f
            );
            // 현재 잃은 체력 비율이다

            float accel = MathHelper.Lerp(1f, 2.0f, missingRatio);

            if (vampCooldown > 0f && bloodMageEquipped)
            {
                vampCooldown -= accel * (2.5f + cachedRegenPerSecond);
            }

            if (vampCooldown <= 0f && bloodMageEquipped)
            {
                vampCooldown = 0f;
            }

            if ((bloodMageEquipped || vampCooldown > 0f) && !allowBloodHeal && !Player.creativeGodMode)
            {
                int restored = Math.Max(0, Player.statLife - lastLife);
                if (restored > 0)
                {
                    Player.statLife = lastLife;
                    // Regen still contributes to the accessory's cooldown instead of HP.
                    // Only the rejected gain beyond actual native regen receives combat text.
                    int rejectedExternalHealing = Math.Max(0, restored - NaturalRegenThisTick);
                    if (rejectedExternalHealing > 0)
                    {
                        CombatText.NewText(Player.getRect(), new Color(180, 30, 30),
                            "-" + rejectedExternalHealing);
                    }
                }
                if (Player.statLife < lastLife)
                    lastLife = Player.statLife;
            }
            if (bloodMageEquipped)
            {
                int missing2 = Player.statLifeMax2 - Player.statLife;

                float missingRatio2 = MathHelper.Clamp(
                    missing2 / (float)Player.statLifeMax2,
                    0f,
                    1f
                );
                // 잃은 체력 비율이다 (0~1)

                float bonus = MathHelper.Lerp(0f, 0.10f, missingRatio2);
                // 최대 10%까지 증가한다

                float bonus2 = MathHelper.Lerp(0f, 0.20f, missingRatio2);

                Player.GetCritChance(DamageClass.Magic) += bonus * 100f;
                Player.GetDamage(DamageClass.Magic) += bonus2;
                // 마법 피해를 잃은 체력 비례로 증가시킨다
            }

            if (Player.creativeGodMode)
            {
                lastLife = Player.statLifeMax2;
            }

            // 마나 지수 회복
            if (manaHealBuffer > 0)
            {
                double amountThisFrame = manaHealBuffer * ManaDecay;
                manaHealPartial += amountThisFrame;

                int manaToGain = (int)manaHealPartial;

                if (manaToGain > 0)
                {
                    int applied = manaToGain;

                    Player.statMana += applied;
                    manaHealPartial -= applied;
                    manaHealBuffer -= applied;

                    if (manaHealBuffer < 0)
                        manaHealBuffer = 0;
                }
            }

            if (lifeHealBuffer > 0 && Player.statLife >= Player.statLifeMax2)
            {
                int wasted = (int)lifeHealBuffer;
                // 남은 회복량을 정수 기준으로 계산한다

                lifeHealBuffer = 0;
                lifeHealPartial = 0;

                // 회복 1당 60프레임 쿨을 단축한다
                vampCooldown -= wasted * 60f;

                if (vampCooldown < 0f)
                    vampCooldown = 0f;
            }

            // 체력 지수 회복은 별도 처리해야 한다
            if (lifeHealBuffer > 0 && !Player.dead)
            {
                int space2 = Player.statLifeMax2 - Player.statLife;

                if (space2 > 0)
                {
                    double amountThisFrame = lifeHealBuffer * LifeHealDecay;
                    lifeHealPartial += amountThisFrame;

                    int lifeToGain = (int)lifeHealPartial;

                    if (lifeToGain > 0)
                    {
                        int applied = Math.Min(lifeToGain, space2);

                        Player.statLife += applied;
                        lifeHealPartial -= applied;
                        lifeHealBuffer -= applied;

                        lastLife = Player.statLife;

                        if (lifeHealBuffer < 0)
                            lifeHealBuffer = 0;
                    }
                }
            }
        }

        public override void UpdateLifeRegen()
        {
            if (!bloodMageEquipped)
                return;
        }

        public override void OnHitNPC(
            NPC target,
            NPC.HitInfo hit,
            int damageDone)
        {
            if (!bloodMageEquipped ||
                target.friendly ||
                damageDone <= 0)
                return;

            if (cachedRegenPerSecond <= -2.5f)
            {
                return;
            }

            if (Player.statLife + lifeHealBuffer >= Player.statLifeMax2)
            {
                return;
            }

            if (hit.DamageType != DamageClass.Magic)
            {
                return;
            }

            if (vampCooldown > 0)
                return;

            // 이미 쿨타임이면 흡혈 자체를 허용하지 않는다
            float lostLifeValue = 10f;

            float healPotential =
                (float)damageDone / lostLifeValue;

            if ((int)healPotential <= 0)
                return;

            int missingLife =
                Player.statLifeMax2 - Player.statLife;

            if (missingLife <= 0)
                return;

            // 실질적으로 회복 가능한 양만 사용한다
            float effectiveHeal =
                Math.Min(healPotential, missingLife);

            // 여기서 실질 회복량 기준으로 쿨타임 확정
            float cooldown = (float)effectiveHeal * 60;

            vampCooldown = cooldown;
            vampCooldownMax = cooldown;

            float missing =
                Player.statLifeMax2 - Player.statLife;

            float missingRatio = MathHelper.Clamp(
                (float)missing / Player.statLifeMax2,
                0f,
                1f
            );

            // 구체가 날아가기 전에 이미 쿨타임이 예약된다

            // 실제 회복량이 최대 체력의 몇 %인지다
            float healRatio = MathHelper.Clamp(
                (float)effectiveHeal / Player.statLifeMax2,
                0f,
                1f
            );

            float scale =
                MathHelper.Lerp(0.5f, 1.75f, healRatio);
            // 회복량이 클수록 더 크게 튄다

            Vector2 origin = new Vector2(
                Main.rand.NextFloat(
                    target.position.X,
                    target.position.X + target.width
                ),
                Main.rand.NextFloat(
                    target.position.Y,
                    target.position.Y + target.height
                )
            );
            float boomscale = MathHelper.Clamp(effectiveHeal, 0.5f, 10f);
            for (int i = 0; i < 15; i++)
            {
                Vector2 vel =
                    Main.rand.NextVector2Circular(1f, 1f) * scale;

                BloodOrbMaskSystem.Create(
                    new ParticleInfo(
                        position: origin.ToNumerics(),
                        velocity: vel.ToNumerics(),
                        rotation: 0f,
                        scale: new System.Numerics.Vector2(
                            boomscale,
                            boomscale
                        ),
                        depth: 1f,
                        color: Color.White,
                        duration: 68
                    )
                );
            }

            SoundStyle style =
                sounds[Main.rand.Next(sounds.Length)];

            style.Volume = 1f;

            SoundEngine.PlaySound(style, origin);

            Projectile.NewProjectile(
                Player.GetSource_OnHit(target),
                origin,
                Vector2.Zero,
                ModContent.ProjectileType<BloodHealOrb>(),
                0,
                0f,
                Player.whoAmI,
                Player.whoAmI,
                healPotential
            );
            // 적 위치에서 흡혈 구체를 생성한다
        }

        private int CalculateVampCooldown(int healPotential)
        {
            float at = 1f;
            float regen = cachedRegenPerSecond;

            float framesPerHeal =
                60f / (5f + regen * at);

            int cooldown =
                (int)(healPotential * framesPerHeal);

            if (cooldown < 1)
                cooldown = 1;

            return cooldown;
        }
        // 예상 회복량 기준으로 쿨타임을 산출한다
    }
}