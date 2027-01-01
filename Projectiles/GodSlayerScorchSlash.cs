using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
namespace CAmod.Projectiles;
public sealed class GodSlayerScorchSlash : ModProjectile
{
 public override string Texture=>"Terraria/Images/Projectile_0";
 public override void SetDefaults(){Projectile.width=Projectile.height=2;Projectile.friendly=true;Projectile.DamageType=DamageClass.Magic;Projectile.tileCollide=false;Projectile.penetrate=-1;Projectile.timeLeft=1;Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;}
 public override void AI(){if(Projectile.localAI[0]++==0) {
  Particles.GodSlayerSlashParticles.Emit(Projectile);
  var s=Main.player[Projectile.owner].GetModPlayer<Players.GodSlayerScorchPlayer>();
  if(!Main.dedServ && s.GodSlayerSoundEnabled) Terraria.Audio.SoundEngine.PlaySound(new Terraria.Audio.SoundStyle("CalamityMod/Sounds/Custom/DoGLaserWallLightAttack") { Volume=Math.Clamp(s.GodSlayerSoundVolume,0,5),Pitch=Math.Clamp(s.GodSlayerSoundPitch,-1,1),PitchVariance=Math.Clamp(s.GodSlayerSoundPitchVariance,0,1),MaxInstances=Math.Clamp(s.GodSlayerSoundMaxInstances,0,100) },Projectile.Center);
 }}
 public override bool PreDraw(ref Color lightColor)=>false;
 public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers modifiers){modifiers.DefenseEffectiveness*=0f;modifiers.DisableCrit();}
 public override bool? Colliding(Rectangle projHitbox,Rectangle targetHitbox){float point=0;float length=Math.Max(1f,Projectile.ai[1]);Vector2 d=Projectile.ai[0].ToRotationVector2()*length*.5f;return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(),targetHitbox.Size(),Projectile.Center-d,Projectile.Center+d,8f,ref point);}
}
