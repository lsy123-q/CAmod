using System;
using System.Collections.Generic;
using CAmod.Graphics.Rendering;
using CAmod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
namespace CAmod.Graphics.Particles;
public sealed class GpuParticleManager:ModSystem
{
 private static readonly List<IGpuParticleBuffer> buffers=new();
 private static readonly List<IGpuUpdatable> updates=new();
 private static readonly Dictionary<Layer,List<IGpuRenderable>> draws=new();
 private static GpuParticleDevice gpu;
 private static Effect simulation,draw,alive;
 public static int ActiveParticles=>GpuParticleBudget.Active;
 public static bool UseOffScreenRange;
 private static ulong ownerTick=ulong.MaxValue;
 private static readonly Vector4[] ownerData=new Vector4[256],orbit0=new Vector4[256],orbit1=new Vector4[256];
 public override bool IsLoadingEnabled(Mod mod)=>!Main.dedServ;
 public override void Load(){foreach(Layer layer in Enum.GetValues<Layer>())DrawHooks.Hook(layer,RenderLayer);}
 public override void PostSetupContent()
 {
  simulation=ModContent.Request<Effect>("CAmod/Effects/GpuParticles/Simulation",AssetRequestMode.ImmediateLoad).Value;
  draw=ModContent.Request<Effect>("CAmod/Effects/GpuParticles/Draw",AssetRequestMode.ImmediateLoad).Value;
  alive=ModContent.Request<Effect>("CAmod/Effects/GpuParticles/Alive",AssetRequestMode.ImmediateLoad).Value;
 }
 internal static bool Reserve()=>!Main.dedServ && GpuParticleBudget.TryReserve(ModContent.GetInstance<Configs.GpuParticleConfig>().ParticleLimit);
 internal static void Release()=>GpuParticleBudget.Release();
 internal static void Register(IGpuParticleBuffer buffer)=>buffers.Add(buffer);
 public static void RegisterUpdatable(IGpuUpdatable value){if(!Main.dedServ && !updates.Contains(value))updates.Add(value);}
 public static void UnregisterUpdatable(IGpuUpdatable value)=>updates.Remove(value);
 public static void RegisterRenderable(Layer layer,IGpuRenderable value){if(Main.dedServ)return;if(!draws.TryGetValue(layer,out var list))draws[layer]=list=new();if(!list.Contains(value))list.Add(value);}
 public static void UnregisterRenderable(Layer layer,IGpuRenderable value){if(draws.TryGetValue(layer,out var list))list.Remove(value);}
 public override void PostUpdateDusts(){if(Main.gamePaused)return;foreach(var update in updates)update.Update();}
 private void RenderLayer(Layer layer)
 {
  if(!draws.TryGetValue(layer,out var list))return;
  var state=new SpriteBatchState(Main.spriteBatch);if(state.BeginCalled)Main.spriteBatch.End();
  try{foreach(var render in list){if(layer==Layer.BeforeWater)UseOffScreenRange=true;render.Render();}}
  finally{if(state.BeginCalled)SpriteBatchState.Apply(Main.spriteBatch,in state);}
 }
 internal static GpuParticleDevice Device
 {
  get
  {
   gpu??=new GpuParticleDevice(Main.graphics.GraphicsDevice,simulation,draw,alive);
   if(ownerTick!=Main.GameUpdateCount)
   {
    ownerTick=Main.GameUpdateCount;
    for(int i=0;i<256;i++)
    {
     if(i>=Main.maxPlayers){ownerData[i]=orbit0[i]=orbit1[i]=Vector4.Zero;continue;}
     var p=Main.player[i];ownerData[i]=new(p.Center.X,p.Center.Y,p.active && !p.dead?1:0,p.gravDir);
     if(!p.active){orbit0[i]=orbit1[i]=Vector4.Zero;continue;}
     var s=p.GetModPlayer<UnlimitedPlayer>();orbit0[i]=new(s.SpiralTurns,s.SpiralEasePower,s.SpiralRiseSpeed,s.SpiralRadialGrowth);
     orbit1[i]=new(s.SpiralAngularMultiplier,s.SpiralFadeInFraction,s.SpiralEndScale,s.SpiralStretch);
    }
    gpu.SetOwners(ownerData,orbit0,orbit1);
   }
   return gpu;
  }
 }
 internal static void Execute(Action<GpuParticleDevice> operation)
 {
  if(!Terraria.Program.IsMainThread){Main.QueueMainThreadAction(()=>Execute(operation));return;}
  var device=Main.graphics.GraphicsDevice;var batch=Main.spriteBatch;var snapshot=new SpriteBatchState(batch);
  if(snapshot.BeginCalled)batch.End();
  var targets=device.GetRenderTargets();var viewport=device.Viewport;
  var oldBlend=device.BlendState;var oldDepth=device.DepthStencilState;var oldRaster=device.RasterizerState;
  var oldIndices=device.Indices;var oldVertices=device.GetVertexBuffers();
  var textures=new Texture[16];var samplers=new SamplerState[16];var vertexTextures=new Texture[4];var vertexSamplers=new SamplerState[4];
  for(int i=0;i<16;i++){textures[i]=device.Textures[i];samplers[i]=device.SamplerStates[i];}
  for(int i=0;i<4;i++){vertexTextures[i]=device.VertexTextures[i];vertexSamplers[i]=device.VertexSamplerStates[i];}
  try{operation(Device);}
  finally
  {
   for(int i=0;i<16;i++)device.Textures[i]=null;for(int i=0;i<4;i++)device.VertexTextures[i]=null;
   device.SetRenderTargets(targets);device.Viewport=viewport;device.SetVertexBuffers(oldVertices);device.Indices=oldIndices;
   device.BlendState=oldBlend;device.DepthStencilState=oldDepth;device.RasterizerState=oldRaster;
   for(int i=0;i<16;i++){device.Textures[i]=textures[i];device.SamplerStates[i]=samplers[i];}
   for(int i=0;i<4;i++){device.VertexTextures[i]=vertexTextures[i];device.VertexSamplerStates[i]=vertexSamplers[i];}
   if(snapshot.BeginCalled)SpriteBatchState.Apply(batch,in snapshot);
  }
 }
 internal static Vector2 ConsumeOffset(){Vector2 result=-Main.screenPosition;if(UseOffScreenRange)result+=new Vector2(Main.offScreenRange);UseOffScreenRange=false;return result;}
 public override void OnWorldUnload(){foreach(var b in buffers)b.Clear();GpuParticleBudget.Reset();ownerTick=ulong.MaxValue;}
 public override void Unload()
 {
  foreach(Layer layer in Enum.GetValues<Layer>())DrawHooks.UnHook(layer,RenderLayer);
  var old=buffers.ToArray();buffers.Clear();updates.Clear();draws.Clear();
  Main.QueueMainThreadAction(()=>{foreach(var b in old)b.Dispose();gpu?.Dispose();gpu=null;});GpuParticleBudget.Reset();
 }
}
