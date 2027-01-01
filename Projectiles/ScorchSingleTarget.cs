using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
namespace CAmod.Projectiles;
// Bind to the actual NPC instance, not just its reusable index.
public sealed class ScorchSingleTarget : GlobalProjectile
{
 public override bool InstancePerEntity=>true;
 private global::CAmod.Players.ScorchTargetCooldown targetInstance;
 private int targetIndex=-1;
 public override bool AppliesToEntity(Projectile entity,bool lateInstantiation)=>entity.ModProjectile is BrimstoneFlower or HolyScorchAsteroid or GodSlayerScorchSlash or DragonFireScorchClaw;
 public override void OnSpawn(Projectile projectile,IEntitySource source)
 {
  targetIndex=(int)(projectile.ModProjectile is HolyScorchAsteroid?projectile.ai[0]:projectile.ai[2]);
  if(targetIndex>=0 && targetIndex<Main.maxNPCs && Main.npc[targetIndex].active)
   targetInstance=Main.npc[targetIndex].GetGlobalNPC<global::CAmod.Players.ScorchTargetCooldown>();
 }
 public override bool? CanHitNPC(Projectile projectile,NPC target)
 {
  if(targetInstance==null || target.whoAmI!=targetIndex || !ReferenceEquals(targetInstance,target.GetGlobalNPC<global::CAmod.Players.ScorchTargetCooldown>()))return false;
  return null;
 }
}
