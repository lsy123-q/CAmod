using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
namespace CAmod.Graphics.Particles;
internal interface IGpuAliveReceiver
{
 void ApplyAliveMasks(GpuParticleDevice gpu,Color[] masks,int offset,int pageCount);
}
// All GPU simulation is queued before the single synchronous readback.
// Flush before emission/clear/repeated updates preserves budget and callback ordering.
internal sealed class GpuParticleReadbackBatch
{
 private readonly List<GpuParticlePage> pages=new();
 private readonly List<(IGpuAliveReceiver Receiver,int Offset,int Count)> results=new();
 internal bool Pending=>pages.Count!=0;
 internal bool Contains(IGpuAliveReceiver receiver)
 {
  foreach(var result in results)if(ReferenceEquals(result.Receiver,receiver))return true;
  return false;
 }
 internal void Submit(IGpuAliveReceiver receiver,IReadOnlyList<GpuParticlePage> source)
 {
  results.Add((receiver,pages.Count,source.Count));
  for(int i=0;i<source.Count;i++)pages.Add(source[i]);
 }
 internal void Flush(GpuParticleDevice gpu)
 {
  if(!Pending)return;
  var masks=gpu.ReadAlive(pages);
  try{foreach(var result in results)result.Receiver.ApplyAliveMasks(gpu,masks,result.Offset,result.Count);}
  finally{pages.Clear();results.Clear();}
 }
}
