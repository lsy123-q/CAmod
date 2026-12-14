using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.UI.ResourceSets;
using Terraria.ModLoader;
using CAmod.Buffs;
namespace CAmod.Players
{
    public class BloodGodHeartPlayer : ModPlayer
    {
        public bool bloodHeartEquipped;
        public int bloodHeartCooldown;
        public int reviveInvulnTimer;

        private const int DeathPreventionDuration = 180;
        public bool regen;
        public override void ResetEffects()
        {
            bloodHeartEquipped = false;
            regen = false;
        }
        private bool CooldownRecovery => regen || (bloodHeartEquipped && bloodHeartCooldown > 0);

        public override void PostUpdateEquips()
        {
            if (CooldownRecovery) Player.crimsonRegen = true;
        }

        public override void UpdateLifeRegen()
        {
            if (CooldownRecovery) Player.lifeRegen += 4; // +2 HP/sec.
        }

        public override void PreUpdate()
        {
            if (reviveInvulnTimer > 0) ClearChaliceBuffer();
        }

        public override void PostUpdate()
        {
            if (reviveInvulnTimer > 0) ClearChaliceBuffer();
            if (bloodHeartCooldown > 0) bloodHeartCooldown--;
            if (reviveInvulnTimer > 0) reviveInvulnTimer--;
        }

        public override bool PreKill(double damage, int hitDirection, bool pvp,
            ref bool playSound, ref bool genGore, ref PlayerDeathReason damageSource)
            => !TryPreventDeath(ref playSound, ref genGore);

        internal bool TryPreventDeath(ref bool playSound, ref bool genGore)
        {
            if (reviveInvulnTimer > 0)
            {
                ClearChaliceBuffer();
                Player.statLife = Math.Max(1, Player.statLife);
                playSound = genGore = false;
                return true;
            }
            if (!bloodHeartEquipped || bloodHeartCooldown > 0) return false;

            TriggerRevive();
            playSound = genGore = false;
            return true;
        }

        public override void OnRespawn()
        {
            bloodHeartCooldown = 0;
            reviveInvulnTimer = 0;
        }

        // ─────────────────────────────
        // 부활 공통 처리
        // ─────────────────────────────
        private void TriggerRevive()
        {
            bloodHeartCooldown = 3600;
            Player.AddBuff(ModContent.BuffType<BloodflareSoul>(), 60 * 60);
            Player.statLife = 10;
            if (Player.statLife < 1)
                Player.statLife = 1;

            Player.HealEffect(10);
            
            // 혈마법사 연동
            var blood = Player.GetModPlayer<BloodMagePlayer>();
            if (blood.bloodMageEquipped)
            {
                blood.allowBloodHeal = true;
                blood.lastLife = 10;
            }

            SpawnSouls();

            SoundEngine.PlaySound(
                new SoundStyle("CAmod/Players/BloodflareRangerActivation"),
                Player.Center
            );

            reviveInvulnTimer = DeathPreventionDuration;
            ClearChaliceBuffer();
        }

        // ─────────────────────────────
        // 성배 버퍼 완전 초기화
        // ─────────────────────────────
        private void ClearChaliceBuffer()
        {
            var calPlayer = Player.GetModPlayer<global::CalamityMod.CalPlayer.CalamityPlayer>();
            calPlayer.chaliceBleedoutBuffer = 0D;
            calPlayer.chaliceBleedoutToApplyOnHurt = 0;
            calPlayer.chaliceDamagePointPartialProgress = 0D;
        }

        // ─────────────────────────────
        // 영혼 소환
        // ─────────────────────────────
        public void SpawnSouls()
        {
            if (Player.whoAmI != Main.myPlayer)
                return;

            var source = Player.GetSource_Misc("BloodGodHeart");

            int baseDamage = 500;
            int damage = (int)Player.GetTotalDamage(DamageClass.Magic).ApplyTo(baseDamage);

            for (int i = 0; i < 16; i++)
            {
                float ai1 = Main.rand.NextFloat() + 0.5f;

                Vector2 circleVel =
                    (MathHelper.TwoPi * i / 16f).ToRotationVector2()
                    * Main.rand.NextFloat(5f, 8f);

                Projectile.NewProjectile(
                    source,
                    Player.Center,
                    circleVel,
                    ModContent.ProjectileType<Projectiles.BloodflareSoul>(),
                    damage,
                    0f,
                    Player.whoAmI,
                    0f,
                    ai1
                );
            }
        }
    }
}
