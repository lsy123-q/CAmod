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
 private readonly bool[] dirty=new bool[Side];
 internal int Read,HighWater,Held;
 private bool ready,uploaded;
 internal GpuParticlePage(){for(int i=0;i<9;i++)Seeds[i]=new Vector4[Capacity];for(int i=Capacity-1;i>=0;i--)Free.Push(i);}
 internal int Add(GpuParticleSpawn p,int owner)
 {
  int slot=Free.Pop();generation[slot]=(ushort)(generation[slot]==65535?1:generation[slot]+1);Owners[slot]=owner;
  Owned[slot/32]|=1u<<(slot%32);ReportedDead[slot/32]&=~(1u<<(slot%32));Held++;HighWater=Math.Max(HighWater,slot+1);
  Seeds[0][slot]=new(p.Position.X,p.Position.Y,p.Velocity.X,p.Velocity.Y);
  Seeds[1][slot]=new(p.InitialScale.X,p.InitialScale.Y,p.Rotation,p.Duration);
  Seeds[2][slot]=p.InitialColor.ToVector4();Seeds[3][slot]=new(generation[slot],p.Depth,p.Data.Length,p.Time);
  for(int i=0;i<4;i++)Seeds[4+i][slot]=new(Get(p.Data,i*4),Get(p.Data,i*4+1),Get(p.Data,i*4+2),Get(p.Data,i*4+3));
  Seeds[8][slot]=new(p.Auxiliary,0);dirty[slot/Side]=true;return slot;
 }
 private static float Get(float[] d,int i)=>i<d.Length?d[i]:0;
 internal void RetireReported()
 {
  for(int word=0;word<32;word++)
  {
   uint bits=ReportedDead[word];Owned[word]&=~bits;ReportedDead[word]=0;
   while(bits!=0){int bit=System.Numerics.BitOperations.TrailingZeroCount(bits);Free.Push(word*32+bit);Held--;bits&=bits-1;}
  }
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
  for(int i=0;i<Side;i++)dirty[i]=true;ready=true;
 }
 internal void Upload()
 {
  if(!uploaded){for(int i=0;i<9;i++)SeedMaps[i].SetData(Seeds[i]);Array.Clear(dirty);uploaded=true;return;}
  for(int row=0;row<Side;row++)if(dirty[row])
  {
   for(int i=0;i<9;i++)SeedMaps[i].SetData(0,new Rectangle(0,row,Side,1),Seeds[i],row*Side,Side);
   dirty[row]=false;
  }
 }
 internal bool HasDirty {get{foreach(bool value in dirty)if(value)return true;return false;}}
 internal void Reset()
 {
  Free.Clear();for(int i=Capacity-1;i>=0;i--)Free.Push(i);Array.Clear(Owned);Array.Clear(ReportedDead);Held=HighWater=0;
 }
 public void Dispose(){for(int i=0;i<9;i++)SeedMaps[i]?.Dispose();for(int j=0;j<2;j++)for(int i=0;i<4;i++)State[j][i]?.Dispose();}
}
