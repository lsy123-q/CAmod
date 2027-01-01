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
public sealed class DragonFireClawParticles : ModSystem,IUpdatable
{
 internal static ParticleBuffer<PrometheusTrailBehavior> Buffer;
 internal static ulong Until;
 internal static ParticleBuffer<PrometheusTrailBehavior> BurstBuffer;
 public override void OnModLoad(){if(Main.dedServ)return;Buffer=new ParticleBuffer<PrometheusTrailBehavior>(30000).SetBlendState(BlendState.AlphaBlend).SetSamplerState(SamplerState.LinearClamp);BurstBuffer=new ParticleBuffer<PrometheusTrailBehavior>(30000).SetBlendState(BlendState.AlphaBlend).SetSamplerState(SamplerState.LinearClamp);ParticleManagerV3.RegisterUpdatable(this);}
 public void Update(){Buffer?.Update();BurstBuffer?.Update();}
 public override void OnWorldUnload(){Until=0;}
 public override void Unload(){if(!Main.dedServ)ParticleManagerV3.UnregisterUpdatable(this);var burst=BurstBuffer;BurstBuffer=null;if(burst!=null)Main.QueueMainThreadAction(()=>burst.Dispose());var buffer=Buffer;Buffer=null;if(buffer!=null)Main.QueueMainThreadAction(()=>buffer.Dispose());}
 public static void Emit(Projectile p,float from,float to){ int count=Math.Clamp(Main.player[p.owner].GetModPlayer<Players.DragonFireScorchPlayer>().DragonFireClawCount,1,15); for(int i=0;i<count;i++) EmitClaw(p,i-(count-1)*.5f,from,to); }
 static void EmitClaw(Projectile p,float claw,float from,float to){
  if(Main.dedServ || Buffer==null)return;
  var s=Main.player[p.owner].GetModPlayer<Players.DragonFireScorchPlayer>();
  float length=Math.Max(1f,p.ai[1])*(Math.Abs(claw)<.01f?1f:Math.Clamp(s.DragonFireSideLengthScale,.01f,3f));
  Vector2 dir=p.ai[0].ToRotationVector2();
  Vector2 normal=new(-dir.Y,dir.X);
  Vector2 Point(float along)=>p.Center+dir*length*(along-.5f)+normal*(claw*s.DragonFireClawSpacing+claw*s.DragonFireClawCurvature*MathF.Pow(Math.Abs(along*2f-1f),Math.Clamp(s.DragonFireCurvaturePower,.01f,10f)));
  int count=Math.Clamp((int)(length/PrometheusMaskSystem.Safe(s.DragonFireLineSpacing,3,.5f,100))+1,2,2000);
  void Add(Vector2 pos,Vector2 vel,float size,int life,float fadePower,bool burst=false){life=Math.Clamp(life,1,300);(burst?BurstBuffer:Buffer).Create(new ParticleInfo(new NVector2(pos.X,pos.Y),new NVector2(vel.X,vel.Y),vel.ToRotation(),new NVector2(PrometheusMaskSystem.Safe(size,5,.001f,200)),Color.White*Math.Clamp(s.DragonFireParticleOpacity,0f,1f),life,PrometheusMaskSystem.Safe(s.DragonFireShrinkPower,1,.01f,10),1f,PrometheusMaskSystem.Safe(fadePower,1,.01f,10),PrometheusMaskSystem.Safe(s.DragonFireDamping,.94f,0,1),0f,1f));Until=Math.Max(Until,Main.GameUpdateCount+(ulong)life+2);}
  for(int i=0;i<count;i++) {
   float along=i/(float)(count-1);
   if(along<from || along>=to && to<1f)continue;
   float distance=MathF.Abs(along*2f-1f);
   float start=PrometheusMaskSystem.Safe(s.DragonFireTaperStart,.5f,0,.9999f);
   float t=Math.Clamp((distance-start)/(1f-start),0f,1f);
   float smooth=t*t*(3f-2f*t);
   float scale=MathHelper.Lerp(1f,PrometheusMaskSystem.Safe(s.DragonFireTipScale,0,0,1),MathF.Pow(smooth,PrometheusMaskSystem.Safe(s.DragonFireTaperPower,1,.01f,10)));
   if(scale>.0001f) Add(Point(along),Vector2.Zero,s.DragonFireLineSize*scale,s.DragonFireLineLifetime,s.DragonFireLineFadePower);
  }
  float min=PrometheusMaskSystem.Safe(s.DragonFireBurstSpeedMin,1,0,100),max=PrometheusMaskSystem.Safe(s.DragonFireBurstSpeedMax,5,min,100);
  int burstCount=Math.Clamp((int)MathF.Round(Math.Clamp(s.DragonFireBurstCount,0,2000)*length/PrometheusMaskSystem.Safe(s.DragonFireBurstReferenceLength,200,1,10000)),0,10000);
  int first=(int)MathF.Round(burstCount*from),last=(int)MathF.Round(burstCount*to);
  for(int i=first;i<last;i++) {
   float along=Main.rand.NextFloat(from,to)*2f-1f;
   float t=MathF.Abs(along);
   float smooth=t*t*(3f-2f*t);
   float scale=MathHelper.Lerp(PrometheusMaskSystem.Safe(s.DragonFireBurstCenterScale,1.5f,0,10),PrometheusMaskSystem.Safe(s.DragonFireBurstTipScale,0,0,10),MathF.Pow(smooth,PrometheusMaskSystem.Safe(s.DragonFireBurstTaperPower,1,.01f,10)));
   if(scale>.0001f)Add(Point((along+1f)*.5f),Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2()*Main.rand.NextFloat(min,max),s.DragonFireBurstSize*scale,s.DragonFireBurstLifetime,s.DragonFireBurstFadePower,true);
  }
 }
}
public class DragonFireClawMetaball : PrometheusMetaball
{
 public override System.Collections.Generic.IEnumerable<Texture2D> Layers { get { var texture=ModContent.Request<Texture2D>("CAmod/Particles/dragonFireLayer").Value; yield return texture; yield return texture; } }

