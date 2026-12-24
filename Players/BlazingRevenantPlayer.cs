using Terraria.ModLoader;

namespace CAmod.Players;

public sealed class BlazingRevenantPlayer : ModPlayer
{
    // Game ticks; captured independently when each projectile dies.
    public int BlazingRevenantTrailFadeTicks = 3;
}
