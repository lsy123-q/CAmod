using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace CAmod.Graphics.Particles;
// Fork chunk pooling, append-only upload and whole-chunk retirement. No mutable GPU state.
internal sealed class ForkParticleChunk:IDisposable
{
 internal const int Capacity=512;
 internal readonly ForkParticleSeed[] Seeds=new ForkParticleSeed[Capacity];
 internal readonly bool[] Reported=new bool[Capacity];
 internal readonly int[] Owners=new int[Capacity];
 internal ForkLifetimeWindow Window;
 internal DynamicVertexBuffer Buffer;
 internal int Generation,Alive,Owner=-1,Steps,LastLifeStep,PreviousLifeStep;
 internal long RetireAfter;
 internal double DeathClock;
 internal double Life,Drag=1,Travel,Rise,PreviousRise;
 internal Vector4 OwnerPosition,PreviousOwnerPosition,Orbit0,Orbit1,PreviousOrbit0,PreviousOrbit1;
 internal void Reset(long epoch,int owner)
 {
  Window.Reset(epoch);Generation++;Alive=Steps=LastLifeStep=PreviousLifeStep=0;RetireAfter=long.MaxValue;DeathClock=0;
  Life=Travel=Rise=PreviousRise=0;Drag=1;Owner=owner;Array.Clear(Reported);
 }
 internal void Advance(int lifeStep,float motionRate)
 {
  Steps++;PreviousLifeStep=LastLifeStep;LastLifeStep=lifeStep;Life+=lifeStep;
  Travel+=Drag*motionRate;Drag*=Math.Pow(.94,motionRate);
  PreviousRise=Rise;Rise+=Orbit0.Z;
 }
 public void Dispose()=>Buffer?.Dispose();
}
