using CAmod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace CAmod.Systems
{
    public sealed class DimGateTeleportTracking : ModSystem
    {
        public override void Load() => On_Player.Teleport += AfterTeleport;
        public override void Unload() => On_Player.Teleport -= AfterTeleport;

        private static void AfterTeleport(On_Player.orig_Teleport orig, Player player,
            Vector2 newPos, int style, int extraInfo)
        {
            orig(player, newPos, style, extraInfo);
            // Anchor at the actual destination, so the teleport gap never becomes a trail.
            player.GetModPlayer<DimGatePlayer>().ResetParticleInterpolation();
        }
    }
}
