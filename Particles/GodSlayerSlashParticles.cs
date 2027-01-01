using CAmod.Internal.ParticleLibrary.Core.V3.Particles;
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using CAmod.Internal.ParticleLibrary.Core;
using CAmod.Internal.ParticleLibrary.Core.V3;
using CAmod.Internal.ParticleLibrary.Core.V3.Interfaces;
using CAmod.Internal.ParticleLibrary.Utilities;
using NVector2=System.Numerics.Vector2;
namespace CAmod.Particles;
public sealed class GodSlayerSlashParticles : ModSystem,IUpdatable
{
 internal static ParticleBuffer<PrometheusTrailBehavior> Buffer;
 internal static ulong Until;
 public override void OnModLoad(){if(Main.dedServ)return;Buffer=new ParticleBuffer<PrometheusTrailBehavior>(30000).SetBlendState(BlendState.AlphaBlend).SetSamplerState(SamplerState.LinearClamp);ParticleManagerV3.RegisterUpdatable(this);}
 public void Update()=>Buffer?.Update();
 public override void OnWorldUnload(){Until=0;}
 public override void Unload(){if(!Main.dedServ)ParticleManagerV3.UnregisterUpdatable(this);var buffer=Buffer;Buffer=null;if(buffer!=null)Main.QueueMainThreadAction(()=>buffer.Dispose());}
 public static void Emit(Projectile p){
  if(Main.dedServ || Buffer==null)return;
  var s=Main.player[p.owner].GetModPlayer<Players.GodSlayerScorchPlayer>();
  float length=Math.Max(1f,p.ai[1]);
  Vector2 dir=p.ai[0].ToRotationVector2();
  int count=Math.Clamp((int)(length/PrometheusMaskSystem.Safe(s.GodSlayerLineSpacing,3,.5f,100))+1,2,2000);
  void Add(Vector2 pos,Vector2 vel,float size,int life,float fadePower){life=Math.Clamp(life,1,300);Buffer.Create(new ParticleInfo(new NVector2(pos.X,pos.Y),new NVector2(vel.X,vel.Y),vel.ToRotation(),new NVector2(PrometheusMaskSystem.Safe(size,5,.001f,200)),Color.White,life,PrometheusMaskSystem.Safe(s.GodSlayerShrinkPower,1,.01f,10),1f,PrometheusMaskSystem.Safe(fadePower,1,.01f,10),PrometheusMaskSystem.Safe(s.GodSlayerDamping,.94f,0,1),0f,1f));Until=Math.Max(Until,Main.GameUpdateCount+(ulong)life+2);}
  for(int i=0;i<count;i++) {
   float along=i/(float)(count-1);
   float distance=MathF.Abs(along*2f-1f);
   float start=PrometheusMaskSystem.Safe(s.GodSlayerTaperStart,.5f,0,.9999f);
   float t=Math.Clamp((distance-start)/(1f-start),0f,1f);
   float smooth=t*t*(3f-2f*t);
   float scale=MathHelper.Lerp(1f,PrometheusMaskSystem.Safe(s.GodSlayerTipScale,0,0,1),MathF.Pow(smooth,PrometheusMaskSystem.Safe(s.GodSlayerTaperPower,1,.01f,10)));
   if(scale>.0001f) Add(p.Center+dir*length*(along-.5f),Vector2.Zero,s.GodSlayerLineSize*scale,s.GodSlayerLineLifetime,s.GodSlayerLineFadePower);
  }
  float min=PrometheusMaskSystem.Safe(s.GodSlayerBurstSpeedMin,1,0,100),max=PrometheusMaskSystem.Safe(s.GodSlayerBurstSpeedMax,5,min,100);
  int burstCount=Math.Clamp((int)MathF.Round(Math.Clamp(s.GodSlayerBurstCount,0,2000)*length/PrometheusMaskSystem.Safe(s.GodSlayerBurstReferenceLength,200,1,10000)),0,10000);
  for(int i=0;i<burstCount;i++) {
   float along=Main.rand.NextFloat(-1f,1f);
   float t=MathF.Abs(along);
   float smooth=t*t*(3f-2f*t);
   float scale=MathHelper.Lerp(PrometheusMaskSystem.Safe(s.GodSlayerBurstCenterScale,1.5f,0,10),PrometheusMaskSystem.Safe(s.GodSlayerBurstTipScale,0,0,10),MathF.Pow(smooth,PrometheusMaskSystem.Safe(s.GodSlayerBurstTaperPower,1,.01f,10)));
   if(scale>.0001f)Add(p.Center+dir*(along*length*.5f),Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2()*Main.rand.NextFloat(min,max),s.GodSlayerBurstSize*scale,s.GodSlayerBurstLifetime,s.GodSlayerBurstFadePower);
  }
 }
}
public sealed class GodSlayerSlashMetaball : PrometheusMetaball
{
 public override System.Collections.Generic.IEnumerable<Texture2D> Layers { get { var texture=ModContent.Request<Texture2D>("CAmod/Particles/godslayerLayer").Value; yield return texture; yield return texture; } }

 public override bool AnythingToDraw=>GodSlayerSlashParticles.Buffer!=null && Main.GameUpdateCount<GodSlayerSlashParticles.Until;
 public override Color EdgeColor=>Main.LocalPlayer.GetModPlayer<Players.GodSlayerScorchPlayer>().GodSlayerEdgeColor;
 public override void ClearInstances(){}
 public override void PrepareShaderForTarget(int index){base.PrepareShaderForTarget(index);var shader=ModContent.Request<Effect>("CAmod/Effects/PrometheusMask").Value;var s=Main.LocalPlayer.GetModPlayer<Players.GodSlayerScorchPlayer>();var texture=ModContent.Request<Texture2D>("CAmod/Particles/godslayerLayer").Value;Main.graphics.GraphicsDevice.Textures[1]=texture;Main.graphics.GraphicsDevice.Textures[2]=texture;shader.Parameters["LayerSize"].SetValue(new Vector2(texture.Width,texture.Height));shader.Parameters["NightLayerSize"].SetValue(new Vector2(texture.Width,texture.Height));shader.Parameters["NightBlend"].SetValue(0f);shader.Parameters["DaySaturation"].SetValue(1f);shader.Parameters["LayerTint"].SetValue(s.GodSlayerMaskColor.ToVector4());shader.Parameters["EdgeTint"].SetValue(s.GodSlayerEdgeColor.ToVector4());shader.Parameters["DayAdditiveEdgeTint"].SetValue(s.GodSlayerEdgeColor.ToVector4());shader.Parameters["NightAdditiveEdgeTint"].SetValue(s.GodSlayerEdgeColor.ToVector4());shader.Parameters["OuterEdgeTint"].SetValue(s.GodSlayerEdgeColor.ToVector4());shader.CurrentTechnique.Passes[0].Apply();}
 public override void DrawInstances(){var state=new SpriteBatchState(Main.spriteBatch);if(state.BeginCalled)Main.spriteBatch.End();try{ParticleManagerV3.InstancedParticleEffect.UseOffScreenRange=false;GodSlayerSlashParticles.Buffer?.Render();}finally{if(state.BeginCalled)SpriteBatchState.Apply(Main.spriteBatch,in state);}}
}
