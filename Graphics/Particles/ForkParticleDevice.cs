using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace CAmod.Graphics.Particles;
// The Fork submission path: upload NEW seed range, supply clocks, instanced draw.
internal sealed class ForkParticleDevice:IDisposable
{
 private readonly GraphicsDevice device;
 private readonly Effect effect;
 private FireParticlePalette lastFirePalette;
 private bool firePaletteSet;
 private readonly VertexBuffer quad;
 private readonly IndexBuffer indices;
 private static readonly string[] Techniques={"Fire","AdditiveFire","Blood","Cosmic","Cosmic","FlameWard","Trail","BloodOrb","Unlimited","Cosmic","Brimstone","Spiral","Warbanner"};
 internal int UploadBytes {get;private set;}
 internal ForkParticleDevice(GraphicsDevice device,Effect effect)
 {
  this.device=device;this.effect=effect;
  quad=new VertexBuffer(device,VertexPositionTexture.VertexDeclaration,4,BufferUsage.WriteOnly);
  quad.SetData(new[]{new VertexPositionTexture(new(-.5f,-.5f,0),new(0,0)),new VertexPositionTexture(new(-.5f,.5f,0),new(0,1)),new VertexPositionTexture(new(.5f,-.5f,0),new(1,0)),new VertexPositionTexture(new(.5f,.5f,0),new(1,1))});
  indices=new IndexBuffer(device,IndexElementSize.SixteenBits,6,BufferUsage.WriteOnly);indices.SetData(new short[]{0,2,3,0,3,1});
 }
 internal void Render(ForkParticleChunk chunk,int kernel,GpuProfileFrame frame,Texture2D texture,BlendState blend,SamplerState sampler,Matrix transform,Vector2 offset,float rateClock=0,long step=0,Texture2D rateHistory=null,FireParticlePalette? firePalette=null)
 {
  if(chunk.Window.Count==0)return;
  if(chunk.Buffer==null || chunk.Buffer.IsDisposed || chunk.Buffer.IsContentLost)
  {
   chunk.Buffer?.Dispose();chunk.Buffer=new DynamicVertexBuffer(device,ForkParticleSeed.Declaration,ForkParticleChunk.Capacity,BufferUsage.WriteOnly);chunk.Window.Uploaded=0;
  }
  int start=chunk.Window.Uploaded,count=chunk.Window.Count-start;
  if(count>0)
  {
   chunk.Buffer.SetData(start*ForkParticleSeed.Stride,chunk.Seeds,start,count,ForkParticleSeed.Stride,start==0?SetDataOptions.Discard:SetDataOptions.NoOverwrite);
   chunk.Window.Uploaded=chunk.Window.Count;UploadBytes+=count*ForkParticleSeed.Stride;
  }
  effect.CurrentTechnique=effect.Techniques[Techniques[kernel]];
  if(kernel<=1)
  {
   var palette=firePalette??FireParticlePalette.Default;
   if(!firePaletteSet || palette!=lastFirePalette)
   {
    effect.Parameters["FireHot"].SetValue(FireParticlePalette.Bytes(palette.Hot));
    effect.Parameters["FireWarm"].SetValue(FireParticlePalette.Bytes(palette.Warm));
    effect.Parameters["FireFlame"].SetValue(FireParticlePalette.Bytes(palette.Flame));
    effect.Parameters["FireSmoke"].SetValue(FireParticlePalette.Bytes(palette.Smoke));
    effect.Parameters["FireDim"].SetValue(FireParticlePalette.Bytes(palette.Dim));
    effect.Parameters["FireEnd"].SetValue(FireParticlePalette.Bytes(palette.End));
    effect.Parameters["FireAlpha"].SetValue(palette.Alpha);
    lastFirePalette=palette;firePaletteSet=true;
   }
  }
  effect.Parameters["Transform"].SetValue(transform);effect.Parameters["Offset"].SetValue(offset);
  effect.Parameters["Clock"].SetValue(new Vector4(chunk.Steps,(float)chunk.Life,chunk.LastLifeStep,chunk.PreviousLifeStep));
  effect.Parameters["Prefix"].SetValue(new Vector4((float)chunk.Drag,(float)chunk.Travel,(float)chunk.Rise,(float)chunk.PreviousRise));
  effect.Parameters["BloodDuration"].SetValue(frame.BloodDuration);effect.Parameters["RateStep"].SetValue(frame.Rate);
  effect.Parameters["OwnerPosition"].SetValue(new Vector4(chunk.OwnerPosition.X,chunk.OwnerPosition.Y,chunk.PreviousOwnerPosition.X,chunk.PreviousOwnerPosition.Y));
  effect.Parameters["Orbit0"].SetValue(chunk.Orbit0);effect.Parameters["Orbit1"].SetValue(chunk.Orbit1);
  effect.Parameters["PreviousOrbit0"].SetValue(chunk.PreviousOrbit0);effect.Parameters["PreviousOrbit1"].SetValue(chunk.PreviousOrbit1);
  effect.Parameters["RateClock"].SetValue(rateClock);effect.Parameters["GlobalStep"].SetValue((float)step);
  if(rateHistory!=null)effect.Parameters["RateHistory"].SetValue(rateHistory);
  device.DepthStencilState=DepthStencilState.None;device.RasterizerState=RasterizerState.CullNone;
  device.BlendState=blend;device.SamplerStates[0]=sampler;device.Textures[0]=texture;
  device.SetVertexBuffers(new VertexBufferBinding(quad),new VertexBufferBinding(chunk.Buffer,0,1));device.Indices=indices;
  effect.CurrentTechnique.Passes[0].Apply();device.DrawInstancedPrimitives(PrimitiveType.TriangleList,0,0,4,0,2,chunk.Window.Count);
 }
 public void Dispose(){quad.Dispose();indices.Dispose();}
}
