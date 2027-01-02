using System;
using Microsoft.Xna.Framework;
namespace CAmod.Graphics.Particles;
internal static class ParticleInterpolation
{
 // Only the velocity segment ending at the current center is eligible. A position jump
 // never adds distance or connects the old location to the new location.
 internal static Vector2 FromVelocity(Vector2 center,Vector2 velocity,float spacing,int limit,ref float remainder,out int count)
 {
  if(!float.IsFinite(spacing) || spacing<=0)spacing=2.5f;
  if(!float.IsFinite(remainder) || remainder<0)remainder=0;
  remainder%=spacing;
  float distance=velocity.Length();
  if(!float.IsFinite(velocity.X) || !float.IsFinite(velocity.Y) || !float.IsFinite(distance))
  {velocity=Vector2.Zero;distance=0;}
  float total=distance+remainder;
  count=(int)Math.Min(Math.Max(0,limit),MathF.Floor(total/spacing));
  remainder=total%spacing;
  return center-velocity;
 }
}
