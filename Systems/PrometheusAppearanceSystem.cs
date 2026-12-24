using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
using CAmod.Projectiles;

namespace CAmod.Systems;
public sealed class PrometheusAppearanceSystem : ModSystem
{
    public static float NightBlend { get; private set; }
    public static Asset<Texture2D> NightWeapon { get; private set; }
    public static Asset<Texture2D> NightSpear { get; private set; }
    public override void Load()
    {
        if (!Main.dedServ)
        {
            NightWeapon = ModContent.Request<Texture2D>("CAmod/Items/Weapons/DivineRetributionNight");
            NightSpear = ModContent.Request<Texture2D>("CAmod/Projectiles/DivineRetributionSpearNight");
        }
    }
    internal static float StepBlend(float value, bool day, int ticks)
    {
        float step = 1f / System.Math.Clamp(ticks, 1, 600);
        float next = day ? value - step : value + step;
        return next < .00001f ? 0f : next > .99999f ? 1f : MathHelper.Clamp(next, 0f, 1f);
    }
    public override void OnWorldLoad() => NightBlend = Main.dayTime ? 0f : 1f;
    public override void PostUpdateEverything()
    {
        if (Main.gameMenu || Main.dedServ) return;
        NightBlend = StepBlend(NightBlend, Main.dayTime,
            PrometheusSettings.PrometheusDayNightFadeTicks);
    }
    public override void OnWorldUnload() => NightBlend = 0f;
    public override void Unload() { NightWeapon = null; NightSpear = null; NightBlend = 0f; }
}
