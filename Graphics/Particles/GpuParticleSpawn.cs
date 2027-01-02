using System;
using Microsoft.Xna.Framework;
using NVector2=System.Numerics.Vector2;
namespace CAmod.Graphics.Particles;
// CPU spawn command only; mutable simulation state is held in GPU textures.
public struct GpuParticleSpawn
{
 public NVector2 Position,Velocity,Scale;
 public float Rotation,Depth;
 public Color Color;
 public int Time;
 public readonly NVector2 InitialScale;
 public readonly Color InitialColor;
 public readonly int Duration;
 public readonly float[] Data;
 internal Vector3 Auxiliary;
 public GpuParticleSpawn(NVector2 position,NVector2 velocity,float rotation,NVector2 scale,Color color,int duration,params float[] data)
  :this(position,velocity,rotation,scale,1f,color,duration,data){}
 public GpuParticleSpawn(NVector2 position,NVector2 velocity,float rotation,NVector2 scale,float? depth,Color color,int duration,params float[] data)
 {
  Position=position;Velocity=velocity;Rotation=rotation;Scale=InitialScale=scale;Depth=depth??1;
  Color=InitialColor=color;Time=Duration=duration;Data=data??Array.Empty<float>();Auxiliary=Vector3.Zero;
 }
}
public interface IGpuUpdatable {void Update();}
public interface IGpuRenderable {void Render();}
internal interface IGpuParticleBuffer:IDisposable {void Clear();}
public readonly record struct GpuProfileFrame(bool Clear,int LifeSteps,float MotionRate,float Rate,float BloodDuration,bool BloodLight);
public abstract class GpuParticleProfile
{
 public abstract int Kernel {get;}
 public abstract string Texture {get;}
 public virtual void Initialize(ref GpuParticleSpawn spawn){}
 public virtual void Expired(int owner){}
 public virtual bool TracksExpiry=>false;
 public virtual int OwnerOf(GpuParticleSpawn spawn)=>-1;
 public virtual GpuProfileFrame Capture()=>new(false,1,1,1,1,false);
}
