using System;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Players
{
    public sealed class BrimstoneFlowerAccessoryPlayer : ModPlayer
    {
        public bool Equipped;
        public float BrimstoneFlowerProcChance = .05f;
        public float BrimstoneFlowerDamageMultiplier = 2f;
        public int BrimstoneFlowerCooldownTicks = 120;
        public override void PostUpdate()
        {
            if (!Equipped || Player.dead) ScorchTargetCooldown.Clear(Player,0);
        }
        public override void ResetEffects() => Equipped = false;
        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (!Equipped || proj.owner != Player.whoAmI || target.friendly || !proj.CountsAsClass(DamageClass.Magic)) return;
            if (damageDone <= 0 || Player.whoAmI != Main.myPlayer
                || proj.type == ModContent.ProjectileType<Projectiles.BrimstoneFlower>()
                || proj.type == ModContent.ProjectileType<Projectiles.HolyScorchAsteroid>()
                || proj.type == ModContent.ProjectileType<Projectiles.GodSlayerScorchSlash>() || proj.type==ModContent.ProjectileType<Projectiles.DragonFireScorchClaw>()
                || proj.type == ModContent.ProjectileType<Projectiles.UnlimitedBonusHit>()) return;
            if (Main.rand.NextFloat() >= Math.Clamp(BrimstoneFlowerProcChance, 0f, 1f)) return;
        long procDamage = Player.GetModPlayer<GodSlayerScorchPlayer>().ProcDamage(BrimstoneFlowerDamageMultiplier,BrimstoneFlowerProcChance);
        if(!ScorchTargetCooldown.TryProc(target,Player,0,BrimstoneFlowerCooldownTicks,(int)procDamage,out int totalDamage))return;
            Projectile.NewProjectile(Player.GetSource_OnHit(target), target.Center,
                Microsoft.Xna.Framework.Vector2.Zero, ModContent.ProjectileType<Projectiles.BrimstoneFlower>(),
                totalDamage, 0f, Player.whoAmI, ai1: 1f, ai2: target.whoAmI);
        }
    }
}
