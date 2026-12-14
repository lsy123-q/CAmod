using CalamityMod.Projectiles.Magic;
using Terraria;
namespace CAmod.Systems
{
    internal static class MagicAcceleratorMagnetSystem
    {
        public static bool IsMagnetProjectile(Projectile p) => p.ModProjectile is
            MagneticOrb or MagneticBeam or ClimaxProj or ClimaxBeam or VoidVortexProj;
    }
}
