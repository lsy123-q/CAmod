// Ported directly from the Inferno Fork GPU particle prototype.
namespace CAmod.Graphics.Particles;
internal struct ForkLifetimeWindow
{
 public long Epoch,LastDeath;
 public int Count,Uploaded;
 public void Reset(long now){Epoch=now;LastDeath=now;Count=Uploaded=0;}
 public void Append(long now,int life){Count++;if(now+life>LastDeath)LastDeath=now+life;}
 public readonly bool Expired(long now)=>Count>0 && now>=LastDeath;
}
