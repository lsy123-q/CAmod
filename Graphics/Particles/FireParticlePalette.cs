using Microsoft.Xna.Framework;
namespace CAmod.Graphics.Particles;
internal readonly record struct FireParticlePalette(Color Hot,Color Warm,Color Flame,Color Smoke,Color Dim,Color End,float Alpha=1f)
{
 internal static FireParticlePalette Default=>new(new Color(255,255,182),new Color(255,242,106),new Color(255,171,93),new Color(220,220,220),new Color(75,75,75),new Color(55,55,55));
 internal static Vector4 Bytes(Color color)=>new(color.R,color.G,color.B,color.A);
}
