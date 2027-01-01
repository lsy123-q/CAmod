using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace CAmod.Graphics.Particles;
// 1024 state texels per page, allocated only when emission requires them.
internal sealed class GpuParticlePage:IDisposable
{
 internal const int Side=32,Capacity=Side*Side;
 internal readonly Vector4[][] Seeds=new Vector4[9][];
 internal readonly Texture2D[] SeedMaps=new Texture2D[9];
 internal readonly RenderTarget2D[][] State={new RenderTarget2D[4],new RenderTarget2D[4]};
 internal readonly Stack<int> Free=new(Capacity);
 internal readonly uint[] Owned=new uint[32],ReportedDead=new uint[32];
 internal readonly int[] Owners=new int[Capacity];
 private readonly ushort[] generation=new ushort[Capacity];
 private readonly uint[] dirty=new uint[9];
 internal int UploadCalls {get;private set;}
 internal int Read,HighWater,Held;
 private bool ready,uploaded;
 internal GpuParticlePage(){for(int i=0;i<9;i++)Seeds[i]=new Vector4[Capacity];for(int i=Capacity-1;i>=0;i--)Free.Push(i);}
 internal int Add(GpuParticleSpawn p,int owner)
 {
  int slot=Free.Pop();generation[slot]=(ushort)(generation[slot]==65535?1:generation[slot]+1);Owners[slot]=owner;
  Owned[slot/32]|=1u<<(slot%32);ReportedDead[slot/32]&=~(1u<<(slot%32));Held++;HighWater=Math.Max(HighWater,slot+1);
  SetSeed(0,slot,new(p.Position.X,p.Position.Y,p.Velocity.X,p.Velocity.Y));
  SetSeed(1,slot,new(p.InitialScale.X,p.InitialScale.Y,p.Rotation,p.Duration));
  SetSeed(2,slot,p.InitialColor.ToVector4());SetSeed(3,slot,new(generation[slot],p.Depth,p.Data.Length,p.Time));
  for(int i=0;i<4;i++)SetSeed(4+i,slot,new(Get(p.Data,i*4),Get(p.Data,i*4+1),Get(p.Data,i*4+2),Get(p.Data,i*4+3)));
  SetSeed(8,slot,new(p.Auxiliary,0));return slot;
 }
 private void SetSeed(int map,int slot,Vector4 value)
 {
  if(Seeds[map][slot]==value)return;
  Seeds[map][slot]=value;dirty[map]|=1u<<(slot/Side);
 }
 private static float Get(float[] d,int i)=>i<d.Length?d[i]:0;
 internal void RetireReported()
 {
  for(int word=0;word<32;word++)
  {
   uint bits=ReportedDead[word];Owned[word]&=~bits;ReportedDead[word]=0;
   while(bits!=0){int bit=System.Numerics.BitOperations.TrailingZeroCount(bits);Free.Push(word*32+bit);Held--;bits&=bits-1;}
  }
  // Dead high slots need not be instanced or checked by the vertex shader.
  int wordIndex=(HighWater-1)/32;
  while(HighWater>0 && wordIndex>=0 && Owned[wordIndex]==0)wordIndex--;
  HighWater=wordIndex<0?0:wordIndex*32+32-System.Numerics.BitOperations.LeadingZeroCount(Owned[wordIndex]);
 }
 internal void Ensure(GraphicsDevice device)
 {
  if(ready)return;
  for(int i=0;i<9;i++)SeedMaps[i]=new Texture2D(device,Side,Side,false,SurfaceFormat.Vector4);
  for(int side=0;side<2;side++)for(int i=0;i<4;i++)
  {
   State[side][i]=new RenderTarget2D(device,Side,Side,false,SurfaceFormat.Vector4,DepthFormat.None,0,RenderTargetUsage.PreserveContents);
   device.SetRenderTarget(State[side][i]);device.Clear(Color.Transparent);
  }
  ready=true;
 }
 internal void Upload()
 {
  if(!uploaded)
  {
   for(int i=0;i<9;i++){SeedMaps[i].SetData(Seeds[i]);UploadCalls++;}
   Array.Clear(dirty);uploaded=true;return;
  }
  for(int map=0;map<9;map++)
  {
   uint rows=dirty[map];if(rows==0)continue;
   int first=System.Numerics.BitOperations.TrailingZeroCount(rows),last=31-System.Numerics.BitOperations.LeadingZeroCount(rows);
   int height=last-first+1;
   SeedMaps[map].SetData(0,new Rectangle(0,first,Side,height),Seeds[map],first*Side,height*Side);
   UploadCalls++;dirty[map]=0;
  }
 }
 internal bool HasDirty {get{foreach(uint rows in dirty)if(rows!=0)return true;return false;}}
 internal void Reset()
 {
  Free.Clear();for(int i=Capacity-1;i>=0;i--)Free.Push(i);Array.Clear(Owned);Array.Clear(ReportedDead);Held=HighWater=0;
 }
 public void Dispose(){for(int i=0;i<9;i++)SeedMaps[i]?.Dispose();for(int j=0;j<2;j++)for(int i=0;i<4;i++)State[j][i]?.Dispose();}
}
