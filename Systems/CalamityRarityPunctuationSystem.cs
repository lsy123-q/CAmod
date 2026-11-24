using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using ReLogic.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI.Chat;

namespace CAmod.Systems
{
    public sealed class CalamityRarityPunctuationSystem : ModSystem
    {
        private readonly List<ILHook> hooks = new();

        public override void Load()
        {
            if (Main.dedServ)
                return;

            Patch(typeof(CalamityMod.Rarities.CosmicPurple));
            Patch(typeof(CalamityMod.Rarities.BurnishedAuric));
        }

        private void Patch(Type rarity)
        {
            try
            {
                Type snippet = rarity.GetNestedType("CustomTextSnippet", BindingFlags.Public | BindingFlags.NonPublic);
                MethodInfo draw = snippet?.GetMethod("UniqueDraw", BindingFlags.Public | BindingFlags.Instance);
                if (draw == null)
                    throw new MissingMethodException(rarity.FullName, "CustomTextSnippet.UniqueDraw");

                hooks.Add(new ILHook(draw, ReplaceLegacyTextCalls));
            }
            catch (Exception exception)
            {
                Mod.Logger.Warn($"Could not apply punctuation fix to {rarity.Name}; using original rendering.", exception);
            }
        }

        private static void ReplaceLegacyTextCalls(ILContext il)
        {
            int replaced = 0;
            foreach (Instruction instruction in il.Body.Instructions)
            {
                if (instruction.OpCode != OpCodes.Call || instruction.Operand is not MethodReference method
                    || method.DeclaringType.FullName != typeof(ChatManager).FullName
                    || method.Parameters.Count != 10 || method.Parameters[2].ParameterType.FullName != "System.String")
                    continue;

                string replacement = method.Name switch
                {
                    "DrawColorCodedString" => nameof(DrawLiteral),
                    "DrawColorCodedStringShadow" => nameof(DrawLiteralShadow),
                    _ => null
                };
                if (replacement == null)
                    continue;

                MethodInfo wrapper = typeof(CalamityRarityPunctuationSystem).GetMethod(replacement,
                    BindingFlags.NonPublic | BindingFlags.Static);
                instruction.Operand = il.Method.Module.ImportReference(wrapper);
                replaced++;
            }
            if (replaced == 0)
                throw new InvalidOperationException("No legacy rarity text calls found.");
        }

        // These strings have already been parsed into a rarity snippet. Draw them literally:
        // the old string overload splits on ':' as an obsolete color-control delimiter.
        // The snippet-array overload preserves punctuation and does not parse nested tags.
        private static Vector2 DrawLiteral(SpriteBatch batch, DynamicSpriteFont font, string text,
            Vector2 position, Color color, float rotation, Vector2 origin, Vector2 scale,
            float maxWidth, bool ignoreColors)
        {
            TextSnippet[] snippets = { new TextSnippet(text, color) };
            return ChatManager.DrawColorCodedString(batch, font, snippets, position, color,
                rotation, origin, scale, out _, maxWidth, ignoreColors);
        }

        private static void DrawLiteralShadow(SpriteBatch batch, DynamicSpriteFont font, string text,
            Vector2 position, Color color, float rotation, Vector2 origin, Vector2 scale,
            float maxWidth, float spread)
        {
            TextSnippet[] snippets = { new TextSnippet(text, color) };
            ChatManager.DrawColorCodedStringShadow(batch, font, snippets, position, color,
                rotation, origin, scale, maxWidth, spread);
        }

        public override void Unload()
        {
            foreach (ILHook hook in hooks)
            {
                try { hook.Dispose(); }
                catch (Exception exception) { Mod.Logger.Warn("Could not dispose rarity punctuation hook.", exception); }
            }
            hooks.Clear();
        }
    }
}
