using System;
using System.Reflection;
using CalamityMod;
using CalamityMod.Items.Armor.Demonshade;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader;
using Terraria.Localization;

namespace CAmod.Players
{
    public class BossFightTimerPlayer : ModPlayer
    {
        private bool inBossFight = false;
        private int fightTimer = 0;
        private long pyromancerDamage;
        private long unlimitedDamage, adrenalineDamage;
        private long brimstoneFlowerDamage, holyExplosionDamage, godSlayerSlashDamage, dragonFireDamage;
        private int adrenalineHitTarget = -1, adrenalineHitDamage;
        private static readonly float TrueMeleeFactor = (float)typeof(CalamityMod.Balancing.BalancingConstants)
            .GetField("TrueMeleeRipperReductionFactor", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        private void PrepareAdrenaline(NPC target, bool trueMelee)
        {
            adrenalineHitTarget = -1; adrenalineHitDamage = 0;
            var cal = Player.Calamity();
            if (!inBossFight || Player.whoAmI != Main.myPlayer || !cal.adrenalineModeActive || cal.draedonsHeart) return;
            float total = 1f;
            CalamityUtils.ApplyRippersToDamage(cal, trueMelee, ref total);
            if (cal.enraged) total += DemonshadeHelm.MultDamageBoost;
            if (cal.witheredDebuff && cal.witheringWeaponEnchant) total += .6f;
            float bonus = cal.GetAdrenalineDamage() * (trueMelee ? TrueMeleeFactor : 1f);
            if (total > 0f) global::CAmod.Systems.UnlimitedSystem.PrepareAdrenalineHit(Player.whoAmI, target.whoAmI, Math.Clamp(bonus / total, 0f, 1f));
        }
        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers) => PrepareAdrenaline(target, item.IsTrueMelee());
        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers) => PrepareAdrenaline(target, proj.IsTrueMelee());
        internal void StoreAdrenalineDamage(int target, int damage) { adrenalineHitTarget = target; adrenalineHitDamage = damage; }
        private void RecordAdrenaline(NPC target, int damageDone)
        {
            if (inBossFight && Player.whoAmI == Main.myPlayer && target.whoAmI == adrenalineHitTarget)
                adrenalineDamage += Math.Max(0, Math.Min(damageDone, adrenalineHitDamage));
            adrenalineHitTarget = -1; adrenalineHitDamage = 0;
        }
        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => RecordAdrenaline(target, damageDone);
        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            RecordAdrenaline(target, damageDone);
            if (!inBossFight || Player.whoAmI != Main.myPlayer || proj.owner != Player.whoAmI || damageDone <= 0) return;
            if (proj.type == ModContent.ProjectileType<Projectiles.HolyScorchAsteroid>()) holyExplosionDamage += damageDone;
            else if (proj.type == ModContent.ProjectileType<Projectiles.GodSlayerScorchSlash>()) godSlayerSlashDamage += damageDone;
            else if (proj.type == ModContent.ProjectileType<Projectiles.DragonFireScorchClaw>()) dragonFireDamage += damageDone;
        }

        public void RecordUnlimitedDamage(int damage)
        {
            if (inBossFight && Player.whoAmI == Main.myPlayer && damage > 0) unlimitedDamage += damage;
        }

        public void RecordPyromancerDamage(int damage)
        {
            if (inBossFight && Player.whoAmI == Main.myPlayer && damage > 0)
                pyromancerDamage += damage;
        }

        public void RecordBrimstoneFlowerDamage(int damage)
        {
            if (inBossFight && Player.whoAmI == Main.myPlayer && damage > 0)
                brimstoneFlowerDamage += damage;
        }



        private int lastBossCount = 0;

        public override void PostUpdate()
        {
            // Each client displays and measures its own player's brand damage once.
            if (Main.dedServ || Player.whoAmI != Main.myPlayer)
                return;

            // 보스가 살아있는지 검사한다
            int bossCount = 0;

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (!n.active) continue;
                if (!n.boss) continue;
                if (n.friendly) continue;
                if (n.life <= 0) continue;

                bossCount++;
            }

            if (!inBossFight)
            {
                // 보스가 새로 등장하면 전투 시작이다
                if (bossCount > 0)
                {
                    inBossFight = true;
                    fightTimer = 0;
                    pyromancerDamage = 0;
                    brimstoneFlowerDamage = holyExplosionDamage = godSlayerSlashDamage = dragonFireDamage = 0;
                    unlimitedDamage = 0; adrenalineDamage = 0; adrenalineHitTarget = -1; adrenalineHitDamage = 0;
                    lastBossCount = bossCount;
                }
            }
            else
            {
                // 전투 중이면 시간을 센다
                fightTimer++;

                // 보스가 전부 사라지면 전투 종료다
                if (bossCount <= 0)
                {
                    inBossFight = false;

                    // mm:ss로 포맷한다
                    int totalSeconds = fightTimer / 60;
                    int minutes = totalSeconds / 60;
                    int seconds = totalSeconds % 60;

                    string timeText = $"{minutes:00}:{seconds:00}";

                    if (Main.netMode != 2) // 서버에서는 로컬 채팅 출력 안 한다
                    {
                        Main.NewText(Terraria.Localization.Language.GetTextValue("Mods.CAmod.UI.BossSummary", timeText, pyromancerDamage, unlimitedDamage, adrenalineDamage, brimstoneFlowerDamage, holyExplosionDamage, godSlayerSlashDamage, dragonFireDamage), 255, 200, 80); // 교전시간을 출력한다
                    }

                    fightTimer = 0;
                    pyromancerDamage = 0;
                    brimstoneFlowerDamage = holyExplosionDamage = godSlayerSlashDamage = dragonFireDamage = 0;
                    unlimitedDamage = 0; adrenalineDamage = 0; adrenalineHitTarget = -1; adrenalineHitDamage = 0;
                    lastBossCount = 0;
                }
                else
                {
                    lastBossCount = bossCount;
                }
            }
        }
    }
}
