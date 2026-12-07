using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace CAmod.Systems
{
    public sealed class BrimstoneFlowerSoundSystem : ModSystem
    {
        private static readonly SoundStyle HitSound = SoundID.Item105 with
        {
            MaxInstances = 0
        };
        private static readonly PriorityQueue<(Vector2 Position, float Volume), ulong> Pending = new();

        public static void Schedule(Vector2 position, int frames, float volume)
        {
            if (Main.dedServ) return;
            int delay = Math.Clamp(frames, 0, 3600);
            volume = float.IsFinite(volume) ? Math.Clamp(volume, 0f, 5f) : 1f;
            if (volume <= 0f) return;
            if (delay == 0) SoundEngine.PlaySound(HitSound with { Volume = volume }, position);
            else Pending.Enqueue((position, volume), Main.GameUpdateCount + (ulong)delay);
        }

        public override void PostUpdateEverything()
        {
            if (Main.dedServ) return;
            while (Pending.TryPeek(out _, out ulong due) && due <= Main.GameUpdateCount)
            {
                var sound = Pending.Dequeue();
                SoundEngine.PlaySound(HitSound with { Volume = sound.Volume }, sound.Position);
            }
        }

        public override void OnWorldUnload() => Pending.Clear();
        public override void Unload() => Pending.Clear();
    }
}
