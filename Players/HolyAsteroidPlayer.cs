using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
namespace CAmod.Players;
public sealed class HolyAsteroidPlayer : ModPlayer
{
 public bool Equipped;
 public float HolyAsteroidProcChance = .02f;
 public float HolyAsteroidDamageMultiplier = 5f;
 public float HolyAsteroidSmallDamageMultiplier = 1f;
 public int HolyAsteroidSmallCount = 2;
 public float HolyAsteroidLargeScale = 1f;
 public float HolyAsteroidSmallScale = .3f;
 public float HolyAsteroidRadius = 60f;
 public float HolyAsteroidRotation = 0f;
 public int HolyAsteroidParticleCount = 160;
 public float HolyAsteroidParticleSize = 6f;
 public int HolyAsteroidParticleLifetime = 45;
 public float HolyAsteroidParticleOpacity = 1f;
 public float HolyAsteroidParticleShrinkPower = 1f;
 public float HolyAsteroidParticleFadePower = 1f;
 public float HolyAsteroidParticleDamping = .94f;
 public float HolyAsteroidParticleStretch = 1f;
 public float HolyAsteroidParticleStretchMax = 3f;
 public int HolyAsteroidSmallParticleCount = 60;
 public float HolyAsteroidSmallParticleSize = 8f;
 public int HolyAsteroidSmallParticleLifetime = 45;
 public float HolyAsteroidSmallParticleOpacity = 1f;
 public float HolyAsteroidSmallParticleShrinkPower = 1f;
 public float HolyAsteroidSmallParticleFadePower = 2f;
 public float HolyAsteroidSmallParticleDamping = .94f;
 public float HolyAsteroidSmallParticleStretch = 1f;
 public float HolyAsteroidSmallParticleStretchMax = 3f;
 public float HolyAsteroidSmallRadius = 80f;
 public float HolyAsteroidSmallRotation = 0f;
 public int HolyAsteroidRandomCount = 80;
 public float HolyAsteroidRandomSpeedMin = 2f;
 public float HolyAsteroidRandomSpeedMax = 6f;
 public float HolyAsteroidRandomSizeMin = 3f;
 public float HolyAsteroidRandomSizeMax = 8f;
 public int HolyAsteroidRandomLifetime = 60;
 public float HolyAsteroidRandomOpacity = 1f;
 public float HolyAsteroidRandomShrinkPower = 1f;
 public float HolyAsteroidRandomFadePower = 1f;
 public float HolyAsteroidRandomDamping = .94f;
 public float HolyAsteroidRandomStretch = 2f;
 public float HolyAsteroidRandomStretchMax = 3f;
 public int HolyAsteroidCooldownTicks = 120;
        public override void PostUpdate()
        {
            if (!Equipped || Player.dead) ScorchTargetCooldown.Clear(Player,1);
        }
        public override void ResetEffects() => Equipped=false;
 public override void OnHitNPCWithProj(Projectile proj,NPC target,NPC.HitInfo hit,int damageDone)
 {
  if(!Equipped || Player.whoAmI!=Main.myPlayer || proj.owner!=Player.whoAmI || damageDone<=0 || target.friendly || !proj.CountsAsClass(DamageClass.Magic)
   || proj.type==ModContent.ProjectileType<Projectiles.HolyScorchAsteroid>() || proj.type==ModContent.ProjectileType<Projectiles.BrimstoneFlower>() || proj.type==ModContent.ProjectileType<Projectiles.GodSlayerScorchSlash>() || proj.type==ModContent.ProjectileType<Projectiles.DragonFireScorchClaw>() || proj.type==ModContent.ProjectileType<Projectiles.UnlimitedBonusHit>()) return;
  if(Main.rand.NextFloat()>=Math.Clamp(HolyAsteroidProcChance,0f,1f)) return;
        long procDamage = Player.GetModPlayer<GodSlayerScorchPlayer>().ProcDamage(HolyAsteroidDamageMultiplier,HolyAsteroidProcChance);
        if(!ScorchTargetCooldown.TryProc(target,Player,1,HolyAsteroidCooldownTicks,(int)procDamage,out int totalDamage))return;
  Projectile.NewProjectile(Player.GetSource_OnHit(target),target.Center,Vector2.Zero,ModContent.ProjectileType<Projectiles.HolyScorchAsteroid>(),totalDamage,0,Player.whoAmI,target.whoAmI,HolyAsteroidLargeScale);
 }
}
