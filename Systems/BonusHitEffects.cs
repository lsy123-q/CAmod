using Terraria.Audio;
namespace CAmod.Systems {
internal static class BonusHitEffects {
    private static readonly SoundStyle BonusHitSound = new("CAmod/Sounds/bonushit") {
        Variants = new int[] { 1, 2, 3 }, MaxInstances = 18, Volume = .4f, Pitch = .4f
    };
public static void PlayBonusHitSound(Microsoft.Xna.Framework.Vector2 position)
        {
            for (int j = 0; j < 3; j++)
                SoundEngine.PlaySound(BonusHitSound, position);
        }
}}
