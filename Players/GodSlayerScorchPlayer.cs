using CalamityMod;
using CalamityMod.Items.Armor.Demonshade;
using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
namespace CAmod.Players;
public sealed class GodSlayerScorchPlayer : ModPlayer
{
 public float GodSlayerProcChance=.1f;
 public float GodSlayerDamageMultiplier=1f;
 public float GodSlayerLengthMultiplier=1.5f;
 public float GodSlayerMinLength=160f;
 public float GodSlayerMaxLength=424.26407f;
 public float GodSlayerBurstReferenceLength=200f;
 public float GodSlayerLengthVariance=.25f;
 public float GodSlayerCenterRange=.5f;
 public float GodSlayerLineSpacing=1f;
 public float GodSlayerLineSize=12f;
 public float GodSlayerTaperStart=0f;
 public float GodSlayerTipScale=0f;
 public float GodSlayerTaperPower=2f;
 public bool GodSlayerSoundEnabled=true;
 public float GodSlayerSoundVolume=.5f;
 public float GodSlayerSoundPitch=0f;
 public float GodSlayerSoundPitchVariance=0f;
 public int GodSlayerSoundMaxInstances=8;
 public int GodSlayerLineLifetime=20;
 public int GodSlayerBurstCount=60;
 public float GodSlayerBurstSpeedMin=1f,GodSlayerBurstSpeedMax=2f;
 public float GodSlayerBurstSize=4f;
 public int GodSlayerBurstLifetime=45;
 public float GodSlayerBurstCenterScale=1.5f;
 public float GodSlayerBurstTipScale=0f;
 public float GodSlayerBurstTaperPower=1f;
 public float GodSlayerShrinkPower=1f,GodSlayerLineFadePower=1f,GodSlayerBurstFadePower=1f,GodSlayerDamping=.9f;
 public Color GodSlayerMaskColor=new Color(128,128,128);
 public Color GodSlayerEdgeColor=new Color(190,128,255);
 internal static GodSlayerScorchPlayer Pending;
 internal int capturedDamage;
 private bool pendingProc;
 internal int ProcDamage(float multiplier,float chance)
 {
  // Captured damage excludes adrenaline/rage. The spawned attack receives them once on impact.
  return Math.Max(1,(int)Math.Min(int.MaxValue,capturedDamage*(double)Math.Clamp(multiplier,0,100)));
 }
 public override void ModifyHitNPCWithProj(Projectile proj,NPC target,ref NPC.HitModifiers modifiers)
 {
  capturedDamage=0;
  pendingProc=proj.type==ModContent.ProjectileType<Projectiles.GodSlayerScorchSlash>() || proj.type==ModContent.ProjectileType<Projectiles.DragonFireScorchClaw>() || proj.type==ModContent.ProjectileType<Projectiles.HolyScorchAsteroid>() || proj.type==ModContent.ProjectileType<Projectiles.BrimstoneFlower>();
  if(pendingProc || (Player.GetModPlayer<SpellScorchPlayer>().Flames!=SpellScorchFlames.None && proj.CountsAsClass(DamageClass.Magic) && proj.type!=ModContent.ProjectileType<Projectiles.UnlimitedBonusHit>())) Pending=this;
 }
 internal static void Capture(ref NPC.HitModifiers modifiers,float baseDamage)
 {
  var state=Pending;Pending=null;if(state==null)return;
  var cal=state.Player.Calamity();
  float ripper=1f;CalamityUtils.ApplyRippersToDamage(cal,false,ref ripper);
  float other=1f;
  if(cal.enraged)other+=DemonshadeHelm.MultDamageBoost;
  if(cal.witheredDebuff && cal.witheringWeaponEnchant)other+=.6f;
  float total=other+ripper-1f;
  float remove=other/Math.Max(.001f,total);
  if(state.pendingProc) return;
  var beforeDefense=modifiers;
  beforeDefense.SourceDamage*=remove;
  beforeDefense.DefenseEffectiveness*=0f;
  beforeDefense.FinalDamage=StatModifier.Default;
  beforeDefense.DamageVariationScale*=0f;
  modifiers.ModifyHitInfo+=(ref NPC.HitInfo hit)=>state.capturedDamage=beforeDefense.GetDamage(baseDamage,hit.Crit);
 }
 public override void OnHitNPCWithProj(Projectile proj,NPC target,NPC.HitInfo hit,int damageDone)
 {
  if((Player.GetModPlayer<SpellScorchPlayer>().Flames & SpellScorchFlames.GodSlayer)==0 || Player.whoAmI!=Main.myPlayer || proj.owner!=Player.whoAmI || damageDone<=0 || target.friendly || !proj.CountsAsClass(DamageClass.Magic)) return;
  if(proj.type==ModContent.ProjectileType<Projectiles.GodSlayerScorchSlash>() || proj.type==ModContent.ProjectileType<Projectiles.DragonFireScorchClaw>() || proj.type==ModContent.ProjectileType<Projectiles.HolyScorchAsteroid>() || proj.type==ModContent.ProjectileType<Projectiles.BrimstoneFlower>() || proj.type==ModContent.ProjectileType<Projectiles.UnlimitedBonusHit>()) return;
  if(Main.rand.NextFloat()>=Math.Clamp(GodSlayerProcChance,0,1))return;
  float range=Math.Clamp(GodSlayerCenterRange,0f,1f);
  Vector2 center=target.Center+new Vector2(Main.rand.NextFloat(-.5f,.5f)*target.width*range,Main.rand.NextFloat(-.5f,.5f)*target.height*range);
  float variance=Math.Clamp(GodSlayerLengthVariance,0f,1f);
  float length=new Vector2(target.width,target.height).Length()*Math.Clamp(GodSlayerLengthMultiplier,0f,20f)*Main.rand.NextFloat(1f-variance,1f+variance);
  float minLength=Math.Max(1f,GodSlayerMinLength);
  length=Math.Clamp(length,minLength,Math.Max(minLength,GodSlayerMaxLength));
  Projectile.NewProjectile(Player.GetSource_OnHit(target),center,Vector2.Zero,ModContent.ProjectileType<Projectiles.GodSlayerScorchSlash>(),ProcDamage(GodSlayerDamageMultiplier,GodSlayerProcChance),0,Player.whoAmI,Main.rand.NextFloat(MathHelper.TwoPi),length,target.whoAmI);
 }
}
