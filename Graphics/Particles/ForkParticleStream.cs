using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using CAmod.Players;
namespace CAmod.Graphics.Particles;
// Direct Fork lifecycle: pooled 512-seed chunks, append-only Discard/NoOverwrite upload,
// elapsed-time vertex evaluation, whole-chunk retirement. CPU handles expiry events only.
internal sealed class ForkParticleStream<TProfile>:IDisposable where TProfile:GpuParticleProfile,new()
{
 private readonly TProfile profile;
 private readonly List<ForkParticleChunk> chunks=new();
 private readonly Stack<ForkParticleChunk> free=new();
 private readonly Dictionary<int,ForkParticleChunk> open=new();
 private readonly PriorityQueue<(ForkParticleChunk Chunk,int Slot,int Generation),double> deaths=new();
 private readonly Vector4[] rateSamples;
 private readonly Vector4[] rateRow=new Vector4[256];
 private Texture2D rateHistory;
 private uint rateDirty;
 private bool rateUploaded;
 private long step;
 private double lifeClock,rateClock;
 private GpuProfileFrame frame;
 internal bool HasChunks=>chunks.Count>0;
 internal int ResidentChunkCount=>chunks.Count;
 internal ForkParticleStream(TProfile profile){this.profile=profile;if(profile.Kernel==12)rateSamples=new Vector4[8192];}
 internal static bool CanRender(GpuParticleSpawn spawn,int kernel)=>kernel!=9 && !(kernel==4 && spawn.Data.Length>1 && spawn.Data[1]==1);
 private static int LifeStep(int kernel,GpuProfileFrame frame)=>kernel==0 || kernel==1 || kernel==7 || kernel==8 || kernel==10 || kernel==11?frame.LifeSteps:1;
 private bool CaptureOwner(ForkParticleChunk chunk)
 {
  if(profile.Kernel!=11 || chunk.Owner<0)return true;
  if(chunk.Owner>=Main.maxPlayers)return false;
  var player=Main.player[chunk.Owner];if(!player.active || player.dead)return false;
  chunk.PreviousOwnerPosition=chunk.OwnerPosition;chunk.PreviousOrbit0=chunk.Orbit0;chunk.PreviousOrbit1=chunk.Orbit1;
  chunk.OwnerPosition=new(player.Center.X,player.Center.Y,1,1);
  var s=player.GetModPlayer<UnlimitedPlayer>();
  chunk.Orbit0=new(s.SpiralTurns,s.SpiralEasePower,s.SpiralRiseSpeed,s.SpiralRadialGrowth);
  chunk.Orbit1=new(s.SpiralAngularMultiplier,s.SpiralFadeInFraction,s.SpiralEndScale,s.SpiralStretch);
  return true;
 }
 internal void Create(GpuParticleSpawn spawn)
 {
  int owner=profile.Kernel==11 || profile.Kernel<=1?profile.OwnerOf(spawn):-1;
  open.TryGetValue(owner,out var chunk);
  if(chunk==null || chunk.Window.Count>=ForkParticleChunk.Capacity || step-chunk.Window.Epoch>30 || profile.Kernel<=1 && chunk.Drag<.125 || chunk.Alive==0 && step>chunk.RetireAfter)
  {
   chunk=free.Count>0?free.Pop():new ForkParticleChunk();chunk.Reset(step,owner);CaptureOwner(chunk);
   chunks.Add(chunk);open[owner]=chunk;
  }
  int slot=chunk.Window.Count;
  chunk.Seeds[slot]=ForkParticleSeed.Create(spawn,chunk,rateClock,step);
  chunk.Owners[slot]=profile.OwnerOf(spawn);chunk.Reported[slot]=false;chunk.Alive++;
  chunk.Window.Append(step,spawn.Time);
  double death=profile.Kernel==12?rateClock+spawn.Duration-(spawn.Data.Length>4?spawn.Data[4]:0):lifeClock+spawn.Time;
  chunk.DeathClock=Math.Max(chunk.DeathClock,death);
  if(profile.TracksExpiry)deaths.Enqueue((chunk,slot,chunk.Generation),death);
 }
 private void Report(ForkParticleChunk chunk,int slot)
 {
  if(chunk.Reported[slot])return;
  chunk.Reported[slot]=true;profile.Expired(chunk.Owners[slot]);chunk.Alive--;
  if(chunk.Alive==0)chunk.RetireAfter=step;
 }
 private void Retire(int index)
 {
  var chunk=chunks[index];
  if(profile.TracksExpiry)for(int i=0;i<chunk.Window.Count;i++)Report(chunk,i);
  GpuParticleManager.Release(chunk.Window.Count);
  if(open.TryGetValue(chunk.Owner,out var current) && ReferenceEquals(current,chunk))open.Remove(chunk.Owner);
  chunks.RemoveAt(index);free.Push(chunk);
 }
 internal void Update(GpuProfileFrame next)
 {
  frame=next;step++;int lifeStep=LifeStep(profile.Kernel,next);lifeClock+=lifeStep;rateClock+=next.Rate;
  if(rateSamples!=null){int slot=(int)(step%8192);rateSamples[slot]=new((float)rateClock,0,0,0);rateDirty|=1u<<(slot/256);}
  foreach(var chunk in chunks)
  {
   CaptureOwner(chunk);chunk.Advance(lifeStep,profile.Kernel<=1?next.MotionRate:1f);
  }
  double clock=profile.Kernel==12?rateClock:lifeClock;
  while(deaths.TryPeek(out var entry,out double death) && death<=clock)
  {
   deaths.Dequeue();if(entry.Generation==entry.Chunk.Generation)Report(entry.Chunk,entry.Slot);
  }
  for(int i=chunks.Count-1;i>=0;i--)
  {
   var chunk=chunks[i];bool ownerDead=profile.Kernel==11 && chunk.Owner>=0 && (chunk.Owner>=Main.maxPlayers || !Main.player[chunk.Owner].active || Main.player[chunk.Owner].dead);
   if(ownerDead || (!profile.TracksExpiry?clock>chunk.DeathClock:chunk.Alive==0 && chunk.RetireAfter<step)){Retire(i);continue;}
   SubmitOriginalLights(chunk);
  }
 }
 private void SubmitOriginalLights(ForkParticleChunk chunk)
 {
  // Terraria lighting is CPU-owned. Query the same analytic position; never read GPU pixels.
  bool blood=profile.Kernel==2 && frame.BloodLight;
  if(!blood && profile.Kernel!=3 && profile.Kernel!=4)return;
  for(int i=0;i<chunk.Window.Count;i++)
  {
   var s=chunk.Seeds[i];float n=chunk.Steps-s.Birth.X;if(n<1)continue;
   float before=(float)chunk.Life-s.Birth.Y-chunk.LastLifeStep,remaining=s.Birth.W-before;
   if(remaining<=0)continue;
   float travel=(float)((1-Math.Pow(.94,n))/.06);
   Vector2 position=new(s.PV.X+s.PV.Z*travel,s.PV.Y+s.PV.W*travel);
   Color color=blood?new Color(166,5,5):s.Color*MathHelper.Clamp(remaining/Math.Max(1,s.SR.W),0,1);
   if(blood)Lighting.AddLight(position,.65f,.02f,.02f);
   else Lighting.AddLight(position,color.ToVector3());
  }
 }
 private void PrepareRateHistory(GraphicsDevice device)
 {
  if(rateSamples==null)return;
  if(rateHistory==null || rateHistory.IsDisposed){rateHistory=new Texture2D(device,256,32,false,SurfaceFormat.Vector4);rateUploaded=false;}
  if(!rateUploaded){rateHistory.SetData(rateSamples);rateUploaded=true;rateDirty=0;return;}
  for(int row=0;row<32;row++)if((rateDirty&(1u<<row))!=0)
  {
   Array.Copy(rateSamples,row*256,rateRow,0,256);rateHistory.SetData(0,new Rectangle(0,row,256,1),rateRow,0,256);
  }
  rateDirty=0;
 }
 internal void Render(Texture2D texture,BlendState blend,SamplerState sampler,Matrix transform,Vector2 offset)
 {
  if(chunks.Count==0)return;
  GpuParticleManager.ExecuteGraphics(()=>
  {
   PrepareRateHistory(Main.graphics.GraphicsDevice);
   var device=GpuParticleManager.ForkDevice;
   foreach(var chunk in chunks)
   {
    FireParticlePalette? palette=null;
    if(profile.Kernel<=1 && chunk.Owner>=0 && chunk.Owner<Main.maxPlayers)
    {
     var v=Main.player[chunk.Owner].GetModPlayer<PyromancerPlayer>();
     palette=new FireParticlePalette(v.BrandParticleHotColor,v.BrandParticleWarmColor,v.BrandParticleFlameColor,
         v.BrandParticleSmokeColor,v.BrandParticleDimColor,v.BrandParticleEndColor,
         float.IsFinite(v.BrandParticleAlpha)?Math.Clamp(v.BrandParticleAlpha,0f,1f):1f);
    }
    device.Render(chunk,profile.Kernel,frame,texture,blend,sampler,transform,offset,(float)rateClock,step,rateHistory,palette);
   }
  });
 }
 internal void Clear()
 {
  deaths.Clear();for(int i=chunks.Count-1;i>=0;i--)Retire(i);open.Clear();
  step=0;lifeClock=rateClock=0;rateDirty=0;rateUploaded=false;if(rateSamples!=null)Array.Clear(rateSamples);
 }
 public void Dispose(){Clear();foreach(var chunk in free)chunk.Dispose();free.Clear();rateHistory?.Dispose();}
}
