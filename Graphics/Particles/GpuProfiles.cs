using System;
using CAmod.Particles;
using CAmod.Players;
using Microsoft.Xna.Framework;
using Terraria;
namespace CAmod.Graphics.Particles;
// Profiles contain spawn-time initialization, counters and per-update uniforms only.
// All per-particle movement/shape/color equations are in Effects/GpuParticles/Simulation.fx.
public class FireProfile:GpuParticleProfile
{
 public override int Kernel=>0;public override string Texture=>"CAmod/Particles/Fire1";
 internal const float PaletteOwnerTag=17413f;
 public override int OwnerOf(GpuParticleSpawn s)=>s.Data.Length==2 && s.Data[1]==PaletteOwnerTag
     && s.Data[0]>=0 && s.Data[0]<Main.maxPlayers?(int)s.Data[0]:-1;
 public override void Initialize(ref GpuParticleSpawn s){if(s.Time>0)FireParticleSystem.ParticleCreated();}
 public override bool TracksExpiry=>true;
 public override void Expired(int owner)=>FireParticleSystem.ParticleExpired();
 public override GpuProfileFrame Capture(){FireParticleSystem.PrepareUpdate();return new(false,FireParticleSystem.LifetimeSteps,FireParticleSystem.TimeAcceleration,1,1,false);}
}
public class Fire2Profile:FireProfile{public override string Texture=>"CAmod/Particles/Fire2";}
public class Fire3Profile:FireProfile{public override string Texture=>"CAmod/Particles/Fire3";}
public class AdditiveFireProfile:FireProfile{public override int Kernel=>1;}
public class AdditiveFire2Profile:AdditiveFireProfile{public override string Texture=>"CAmod/Particles/Fire2";}
public class AdditiveFire3Profile:AdditiveFireProfile{public override string Texture=>"CAmod/Particles/Fire3";}
public class BloodProfile:GpuParticleProfile
{
 private float sharedDuration=1;private bool sharedLight;
 public override int Kernel=>2;public override string Texture=>"CAmod/Particles/blood";
 public override void Initialize(ref GpuParticleSpawn s){float factor=Main.rand.NextFloat(.8f,1.33f);s.Scale*=factor;sharedDuration=(int)(s.Duration*factor);s.Time=(int)sharedDuration;sharedLight=Main.rand.NextBool(25);}
 public override GpuProfileFrame Capture()=>new(false,1,1,1,sharedDuration,sharedLight);
}
public class CosmicProfile:GpuParticleProfile{public override int Kernel=>3;public override string Texture=>"CAmod/Particles/Star";}
public class YharonBeamStarProfile:CosmicProfile{public override GpuProfileFrame Capture()=>new(YharonBeamStarSystem.Clearing,1,1,1,1,false);}
public class LumenHitProfile:CosmicProfile
{
 public override int Kernel=>4;public override int OwnerOf(GpuParticleSpawn s)=>(int)s.Data[0];
 public override void Initialize(ref GpuParticleSpawn s)=>LumenHitParticleSystem.Created((int)s.Data[0]);
 public override bool TracksExpiry=>true;
 public override void Expired(int owner)=>LumenHitParticleSystem.Expired(owner);
 public override GpuProfileFrame Capture()=>new(LumenHitParticleSystem.Clearing,1,1,1,1,false);
}
public class FlameWardProfile:GpuParticleProfile
{
 public override int Kernel=>5;public override string Texture=>"CAmod/Particles/Star";
 public override void Initialize(ref GpuParticleSpawn s){float angle=MathF.Atan2(s.Velocity.Y,s.Velocity.X),radius=Math.Max(1,s.Velocity.Length()*2);s.Data[0]=s.Position.X-MathF.Cos(angle)*radius;s.Data[1]=s.Position.Y-MathF.Sin(angle)*radius;s.Data[2]=angle;s.Data[3]=radius;s.Auxiliary=new(s.Data[1],0,0);}
}
public class TrailProfile:GpuParticleProfile
{
 public override int Kernel=>6;public override string Texture=>"CalamityMod/ExtraTextures/BasicCircle";
 public override GpuProfileFrame Capture()=>new(PrometheusMaskSystem.Clearing,1,1,1,1,false);
}
public class BloodOrbProfile:GpuParticleProfile
{
 public override int Kernel=>7;public override string Texture=>"CalamityMod/ExtraTextures/BasicCircle";
 public override void Initialize(ref GpuParticleSpawn s){BloodOrbMaskSystem.ParticleCreated();s.Color=Color.White;}
 public override bool TracksExpiry=>true;
 public override void Expired(int owner)=>BloodOrbMaskSystem.ParticleExpired();
 public override GpuProfileFrame Capture()=>new(BloodOrbMaskSystem.Clearing,BloodOrbMaskSystem.LifetimeSteps,1,1,1,false);
}
public class UnlimitedMaskProfile:GpuParticleProfile
{
 public override int Kernel=>8;public override string Texture=>"CalamityMod/ExtraTextures/BasicCircle";
 public override void Initialize(ref GpuParticleSpawn s){UnlimitedMaskSystem.ParticleCreated();s.Color=Color.White;}
 public override bool TracksExpiry=>true;
 public override void Expired(int owner)=>UnlimitedMaskSystem.ParticleExpired();
 public override GpuProfileFrame Capture()=>new(UnlimitedMaskSystem.Clearing,UnlimitedMaskSystem.LifetimeSteps,1,1,1,false);
}
public class LeafRecoveryProfile:GpuParticleProfile
{
 public override int Kernel=>9;public override string Texture=>"CalamityMod/ExtraTextures/BasicCircle";
 internal static float OpacityAt(float start,float target,float age,float ticks)=>MathHelper.Lerp(start,target,ticks<=0?1:MathHelper.Clamp(age/ticks,0,1));
 public override int OwnerOf(GpuParticleSpawn s)=>(int)s.Data[0];
 public override void Initialize(ref GpuParticleSpawn s){LeafRecoveryMaskSystem.ParticleCreated();s.Color=Color.White*OpacityAt(s.Data[7],s.Data[6],0,s.Data[8]);s.Auxiliary=new(s.Data[9],s.Data[10],0);}
 public override bool TracksExpiry=>true;
 public override void Expired(int owner)=>LeafRecoveryMaskSystem.ParticleExpired();
 public override GpuProfileFrame Capture()=>new(LeafRecoveryMaskSystem.Clearing,LeafRecoveryMaskSystem.LifetimeSteps,1,1,1,false);
}
public class BrimstoneTomeProfile:GpuParticleProfile
{
 public override int Kernel=>10;public override string Texture=>"CalamityMod/ExtraTextures/BasicCircle";
 public override void Initialize(ref GpuParticleSpawn s){BrimstoneTomeMaskSystem.ParticleCreated();if(s.Data.Length>=13)s.Auxiliary=new(s.Data[1],0,0);}
 public override bool TracksExpiry=>true;
 public override void Expired(int owner)=>BrimstoneTomeMaskSystem.ParticleExpired();
 public override GpuProfileFrame Capture()=>new(BrimstoneTomeMaskSystem.Clearing,BrimstoneTomeMaskSystem.LifetimeSteps,1,1,1,false);
}
public class UnlimitedSpiralProfile:GpuParticleProfile
{
 public override int Kernel=>11;public override string Texture=>"CalamityMod/ExtraTextures/BasicCircle";
 public override int OwnerOf(GpuParticleSpawn s)=>(int)s.Data[5];
 public override void Initialize(ref GpuParticleSpawn s)
 {
  UnlimitedMaskSystem.ParticleCreated();var owner=Main.player[Math.Clamp((int)s.Data[5],0,Main.maxPlayers-1)];var settings=owner.GetModPlayer<UnlimitedPlayer>();
  float x=s.Position.X-owner.Center.X,y=s.Position.Y-owner.Center.Y,angle=MathF.Atan2(s.Velocity.Y,s.Velocity.X);
  float radius=Math.Max(settings.SpiralRadiusMin,s.Velocity.Length()*settings.SpiralRadiusMultiplier);
  s.Data[0]=x-MathF.Cos(angle)*radius;s.Data[1]=y-MathF.Sin(angle)*radius;s.Data[2]=angle;s.Data[3]=radius;s.Data[6]=x;s.Data[7]=y;
  s.Auxiliary=new(s.Data[1],owner.Center.X,owner.Center.Y);s.Color=Color.White;
 }
 public override bool TracksExpiry=>true;
 public override void Expired(int owner)=>UnlimitedMaskSystem.ParticleExpired();
 public override GpuProfileFrame Capture()=>new(UnlimitedMaskSystem.Clearing,UnlimitedMaskSystem.LifetimeSteps,1,1,1,false);
}
public class LazharWarbannerProfile:GpuParticleProfile
{
 public override int Kernel=>12;public override string Texture=>"CalamityMod/Particles/SmallBloom";
 public override void Initialize(ref GpuParticleSpawn s){LazharWarbannerGpuSystem.LiveCount++;s.Auxiliary=new(s.Data[0],s.Data[1],s.Data[4]);}
 public override bool TracksExpiry=>true;
 public override void Expired(int owner)=>LazharWarbannerGpuSystem.LiveCount=Math.Max(0,LazharWarbannerGpuSystem.LiveCount-1);
 public override GpuProfileFrame Capture()=>new(LazharWarbannerGpuSystem.Clearing,1,1,LazharWarbannerGpuSystem.LifetimeRate,1,false);
}


