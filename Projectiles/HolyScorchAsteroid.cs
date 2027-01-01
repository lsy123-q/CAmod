using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
namespace CAmod.Projectiles;
public sealed class HolyScorchAsteroid : ModProjectile
{
 public override string Texture=>"Terraria/Images/Projectile_0";
 public override void SetDefaults() { Projectile.width=Projectile.height=40; Projectile.friendly=true; Projectile.DamageType=DamageClass.Magic; Projectile.tileCollide=false; Projectile.ignoreWater=true; Projectile.penetrate=-1; Projectile.usesLocalNPCImmunity=true; Projectile.localNPCHitCooldown=-1; }
 public override void OnSpawn(IEntitySource source) {
  var s=Main.player[Projectile.owner].GetModPlayer<Players.HolyAsteroidPlayer>();
  Projectile.timeLeft=1;
  Projectile.velocity=Vector2.Zero;
  Projectile.scale=Math.Clamp(Projectile.ai[1],.05f,5f);
  Vector2 center=Projectile.Center;Projectile.width=Projectile.height=Math.Max(2,(int)MathF.Ceiling(2*Math.Clamp(s.HolyAsteroidRadius,1,2000)*Projectile.scale));Projectile.Center=center;
 }
 public override bool PreDraw(ref Color lightColor)=>false;
 public override void AI() {
  if(Projectile.localAI[0]++==0) {
   Particles.PrometheusMaskSystem.EmitHolyAsteroidExplosion(Projectile);
   var settings=Main.player[Projectile.owner].GetModPlayer<Players.HolyAsteroidPlayer>();
   float largeScale=Projectile.scale;
   for(int i=0;i<Math.Clamp(settings.HolyAsteroidSmallCount,0,20);i++) {
    Projectile.ai[2]=1f;Projectile.scale=Math.Clamp(settings.HolyAsteroidSmallScale,.05f,5f);
    Particles.PrometheusMaskSystem.EmitHolyAsteroidExplosion(Projectile);
   }
   Projectile.ai[2]=0f;Projectile.scale=largeScale;
   if(Projectile.ai[2]==0f) {
    var flower=Main.player[Projectile.owner].GetModPlayer<Players.BrimstoneFlowerPlayer>();
    global::CAmod.Systems.BrimstoneFlowerSoundSystem.Schedule(Projectile.Center,flower.iiSoundDelayFrames,flower.iiSoundVolume);
    Particles.PrometheusMaskSystem.EmitHolyRandom(Projectile);
   }
  }
 }
 public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers modifiers)=>modifiers.DisableCrit();

}
