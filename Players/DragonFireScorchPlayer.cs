using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
namespace CAmod.Players;
public sealed class DragonFireScorchPlayer : ModPlayer
{
 public float DragonFireProcChance=.035f;
 public float DragonFireDamageMultiplier=1f;
 public float DragonFireLengthMultiplier=1.5f;
 public float DragonFireMinLength=160f;
 public float DragonFireMaxLength=424.26407f;
 public float DragonFireBurstReferenceLength=200f;
 public float DragonFireLengthVariance=.25f;
 public float DragonFireCenterRange=.5f;
 public float DragonFireLineSpacing=1f;
 public float DragonFireLineSize=12f;
 public float DragonFireTaperStart=0f;
 public float DragonFireTipScale=0f;
 public float DragonFireTaperPower=2f;
 public int DragonFireLineLifetime=20;
 public int DragonFireBurstCount=60;
 public float DragonFireBurstSpeedMin=.5f,DragonFireBurstSpeedMax=1f;
 public float DragonFireBurstSize=4f;
 public int DragonFireBurstLifetime=60;
 public float DragonFireBurstCenterScale=2f;
 public float DragonFireBurstTipScale=0f;
 public float DragonFireBurstTaperPower=1f;
 public float DragonFireShrinkPower=1f,DragonFireLineFadePower=1f,DragonFireBurstFadePower=1f,DragonFireDamping=.9f;
 public Color DragonFireMaskColor=new Color(128,128,128);
 public Color DragonFireEdgeColor=new Color(128,56,0);
 public float DragonFireSideLengthScale=.78f;
 public float DragonFireClawSpacing=22f;
 public float DragonFireClawCurvature=20f;
 public float DragonFireCurvaturePower=2f;
 public int DragonFireClawCount=3;
 public float DragonFireParticleOpacity=1f;
 public int DragonFireProjectileLifetime=1;
 public int DragonFireSlashRevealTicks=15;
 public bool DragonFireSoundEnabled=true;
 public float DragonFireSoundVolume=1f;
 public float DragonFireSoundPitch=-.5f;
 public int DragonFireCooldownTicks=12;
 public override void PostUpdate(){if(Player.dead || (Player.GetModPlayer<SpellScorchPlayer>().Flames & SpellScorchFlames.Dragonfire)==0)ScorchTargetCooldown.Clear(Player,2);}
 public override void OnHitNPCWithProj(Projectile proj,NPC target,NPC.HitInfo hit,int damageDone)
 {
  if((Player.GetModPlayer<SpellScorchPlayer>().Flames & SpellScorchFlames.Dragonfire)==0 || Player.whoAmI!=Main.myPlayer || proj.owner!=Player.whoAmI || damageDone<=0 || target.friendly || !proj.CountsAsClass(DamageClass.Magic))return;
  if(proj.ModProjectile is Projectiles.DragonFireScorchClaw or Projectiles.GodSlayerScorchSlash or Projectiles.HolyScorchAsteroid or Projectiles.BrimstoneFlower or Projectiles.UnlimitedBonusHit)return;
  if(Main.rand.NextFloat()>=System.Math.Clamp(DragonFireProcChance,0,1))return;
  float length=System.Math.Clamp(target.Size.Length()*System.Math.Max(0f,DragonFireLengthMultiplier),System.Math.Max(1f,DragonFireMinLength),System.Math.Max(System.Math.Max(1f,DragonFireMinLength),DragonFireMaxLength));
  int damage=Player.GetModPlayer<GodSlayerScorchPlayer>().ProcDamage(DragonFireDamageMultiplier,DragonFireProcChance);
  if(!ScorchTargetCooldown.TryProc(target,Player,2,DragonFireCooldownTicks,damage,out int totalDamage))return;
  damage=totalDamage;
  float angle=Main.rand.NextFloat(MathHelper.TwoPi);
  for(int strike=0;strike<3;strike++){
   int index=Projectile.NewProjectile(Player.GetSource_OnHit(target),target.Center,Vector2.Zero,ModContent.ProjectileType<Projectiles.DragonFireScorchClaw>(),damage,0,Player.whoAmI,angle,length,target.whoAmI);
   if(index>=0 && index<Main.maxProjectiles){Main.projectile[index].ai[1]=strike==0?length:-length;Main.projectile[index].netUpdate=true;}
  }
 }
}
