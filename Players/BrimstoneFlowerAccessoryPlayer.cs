using System;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Players
{
    public sealed class BrimstoneFlowerAccessoryPlayer : ModPlayer
    {
        public bool Equipped;
        public int CooldownTicks;
        public override void ResetEffects() => Equipped = false;
        public override void PostUpdate()
        {
            if (CooldownTicks > 0) CooldownTicks--;
        }
        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (!Equipped || !proj.CountsAsClass(DamageClass.Magic)) return;
            target.AddBuff(ModContent.BuffType<CalamityMod.Buffs.DamageOverTime.BrimstoneFlames>(), 300);
            if (!hit.Crit || CooldownTicks > 0 || Player.whoAmI != Main.myPlayer
                || proj.type == ModContent.ProjectileType<Projectiles.BrimstoneFlower>()) return;
            CooldownTicks = 300;
            int damage = (int)Math.Clamp(target.lifeMax * .005, 500, 1000);
            Projectile.NewProjectile(Player.GetSource_OnHit(target), target.Center,
                Microsoft.Xna.Framework.Vector2.Zero, ModContent.ProjectileType<Projectiles.BrimstoneFlower>(),
                damage, 0f, Player.whoAmI, ai1: 1f);
        }
    }
}
