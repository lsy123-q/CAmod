using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
using Terraria.Graphics.Shaders;
using Terraria.DataStructures;
using global::CAmod.Internal.ParticleLibrary.Core;
using global::CAmod.Internal.Graphics;
using CAmod.Players;

namespace CAmod.Projectiles
{
    public class LumenAegisProjectile : ModProjectile
    {
        private static ManagedShader LumenAegisShader;
        private static Asset<Texture2D> LumenAegisTexture;
        private static Asset<Effect> brightnessCorrection;
        private static Asset<Effect> dyeInputPreparation;

        private const int DrawSize = 120;
        private bool ending;
        private int endingAge, endingDuration, endingDye;
        private float endingBrightness;

        internal void BeginEnding(float brightness, int duration, int dye)
        {
            if (ending) return;
            ending = true;
            endingAge = 0;
            endingDuration = System.Math.Max(1, duration);
            endingBrightness = brightness;
            endingDye = dye;
            Projectile.timeLeft = endingDuration + 2;
        }

        private int DyeShader(Player player) => ending ? endingDye
            : player.GetModPlayer<LumenAegisPlayer>().LumenDyeShader;

        internal bool TryGetRenderData(Player player, out float alpha, out float fresnel, out float scale)
        {
            if (!ending) return player.GetModPlayer<LumenAegisPlayer>().TryGetLumenAegisRenderData(out alpha, out fresnel, out scale);
            float progress = MathHelper.Clamp(endingAge / (float)endingDuration, 0f, 1f);
            alpha = endingBrightness * (1f - progress);
            fresnel = NormalFresnelPower;
            scale = MathHelper.Lerp(1f, 2f, progress);
            return alpha > .001f;
        }

        // 셰이더에 사용하는 기본 색상을 지정한다
        private static readonly Vector4 BaseColor =
            new Vector4(0.03f, 0.15f, 1.0f, 1.0f);

        // 셰이더에 사용하는 전기 색상을 지정한다
        private static readonly Vector4 ElectricColor =
            new Vector4(0.2f, 0.8f, 1.0f, 1.0f);

        // 원형 영역의 반지름을 지정한다
        private const float CircleRadius = 0.5f;

        // 원형 가장자리의 부드러운 정도를 지정한다
        private const float CircleSoftness = 0.0537f;

        // 노이즈가 시작되는 내부 반지름을 지정한다
        private const float NoiseInnerRadius = 0.397f;

        // 내부 노이즈 페이드 범위를 지정한다
        private const float NoiseInnerFade = 2.0f;

        // 노이즈가 끝나는 외부 반지름을 지정한다
        private const float NoiseOuterRadius = 1.0f;

        // 외부 노이즈 페이드 범위를 지정한다
        private const float NoiseOuterFade = 0.08f;

        // 전기 움직임 속도를 지정한다
        private const float ElectricSpeed = -2.59f;

        // 전기 노이즈의 크기를 지정한다
        private const float ElectricScale = 4.3f;

        // 전기 줄기의 두께를 지정한다
        private const float ElectricThickness = 0.339f;

        // 전기 줄기의 밝기를 지정한다
        private const float ElectricIntensity = 20.0f;

        // 첫 번째 나선의 빈도를 지정한다
        private const float SpiralFrequency = 7.9f;

        // 나선의 휘어지는 정도를 지정한다
        private const float SpiralStrength = 6.12f;

        // 일반 상태의 프레넬 지수를 지정한다
        private const float NormalFresnelPower = 5.0f;

        // 프레넬 방출 강도를 지정한다
        private const float FresnelStrength = 7.62f;

        // 피격 순간 사용할 프레넬 지수를 지정한다
        private const float HitFresnelPower = 0.1f;

        public override string Texture =>
            "CAmod/Effects/LumenAegisTexture";

        public override void Load()
        {
            if (Main.dedServ)
                return;

            brightnessCorrection = ModContent.Request<Effect>("CAmod/Effects/LumenDyeBrightness");
            dyeInputPreparation = ModContent.Request<Effect>("CAmod/Effects/LumenDyeInput");
            Main.OnPreDraw += PrepareDyedShields;

            LumenAegisTexture =
                ModContent.Request<Texture2D>(
                    "CAmod/Effects/LumenAegisTexture",
                    AssetRequestMode.ImmediateLoad);
        }

        public override void Unload()
        {
            Main.OnPreDraw -= PrepareDyedShields;
            ClearDyeTargets();
            LumenAegisShader = null;
            LumenAegisTexture = null;
            brightnessCorrection = null;
            dyeInputPreparation = null;
        }

