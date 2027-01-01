using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using CAmod.Graphics.Rendering;
namespace CAmod.Graphics.Particles;
public class GpuParticleBuffer<TProfile>:IGpuUpdatable,IGpuRenderable,IGpuParticleBuffer,IGpuAliveReceiver where TProfile:GpuParticleProfile,new()
{
 private readonly List<GpuParticlePage> pages=new();
 public TProfile Profile{get;}=new();
 public BlendState BlendState{get;private set;}=BlendState.AlphaBlend;
 public SamplerState SamplerState{get;private set;}=SamplerState.PointClamp;
 private bool disposed;
 private readonly ForkParticleStream<TProfile> fork;
 private readonly List<GpuParticlePage> livePages=new();
 private GpuProfileFrame pendingFrame;
 private Vector2 pendingPosition,pendingScreen;
 private Matrix pendingCull;
 public GpuParticleBuffer(int initialHint=1024){fork=new(Profile);if(!Main.dedServ)GpuParticleManager.Register(this);}
 public GpuParticleBuffer<TProfile> SetBlendState(BlendState value){BlendState=value;return this;}
 public GpuParticleBuffer<TProfile> SetSamplerState(SamplerState value){SamplerState=value;return this;}
 public void Create(GpuParticleSpawn info)
 {
  if(disposed || Main.dedServ || info.Time<=0 || !GpuParticleManager.Reserve())return;
  try
  {
   Profile.Initialize(ref info);
   if(ForkParticleStream<TProfile>.CanRender(info,Profile.Kernel)){fork.Create(info);return;}
   GpuParticlePage page=null;
   for(int i=pages.Count-1;i>=0;i--)if(pages[i].Free.Count>0){page=pages[i];break;}
   if(page==null){page=new();pages.Add(page);}page.Add(info,Profile.OwnerOf(info));
  }
  catch{GpuParticleManager.Release();throw;}
 }
 public void Update()
 {
  if(disposed || Main.dedServ)return;GpuParticleManager.FlushPending(this);var frame=Profile.Capture();if(frame.Clear){Clear();return;}
  fork.Update(frame);
  var position=Main.screenPosition;var screen=new Vector2(Main.screenWidth,Main.screenHeight);var cull=Main.GameViewMatrix.TransformationMatrix;
  if(pages.Count==0)return;
  livePages.Clear();
  foreach(var page in pages){page.RetireReported();if(page.Held>0)livePages.Add(page);}
  if(livePages.Count==0)return;
  GpuParticleManager.Execute(gpu=>
  {
   if(disposed)return;
   if(Profile.Kernel==4 || Profile.Kernel==9 || Profile.Kernel==11)GpuParticleManager.PrepareOwners(gpu);
   foreach(var page in livePages)gpu.Simulate(page,Profile.Kernel,frame,position,screen,cull,true);
   pendingFrame=frame;pendingPosition=position;pendingScreen=screen;pendingCull=cull;
   GpuParticleManager.CompleteSimulation(this,livePages,gpu);
  });
 }
 void IGpuAliveReceiver.ApplyAliveMasks(GpuParticleDevice gpu,Color[] masks,int offset,int pageCount)
 {
  for(int i=0;i<pageCount;i++)
  {
   var page=livePages[i];
   for(int word=0;word<32;word++)
   {
    uint dead=page.Owned[word]&~page.ReportedDead[word]&~masks[(offset+i)*32+word].PackedValue;
    page.ReportedDead[word]|=dead;
    while(dead!=0){int bit=System.Numerics.BitOperations.TrailingZeroCount(dead);Profile.Expired(page.Owners[word*32+bit]);GpuParticleManager.Release();dead&=dead-1;}
   }
  }
  int light=Profile.Kernel==3?1:Profile.Kernel==4?3:Profile.Kernel==2 && pendingFrame.BloodLight?2:0;
  if(light!=0)SubmitLights(gpu,livePages,light,pendingPosition,pendingScreen,pendingCull);
 }
 private void SubmitLights(GpuParticleDevice gpu,IReadOnlyList<GpuParticlePage> livePages,int mode,Vector2 position,Vector2 screen,Matrix cull)
 {
  Matrix inverse=Matrix.Invert(cull);Vector2 a=Vector2.Transform(new Vector2(-600,-600),inverse)+position,b=Vector2.Transform(screen+new Vector2(600),inverse)+position;
  int left=Math.Max(0,(int)(Math.Min(a.X,b.X)/16)-8),top=Math.Max(0,(int)(Math.Min(a.Y,b.Y)/16)-8);
  int right=Math.Min(Main.maxTilesX-1,(int)(Math.Max(a.X,b.X)/16)+8),bottom=Math.Min(Main.maxTilesY-1,(int)(Math.Max(a.Y,b.Y)/16)+8);
  var bounds=new Rectangle(left,top,Math.Max(1,right-left+1),Math.Max(1,bottom-top+1));
  var lights=gpu.ReadLights(livePages,bounds,mode);
  for(int y=0;y<bounds.Height;y++)for(int x=0;x<bounds.Width;x++){var color=lights[y*bounds.Width+x];if(color.X>0 || color.Y>0 || color.Z>0)Lighting.AddLight(left+x,top+y,color.X,color.Y,color.Z);}
 }
 public virtual void Render()=>RenderTexture(ModContent.Request<Texture2D>(Profile.Texture).Value);
 protected void RenderTexture(Texture2D texture)
 {
  if(disposed || Main.dedServ || texture==null || pages.Count==0 && !fork.HasChunks)return;
  // Emission can precede the next update. Initialize new texels without advancing their age.
  bool dirty=false;foreach(var p in pages)dirty|=p.Held>0 && p.HasDirty;
  if(dirty)GpuParticleManager.Execute(gpu=>{foreach(var page in pages)if(page.Held>0 && page.HasDirty)gpu.Simulate(page,Profile.Kernel,Profile.Capture(),Main.screenPosition,new(Main.screenWidth,Main.screenHeight),Main.GameViewMatrix.TransformationMatrix,false);});
  var state=new SpriteBatchState(Main.spriteBatch);if(state.BeginCalled)Main.spriteBatch.End();
  try
  {
   var offset=GpuParticleManager.ConsumeOffset();var transform=Main.GameViewMatrix.NormalizedTransformationmatrix;
   fork.Render(texture,BlendState,SamplerState,transform,offset);
   if(pages.Count>0){var gpu=GpuParticleManager.Device;foreach(var page in pages)if(page.Held>0)gpu.Render(page,texture,BlendState,SamplerState,transform,offset);}
  }
  finally{if(state.BeginCalled)SpriteBatchState.Apply(Main.spriteBatch,in state);}
 }
 public void Clear()
 {
  if(disposed)return;
  GpuParticleManager.FlushPending();
  fork.Clear();
  foreach(var page in pages)
  {
   for(int word=0;word<32;word++){uint active=page.Owned[word]&~page.ReportedDead[word];while(active!=0){int bit=System.Numerics.BitOperations.TrailingZeroCount(active);Profile.Expired(page.Owners[word*32+bit]);GpuParticleManager.Release();active&=active-1;}}
   page.Reset();
  }
 }
 public void Dispose(){if(disposed)return;Clear();disposed=true;fork.Dispose();foreach(var page in pages)page.Dispose();pages.Clear();}
}
