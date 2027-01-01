using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace CAmod.Graphics.Particles;
// FNA-compatible state simulation (MRT ping-pong), hardware instancing and batched readback.
internal sealed class GpuParticleDevice:IDisposable
{
 internal readonly GraphicsDevice Device;
 private readonly Effect simulation,draw,alive;
 private readonly VertexBuffer quad,cells;
 private readonly IndexBuffer indices;
 private RenderTarget2D countTarget,lightTarget;
 private Color[] countReadback=Array.Empty<Color>();
 private Vector4[] lightReadback=Array.Empty<Vector4>();
 private Color[] lightBytes=Array.Empty<Color>();
 private readonly Texture2D owners,orbit0,orbit1;
 private readonly BlendState maximum=new(){ColorBlendFunction=BlendFunction.Max,AlphaBlendFunction=BlendFunction.Max,ColorSourceBlend=Blend.One,ColorDestinationBlend=Blend.One,AlphaSourceBlend=Blend.One,AlphaDestinationBlend=Blend.One};
 private static readonly string[] Kernels={"Fire","AdditiveFire","Blood","Cosmic","Lumen","FlameWard","Trail","BloodOrb","Unlimited","Leaf","Brimstone","Spiral","Warbanner"};
 internal GpuParticleDevice(GraphicsDevice device,Effect simulation,Effect draw,Effect alive)
 {
  Device=device;this.simulation=simulation;this.draw=draw;this.alive=alive;
  quad=new VertexBuffer(device,VertexPositionTexture.VertexDeclaration,4,BufferUsage.WriteOnly);
  quad.SetData(new[]{new VertexPositionTexture(new(-.5f,-.5f,0),new(0,0)),new VertexPositionTexture(new(-.5f,.5f,0),new(0,1)),new VertexPositionTexture(new(.5f,-.5f,0),new(1,0)),new VertexPositionTexture(new(.5f,.5f,0),new(1,1))});
  indices=new IndexBuffer(device,IndexElementSize.SixteenBits,6,BufferUsage.WriteOnly);indices.SetData(new short[]{0,2,3,0,3,1});
  cells=new VertexBuffer(device,new VertexDeclaration(new VertexElement(0,VertexElementFormat.Vector2,VertexElementUsage.Normal,0)),GpuParticlePage.Capacity,BufferUsage.WriteOnly);
  var uv=new Vector2[GpuParticlePage.Capacity];for(int i=0;i<uv.Length;i++)uv[i]=new((i%32+.5f)/32,(i/32+.5f)/32);cells.SetData(uv);
  owners=new Texture2D(device,256,1,false,SurfaceFormat.Vector4);orbit0=new Texture2D(device,256,1,false,SurfaceFormat.Vector4);orbit1=new Texture2D(device,256,1,false,SurfaceFormat.Vector4);
 }
 internal void SetOwners(Vector4[] positions,Vector4[] spiral0,Vector4[] spiral1){owners.SetData(positions);orbit0.SetData(spiral0);orbit1.SetData(spiral1);}
 private void Unbind()
 {
  for(int i=0;i<16;i++)Device.Textures[i]=null;
  for(int i=0;i<4;i++)Device.VertexTextures[i]=null;
 }
 private void FullQuad(Effect effect)
 {
  Device.BlendState=BlendState.Opaque;Device.DepthStencilState=DepthStencilState.None;Device.RasterizerState=RasterizerState.CullNone;
  Device.SetVertexBuffer(quad);Device.Indices=indices;effect.CurrentTechnique.Passes[0].Apply();Device.DrawIndexedPrimitives(PrimitiveType.TriangleList,0,0,4,0,2);
 }
 internal void Simulate(GpuParticlePage page,int kernel,GpuProfileFrame frame,Vector2 screenPosition,Vector2 screenSize,Matrix cull,bool step)
 {
  Unbind();page.Ensure(Device);Unbind();page.Upload();Unbind();
  var output=page.State[1-page.Read];Device.SetRenderTargets(new RenderTargetBinding(output[0]),new RenderTargetBinding(output[1]),new RenderTargetBinding(output[2]),new RenderTargetBinding(output[3]));
  var fx=simulation;fx.CurrentTechnique=fx.Techniques[Kernels[kernel]];
  for(int i=0;i<4;i++)fx.Parameters["Previous"+i].SetValue(page.State[page.Read][i]);
  for(int i=0;i<3;i++)fx.Parameters["Initial"+i].SetValue(page.SeedMaps[i]);
  fx.Parameters["Control"].SetValue(page.SeedMaps[3]);for(int i=0;i<4;i++)fx.Parameters["Data"+i].SetValue(page.SeedMaps[4+i]);
  fx.Parameters["InitialAux"].SetValue(page.SeedMaps[8]);fx.Parameters["Owners"].SetValue(owners);fx.Parameters["Orbit0"].SetValue(orbit0);fx.Parameters["Orbit1"].SetValue(orbit1);
  fx.Parameters["LifeStep"].SetValue((float)frame.LifeSteps);fx.Parameters["MotionRate"].SetValue(frame.MotionRate);fx.Parameters["Rate"].SetValue(frame.Rate);
  fx.Parameters["BloodDuration"].SetValue(frame.BloodDuration);fx.Parameters["DoStep"].SetValue(step?1f:0f);
  fx.Parameters["ScreenPosition"].SetValue(screenPosition);fx.Parameters["ScreenSize"].SetValue(screenSize);fx.Parameters["CullTransform"].SetValue(cull);
  FullQuad(fx);page.Read=1-page.Read;
 }
 internal int AliveReadbacks {get;private set;}
 internal Color[] ReadAlive(IReadOnlyList<GpuParticlePage> pages)
 {
  Unbind();int height=Math.Max(1,pages.Count);
  if(countTarget==null || countTarget.Height<height){countTarget?.Dispose();countTarget=new RenderTarget2D(Device,32,height,false,SurfaceFormat.Color,DepthFormat.None);}
  Device.SetRenderTarget(countTarget);Device.Clear(Color.Transparent);
  for(int row=0;row<pages.Count;row++)
  {
   Device.Viewport=new Viewport(0,row,32,1);alive.Parameters["State1"].SetValue(pages[row].State[pages[row].Read][1]);FullQuad(alive);
  }
  Device.SetRenderTarget(null);int length=32*height;if(countReadback.Length<length)countReadback=new Color[length];
  AliveReadbacks++;countTarget.GetData(0,new Rectangle(0,0,32,height),countReadback,0,length);return countReadback;
 }
 private void BindDraw(GpuParticlePage page,string technique)
 {
  draw.CurrentTechnique=draw.Techniques[technique];
  draw.Parameters["State0"].SetValue(page.State[page.Read][0]);draw.Parameters["State1"].SetValue(page.State[page.Read][1]);draw.Parameters["State2"].SetValue(page.State[page.Read][2]);draw.Parameters["Control"].SetValue(page.SeedMaps[3]);
  Device.SetVertexBuffers(new VertexBufferBinding(quad),new VertexBufferBinding(cells,0,1));Device.Indices=indices;
 }
 internal void Render(GpuParticlePage page,Texture2D texture,BlendState blend,SamplerState sampler,Matrix transform,Vector2 offset)
 {
  if(page.Held==0)return;BindDraw(page,"Draw");
  Device.BlendState=blend;Device.SamplerStates[0]=sampler;Device.DepthStencilState=DepthStencilState.None;Device.RasterizerState=RasterizerState.CullNone;
  Device.Textures[0]=texture;draw.Parameters["Transform"].SetValue(transform);draw.Parameters["Offset"].SetValue(offset);
  draw.CurrentTechnique.Passes[0].Apply();Device.DrawInstancedPrimitives(PrimitiveType.TriangleList,0,0,4,0,2,page.HighWater);
 }
 internal Vector4[] ReadLights(IReadOnlyList<GpuParticlePage> pages,Rectangle bounds,int mode)
 {
  Unbind();if(lightTarget==null || lightTarget.Width!=bounds.Width || lightTarget.Height!=bounds.Height)
  {lightTarget?.Dispose();lightTarget=new RenderTarget2D(Device,bounds.Width,bounds.Height,false,SurfaceFormat.Color,DepthFormat.None,0,RenderTargetUsage.PreserveContents);}
  Device.SetRenderTarget(null);Device.SetRenderTarget(lightTarget);Device.Clear(Color.Transparent);
  foreach(var page in pages)
  {
   if(page.Held==0)continue;BindDraw(page,"Light");Device.BlendState=maximum;Device.DepthStencilState=DepthStencilState.None;Device.RasterizerState=RasterizerState.CullNone;
   draw.Parameters["LightOrigin"].SetValue(new Vector2(bounds.X,bounds.Y));draw.Parameters["LightSize"].SetValue(new Vector2(bounds.Width,bounds.Height));draw.Parameters["LightMode"].SetValue((float)mode);
   draw.CurrentTechnique.Passes[0].Apply();Device.DrawInstancedPrimitives(PrimitiveType.TriangleList,0,0,4,0,2,page.HighWater);
  }
  Device.SetRenderTarget(null);int length=bounds.Width*bounds.Height;if(lightReadback.Length!=length)lightReadback=new Vector4[length];if(lightBytes.Length!=length)lightBytes=new Color[length];lightTarget.GetData(lightBytes);
  for(int i=0;i<length;i++)lightReadback[i]=mode==2 && lightBytes[i].A>0?new Vector4(.65f,.02f,.02f,1):lightBytes[i].ToVector4();return lightReadback;
 }
 public void Dispose(){quad.Dispose();cells.Dispose();indices.Dispose();owners.Dispose();orbit0.Dispose();orbit1.Dispose();countTarget?.Dispose();lightTarget?.Dispose();maximum.Dispose();}
}