        public override void SetDefaults()
        {
            Projectile.width = DrawSize;
            Projectile.height = DrawSize;

            Projectile.timeLeft = 2;
            Projectile.penetrate = -1;

            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;

            Projectile.friendly = false;
            Projectile.hostile = false;

            Projectile.netImportant = false;

            // 기본 투사체 그리기 순서에서 제외하고 DrawBehind로 넘긴다
            Projectile.hide = true;
        }

        // 투사체를 플레이어 및 일반 요소들보다 앞으로 레이어링한다
        public override void DrawBehind(
            int index,
            List<int> behindNPCsAndTiles,
            List<int> behindNPCs,
            List<int> behindProjectiles,
            List<int> overPlayers,
            List<int> overWiresUI)
        {
            overPlayers.Add(index);
        }

        public override bool ShouldUpdatePosition()
        {
            return false;
        }

        public override void AI()
        {
            if (Projectile.owner < 0 ||
                Projectile.owner >= Main.maxPlayers)
            {
                Projectile.Kill();
                return;
            }

            Player player =
                Main.player[Projectile.owner];

            if (ending)
            {
                if (++endingAge >= endingDuration)
                {
                    player.GetModPlayer<LumenAegisPlayer>().ClearLumenAegisProjectileIndex(Projectile.whoAmI);
                    Projectile.Kill();
                    return;
                }
                if (player.active && !player.dead) Projectile.Center = player.Center;
                Projectile.timeLeft = 2;
                return;
            }
            if (!player.active || player.dead)
            {
                Projectile.Kill();
                return;
            }

            LumenAegisPlayer lumenPlayer =
                player.GetModPlayer<LumenAegisPlayer>();

            // 보호막의 준비/활성/종료 상태가 아니면 투사체를 제거한다
            if (!lumenPlayer.CanKeepLumenAegisProjectile())
            {
                lumenPlayer.ClearLumenAegisProjectileIndex(
                    Projectile.whoAmI);

                Projectile.Kill();
                return;
            }

            // 투사체를 오너 플레이어의 중심에 고정한다
            Projectile.Center =
                player.Center;

            // 투사체가 계속 존재하도록 유지한다
            Projectile.timeLeft = 2;
        }

        public override bool PreDraw(
            ref Color lightColor)
        {
            if (Main.dedServ)
                return false;

            if (LumenAegisTexture == null)
                return false;

            if (Projectile.owner < 0 ||
                Projectile.owner >= Main.maxPlayers)
            {
                return false;
            }

            Player player =
                Main.player[Projectile.owner];

            if (!ending && (!player.active || player.dead)) return false;

            LumenAegisPlayer lumenPlayer =
                player.GetModPlayer<LumenAegisPlayer>();

            if (!TryGetRenderData(player,
                out float alpha,
                out float fresnelPower,
                out float renderScale))
            {
                return false;
            }

            // Luminance가 직접 관리하는 PS 3.0 셰이더를 가져온다
            if (!ShaderManager.TryGetShader(
                "CAmod.ElectricShield",
                out ManagedShader shader))
            {
                return false;
            }

            LumenAegisShader = shader;

            Texture2D texture =
                LumenAegisTexture.Value;

            SetShaderParameters(
                shader,
                alpha,
                fresnelPower);

            Vector2 drawPosition =
                Projectile.Center -
                Main.screenPosition;

            Vector2 origin =
                new Vector2(
                    texture.Width * 0.5f,
                    texture.Height * 0.5f);

            var state = new SpriteBatchState(Main.spriteBatch);
            if (state.BeginCalled) Main.spriteBatch.End();
            bool begun = false;
            var device = Main.graphics.GraphicsDevice;
            var oldTexture1 = device.Textures[1]; var oldTexture2 = device.Textures[2];
            var oldSampler1 = device.SamplerStates[1]; var oldSampler2 = device.SamplerStates[2];
            try
            {
                Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearClamp,
                    DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
                begun = true;
                if (DyeShader(player) != 0 && preparedOwners.Contains(Projectile.owner)
                    && dyeTargets.TryGetValue(Projectile.owner, out var target) && !target.IsDisposed
                    && originalTargets.TryGetValue(Projectile.owner, out var original) && !original.IsDisposed)
                {
                    var data = new DrawData(target, drawPosition, null, Color.White, 0f,
                        target.Size() * .5f, renderScale, SpriteEffects.None, 0);
                    device.Textures[1] = original;
                    device.SamplerStates[1] = SamplerState.LinearClamp;
                    brightnessCorrection.Value.CurrentTechnique.Passes[0].Apply();
                    data.Draw(Main.spriteBatch);
                }
                else
                {
                    // Keep the existing direct shader path when no dye is selected.
                    shader.TrySetParameter("MatrixTransform", Main.GameViewMatrix.TransformationMatrix *
                        Matrix.CreateOrthographicOffCenter(0, device.Viewport.Width, device.Viewport.Height, 0, 0, 1));
                    shader.Apply();
                    Main.spriteBatch.Draw(texture, drawPosition, null, Color.White, 0f, origin,
                        renderScale, SpriteEffects.None, 0f);
                }
            }
            finally
            {
                if (begun) Main.spriteBatch.End();
                device.Textures[1] = oldTexture1; device.Textures[2] = oldTexture2;
                device.SamplerStates[1] = oldSampler1; device.SamplerStates[2] = oldSampler2;
                if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state);
            }

