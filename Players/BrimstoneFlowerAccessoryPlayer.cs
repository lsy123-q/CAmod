using System;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Players
{
    public sealed class BrimstoneFlowerAccessoryPlayer : ModPlayer
    {
        public bool Equipped;
        public int CooldownTicks;
        public long AccumulatedDamage;
        public override void ResetEffects() => Equipped = false;
        public override void PostUpdate()
        {
            if (CooldownTicks > 0) CooldownTicks--;
            if (!Equipped || Player.dead) AccumulatedDamage = 0;
        }
        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (!Equipped || !proj.CountsAsClass(DamageClass.Magic)) return;
            target.AddBuff(ModContent.BuffType<CalamityMod.Buffs.DamageOverTime.BrimstoneFlames>(), 300);
            if (damageDone <= 0 || Player.whoAmI != Main.myPlayer
                || proj.type == ModContent.ProjectileType<Projectiles.BrimstoneFlower>()) return;
            // Store at most one bloom, discarding damage beyond the threshold.
            AccumulatedDamage = Math.Min(10000L, Math.Clamp(AccumulatedDamage, 0L, 10000L) + damageDone);
            if (CooldownTicks > 0 || AccumulatedDamage < 10000) return;
            AccumulatedDamage -= 10000;
            CooldownTicks = 120;
            Projectile.NewProjectile(Player.GetSource_OnHit(target), target.Center,
                Microsoft.Xna.Framework.Vector2.Zero, ModContent.ProjectileType<Projectiles.BrimstoneFlower>(),
                1000, 0f, Player.whoAmI, ai1: 1f);
        }
    }
}
