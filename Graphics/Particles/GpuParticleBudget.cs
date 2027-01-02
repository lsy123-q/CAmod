using System;
namespace CAmod.Graphics.Particles;
internal static class GpuParticleBudget
{
 private static readonly object gate=new();
 private static int active;
 internal static int Active{get{lock(gate)return active;}}
 internal static bool TryReserve(int configuredLimit)
 {
  lock(gate){int limit=Math.Clamp(configuredLimit,0,250000);if(active>=limit)return false;active++;return true;}
 }
 internal static void Release()=>Release(1);
 internal static void Release(int count){lock(gate)active=Math.Max(0,active-Math.Max(0,count));}
 internal static void Reset(){lock(gate)active=0;}
}