            return false;
        }

        private static readonly Dictionary<int, RenderTarget2D> dyeTargets = new();
        private static readonly Dictionary<int, RenderTarget2D> originalTargets = new();
        private static readonly Dictionary<int, RenderTarget2D> normalizedTargets = new();
        private static readonly HashSet<int> preparedOwners = new();

        internal static void ClearDyeTargets()
        {
            var old = new List<RenderTarget2D>(dyeTargets.Values);
            old.AddRange(originalTargets.Values);
            old.AddRange(normalizedTargets.Values);
            dyeTargets.Clear(); originalTargets.Clear(); normalizedTargets.Clear(); preparedOwners.Clear();
            if (old.Count > 0) Main.QueueMainThreadAction(() => { foreach (var target in old) target.Dispose(); });
        }

        // Bake before world rendering. Never switch render targets halfway through the world draw.
        private static void PrepareDyedShields(GameTime time)
        {
            preparedOwners.Clear();
            if (Main.dedServ || Main.gameMenu || LumenAegisTexture == null
                || !ShaderManager.TryGetShader("CAmod.ElectricShield", out ManagedShader shader)) return;
            Texture2D texture = LumenAegisTexture.Value;
            var device = Main.graphics.GraphicsDevice;
            var bindings = device.GetRenderTargets();
            var viewport = device.Viewport;
            var state = new SpriteBatchState(Main.spriteBatch);
            var oldTexture0 = device.Textures[0];
            var oldTexture1 = device.Textures[1]; var oldTexture2 = device.Textures[2];
            var oldSampler1 = device.SamplerStates[1]; var oldSampler2 = device.SamplerStates[2];
            bool suspended = false, begun = false;
            try
            {
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile projectile = Main.projectile[i];
                    if (!projectile.active || projectile.type != ModContent.ProjectileType<LumenAegisProjectile>()
                        || projectile.owner < 0 || projectile.owner >= Main.maxPlayers || preparedOwners.Contains(projectile.owner)) continue;
                    Player owner = Main.player[projectile.owner];
                    var settings = owner.GetModPlayer<LumenAegisPlayer>();
                    var visual = (LumenAegisProjectile)projectile.ModProjectile;
                    int dye = visual.DyeShader(owner);
                    if ((!visual.ending && (!owner.active || owner.dead)) || dye == 0
                        || !visual.TryGetRenderData(owner, out float alpha, out float fresnel, out _)) continue;
                    if (!suspended) { if (state.BeginCalled) Main.spriteBatch.End(); suspended = true; }
                    if (!originalTargets.TryGetValue(projectile.owner, out var target) || target.IsDisposed)
                    {
                        // Small cached surface per visible dyed shield; reused every frame.
                        target = new RenderTarget2D(device, texture.Width, texture.Height, false,
                            SurfaceFormat.HalfVector4, DepthFormat.None);
                        originalTargets[projectile.owner] = target;
                    }
                    device.Textures[0] = null; device.Textures[1] = null; device.Textures[2] = null;
                    device.SetRenderTarget(target); device.Clear(Color.Transparent);
                    SetShaderParameters(shader, alpha, fresnel);
                    shader.TrySetParameter("MatrixTransform", Matrix.CreateOrthographicOffCenter(0,
                        target.Width, target.Height, 0, 0, 1));
                    Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp,
                        DepthStencilState.None, RasterizerState.CullNone);
                    begun = true;
                    shader.Apply();
                    Main.spriteBatch.Draw(texture, Vector2.Zero, Color.White);
                    Main.spriteBatch.End(); begun = false;
                    // Keep original HDR emission for the final brightness floor, but feed dyes
                    // normalized, premultiplied 0..1 pixels like a regular Terraria sprite.
                    if (!normalizedTargets.TryGetValue(projectile.owner, out var normalized) || normalized.IsDisposed)
                    {
                        normalized = new RenderTarget2D(device, texture.Width, texture.Height, false,
                            SurfaceFormat.Color, DepthFormat.None);
                        normalizedTargets[projectile.owner] = normalized;
                    }
                    device.Textures[0] = null; device.Textures[1] = null; device.Textures[2] = null;
                    device.SetRenderTarget(normalized); device.Clear(Color.Transparent);
                    Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp,
                        DepthStencilState.None, RasterizerState.CullNone);
                    begun = true;
                    dyeInputPreparation.Value.CurrentTechnique.Passes[0].Apply();
                    Main.spriteBatch.Draw(target, Vector2.Zero, Color.White);
                    Main.spriteBatch.End(); begun = false;
                    if (!dyeTargets.TryGetValue(projectile.owner, out var dyed) || dyed.IsDisposed)
                    {
                        dyed = new RenderTarget2D(device, texture.Width, texture.Height, false,
                            SurfaceFormat.HalfVector4, DepthFormat.None);
                        dyeTargets[projectile.owner] = dyed;
                    }
                    device.Textures[0] = null; device.Textures[1] = null; device.Textures[2] = null;
                    device.SetRenderTarget(dyed); device.Clear(Color.Transparent);
                    Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp,
                        DepthStencilState.None, RasterizerState.CullNone);
                    begun = true;
                    var dyeData = new DrawData(normalized, Vector2.Zero, null, Color.White, 0f,
                        Vector2.Zero, 1f, SpriteEffects.None, 0);
                    GameShaders.Armor.GetSecondaryShader(dye, owner).Apply(projectile, dyeData);
                    dyeData.Draw(Main.spriteBatch);
                    Main.spriteBatch.End(); begun = false;
                    preparedOwners.Add(projectile.owner);
                }
            }
            finally
            {
                if (begun) Main.spriteBatch.End();
                if (suspended)
                {
                    device.SetRenderTargets(bindings); device.Viewport = viewport;
                    device.Textures[0] = oldTexture0;
                    device.Textures[1] = oldTexture1; device.Textures[2] = oldTexture2;
                    device.SamplerStates[1] = oldSampler1; device.SamplerStates[2] = oldSampler2;
                    if (state.BeginCalled) SpriteBatchState.Apply(Main.spriteBatch, in state);
                }
            }
        }

        private static void SetShaderParameters(
            ManagedShader shader,
            float alpha,
            float fresnelPower)
        {
            shader.TrySetParameter(
                "BaseColor",
                BaseColor);

            shader.TrySetParameter(
                "ElectricColor",
                ElectricColor);

            shader.TrySetParameter(
                "Alpha",
                alpha);

            shader.TrySetParameter(
                "CircleRadius",
                CircleRadius);

            shader.TrySetParameter(
                "CircleSoftness",
                CircleSoftness);

            shader.TrySetParameter(
                "NoiseInnerRadius",
                NoiseInnerRadius);

            shader.TrySetParameter(
                "NoiseInnerFade",
                NoiseInnerFade);

            shader.TrySetParameter(
                "NoiseOuterRadius",
                NoiseOuterRadius);

            shader.TrySetParameter(
                "NoiseOuterFade",
                NoiseOuterFade);

            shader.TrySetParameter(
                "ElectricSpeed",
                ElectricSpeed);

            shader.TrySetParameter(
                "ElectricScale",
                ElectricScale);

            shader.TrySetParameter(
                "ElectricThickness",
                ElectricThickness);

            shader.TrySetParameter(
                "ElectricIntensity",
                ElectricIntensity);

            shader.TrySetParameter(
                "SpiralFrequency",
                SpiralFrequency);

            shader.TrySetParameter(
                "SpiralStrength",
                SpiralStrength);

            shader.TrySetParameter(
                "FresnelPower",
                fresnelPower);

            shader.TrySetParameter(
                "FresnelStrength",
                FresnelStrength);

            shader.TrySetParameter(
                "Time",
                (float)Main.GlobalTimeWrappedHourly);
        }
    }
}