 public override bool AnythingToDraw=>DragonFireClawParticles.Buffer!=null && Main.GameUpdateCount<DragonFireClawParticles.Until;
 public override Color EdgeColor=>Main.LocalPlayer.GetModPlayer<Players.DragonFireScorchPlayer>().DragonFireEdgeColor;
 public override void ClearInstances(){}
 public override void PrepareShaderForTarget(int index){base.PrepareShaderForTarget(index);var shader=ModContent.Request<Effect>("CAmod/Effects/PrometheusMask").Value;var s=Main.LocalPlayer.GetModPlayer<Players.DragonFireScorchPlayer>();var texture=ModContent.Request<Texture2D>("CAmod/Particles/dragonFireLayer").Value;Main.graphics.GraphicsDevice.Textures[1]=texture;Main.graphics.GraphicsDevice.Textures[2]=texture;shader.Parameters["LayerSize"].SetValue(new Vector2(texture.Width,texture.Height));shader.Parameters["NightLayerSize"].SetValue(new Vector2(texture.Width,texture.Height));shader.Parameters["NightBlend"].SetValue(0f);shader.Parameters["DaySaturation"].SetValue(1f);shader.Parameters["LayerTint"].SetValue(s.DragonFireMaskColor.ToVector4());shader.Parameters["EdgeTint"].SetValue(s.DragonFireEdgeColor.ToVector4());shader.Parameters["DayAdditiveEdgeTint"].SetValue(s.DragonFireEdgeColor.ToVector4());shader.Parameters["NightAdditiveEdgeTint"].SetValue(s.DragonFireEdgeColor.ToVector4());shader.Parameters["OuterEdgeTint"].SetValue(s.DragonFireEdgeColor.ToVector4());shader.CurrentTechnique.Passes[0].Apply();}
 protected virtual ParticleBuffer<PrometheusTrailBehavior> RenderBuffer=>DragonFireClawParticles.Buffer;
 public override void DrawInstances(){var state=new SpriteBatchState(Main.spriteBatch);if(state.BeginCalled)Main.spriteBatch.End();try{ParticleManagerV3.InstancedParticleEffect.UseOffScreenRange=false;RenderBuffer?.Render();}finally{if(state.BeginCalled)SpriteBatchState.Apply(Main.spriteBatch,in state);}}
}

// Separate metaball instance owns its own render targets and edge extraction.
public sealed class DragonFireBurstMetaball : DragonFireClawMetaball
{
 protected override ParticleBuffer<PrometheusTrailBehavior> RenderBuffer=>DragonFireClawParticles.BurstBuffer;
}
