using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
namespace CAmod.Players;
// Instance-local NPC state prevents cooldown/deferred damage leaking across reused NPC slots.
public sealed class ScorchTargetCooldown : GlobalNPC
{
 public override bool InstancePerEntity=>true;
 private readonly Dictionary<(int owner,int kind),Entry> entries=new();
 private sealed class Entry { public ulong Ready; public long Damage; }
 public override void SetDefaults(NPC npc)=>entries.Clear();
 internal static bool TryProc(NPC target,Player player,int kind,int cooldown,int damage,out int total)
 {
  var map=target.GetGlobalNPC<ScorchTargetCooldown>().entries;
  var key=(player.whoAmI,kind);
  if(!map.TryGetValue(key,out var entry))map[key]=entry=new Entry();
  total=0;
  if(Main.GameUpdateCount<entry.Ready){entry.Damage=Math.Min(int.MaxValue,entry.Damage+damage);return false;}
  total=(int)Math.Min(int.MaxValue,damage+entry.Damage);entry.Damage=0;
  entry.Ready=Main.GameUpdateCount+(ulong)Math.Clamp(cooldown,0,36000);return true;
 }
 internal static void Clear(Player player,int kind)
 {
  foreach(var npc in Main.ActiveNPCs)npc.GetGlobalNPC<ScorchTargetCooldown>().entries.Remove((player.whoAmI,kind));
 }
}
