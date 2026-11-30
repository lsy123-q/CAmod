using System;
using Terraria;
using Terraria.ModLoader;
using CAmod.Players;

namespace CAmod.Systems
{
    public sealed class SpellScorchResistanceSystem : ModSystem
    {
        public override void Load() => On_Player.AddBuff += ReduceDuration;
        public override void Unload() => On_Player.AddBuff -= ReduceDuration;
        private static void ReduceDuration(On_Player.orig_AddBuff original, Player player,
            int type, int timeToAdd, bool quiet, bool foodHack)
        {
            // Reduce only a newly applied duration; never repeatedly halve buffTime each tick.
            if (timeToAdd > 0 && player.GetModPlayer<SpellScorchPlayer>().ResistsDebuff(type))
                timeToAdd = Math.Max(1, timeToAdd / 2);
            original(player, type, timeToAdd, quiet, foodHack);
        }
    }
}