using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace CAmod.Graphics.Particles;
// Same immutable instanced-seed layout strategy as the Fork; additional CA shader inputs.
[StructLayout(LayoutKind.Sequential,Pack=4)]
internal struct ForkParticleSeed:IVertexType
{
 internal Vector4 PV,SR,Birth,D0,D1,D2,D3,Aux,Integral;
 internal Color Color;
 internal float Depth;
 internal const int Stride=152;
 internal static readonly VertexDeclaration Declaration=new(
  new VertexElement(0,VertexElementFormat.Vector4,VertexElementUsage.Normal,0),
  new VertexElement(16,VertexElementFormat.Vector4,VertexElementUsage.Normal,1),
  new VertexElement(32,VertexElementFormat.Vector4,VertexElementUsage.Normal,2),
  new VertexElement(48,VertexElementFormat.Vector4,VertexElementUsage.Normal,3),
  new VertexElement(64,VertexElementFormat.Vector4,VertexElementUsage.Normal,4),
  new VertexElement(80,VertexElementFormat.Vector4,VertexElementUsage.Normal,5),
  new VertexElement(96,VertexElementFormat.Vector4,VertexElementUsage.Normal,6),
  new VertexElement(112,VertexElementFormat.Vector4,VertexElementUsage.Normal,7),
  new VertexElement(128,VertexElementFormat.Vector4,VertexElementUsage.Normal,8),
  new VertexElement(144,VertexElementFormat.Color,VertexElementUsage.Color,0),
  new VertexElement(148,VertexElementFormat.Single,VertexElementUsage.Normal,9));
 VertexDeclaration IVertexType.VertexDeclaration=>Declaration;
 private static float Get(float[] data,int i)=>i<data.Length?data[i]:0;
 private static Vector4 Data(float[] data,int i)=>new(Get(data,i),Get(data,i+1),Get(data,i+2),Get(data,i+3));
 internal static ForkParticleSeed Create(GpuParticleSpawn s,ForkParticleChunk c,double rate,long step)=>new()
 {
  PV=new(s.Position.X,s.Position.Y,s.Velocity.X,s.Velocity.Y),SR=new(s.InitialScale.X,s.InitialScale.Y,s.Rotation,s.Duration),
  Birth=new(c.Steps,(float)c.Life,(float)rate,s.Time),D0=Data(s.Data,0),D1=Data(s.Data,4),D2=Data(s.Data,8),D3=Data(s.Data,12),
  Aux=new(s.Auxiliary,s.Data.Length),Integral=new((float)c.Drag,(float)c.Travel,(float)c.Rise,step),Color=s.InitialColor,Depth=s.Depth
 };
}
