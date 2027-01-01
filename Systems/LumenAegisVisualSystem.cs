using Terraria.ModLoader;
namespace CAmod.Systems
{
    public sealed class LumenAegisVisualSystem : ModSystem
    {
        public override void OnWorldUnload() => Projectiles.LumenAegisProjectile.ClearDyeTargets();
    }
}
