using Terraria.ModLoader;

namespace CAmod.Players
{
    public sealed class MagicAcceleratorPlayer : ModPlayer
    {
        public bool Equipped;
        public override void ResetEffects() => Equipped = false;
    }
}
