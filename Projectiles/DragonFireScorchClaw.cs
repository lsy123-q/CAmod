using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
namespace CAmod.Projectiles;
public sealed class DragonFireScorchClaw : ModProjectile
{
 public override string Texture=>"Terraria/Images/Projectile_0";
 public override void SetDefaults(){Projectile.width=Projectile.height=2;Projectile.friendly=true;Projectile.DamageType=DamageClass.Magic;Projectile.tileCollide=false;Projectile.penetrate=-1;Projectile.timeLeft=15;Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;}
 private int revealTicks;
 private Vector2 visualCenter;
 public override void AI()
 {
  var settings=Main.player[Projectile.owner].GetModPlayer<Players.DragonFireScorchPlayer>();
  int age=(int)Projectile.localAI[0]++;
  if(age==0){if(Projectile.ai[1]>0 && !Main.dedServ && settings.DragonFireSoundEnabled)Terraria.Audio.SoundEngine.PlaySound(new Terraria.Audio.SoundStyle("CalamityMod/Sounds/Item/HellkiteSwing", 2) with { Volume=System.Math.Clamp(settings.DragonFireSoundVolume,0f,5f), Pitch=System.Math.Clamp(settings.DragonFireSoundPitch,-1f,1f) },Projectile.Center);revealTicks=System.Math.Clamp(settings.DragonFireSlashRevealTicks,1,300);visualCenter=Projectile.Center;Projectile.timeLeft=System.Math.Max(revealTicks,System.Math.Clamp(settings.DragonFireProjectileLifetime,1,300));}
  if(Projectile.ai[1]>0 && age<revealTicks){Vector2 hitCenter=Projectile.Center;Projectile.Center=visualCenter;Particles.DragonFireClawParticles.Emit(Projectile,age/(float)revealTicks,(age+1)/(float)revealTicks);Projectile.Center=hitCenter;}
  int id=(int)Projectile.ai[2];if(id>=0 && id<Main.maxNPCs && Main.npc[id].active)Projectile.Center=Main.npc[id].Center;
 }
 public override bool? CanDamage()=>Projectile.localAI[0]<=1f?null:false;
 public override bool? CanHitNPC(NPC target)=>target.whoAmI==(int)Projectile.ai[2]?null:false;
 public override bool? Colliding(Rectangle a,Rectangle b)=>true;
 public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers modifiers)=>modifiers.DisableCrit();
 public override bool PreDraw(ref Color lightColor)=>false;
}
