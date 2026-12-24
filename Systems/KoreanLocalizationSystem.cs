using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using CAmod.Configs;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace CAmod.Systems
{
    // Preserve the native fallback and overlay this mod's keys without reloading mods.
    public sealed class KoreanLocalizationSystem : ModSystem
    {
        private static KoreanLocalizationSystem instance;
        private Action<LocalizedText, string> setValue;
        private MethodInfo recalculateBoundTexts;
        private readonly Dictionary<string, string> original = new();
        private readonly Dictionary<string, string> korean = new();
        private readonly Dictionary<string, string> chinese = new();
        private bool ready;

        public override void Load() => instance = this;

        public override void OnLocalizationsLoaded()
        {
            if (Main.dedServ) return;
            ready = false;
            try
            {
                if (setValue == null)
                {
                    MethodInfo setter = typeof(LocalizedText).GetMethod("SetValue",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                        null, new[] { typeof(string) }, null);
                    if (setter == null)
                        throw new MissingMethodException(typeof(LocalizedText).FullName, "SetValue");
                    setValue = (Action<LocalizedText, string>)setter.CreateDelegate(typeof(Action<LocalizedText, string>));
                    recalculateBoundTexts = typeof(LanguageManager).GetMethod("RecalculateBoundTextValues",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (recalculateBoundTexts == null)
                        throw new MissingMethodException(typeof(LanguageManager).FullName, "RecalculateBoundTextValues");
                }
                korean.Clear();
                chinese.Clear();
                original.Clear();
                // Read English explicitly: the game's native culture may itself be Chinese.
                ReadFile("Localization/en-US_Mods.CAmod.hjson", "Mods.CAmod", original);
                ReadFile("Localization/en-US_Mods.CAmod.Items.BrimstoneFlowerAccessory.hjson",
                    "Mods.CAmod.Items.BrimstoneFlowerAccessory", original);
                ReadFile("Localization/en-US_InternalParticles.hjson", "", original);
                ReadFile("Translations/ko-KR_Mods.CAmod.hjson", "Mods.CAmod", korean);
                ReadFile("Localization/ko-KR_InternalParticles.hjson", "", korean);
                ReadFile("Localization/zh-Hans_Mods.CAmod.hjson", "Mods.CAmod", chinese);
                // Preserve a fallback for keys available only in a translation.
                foreach (string key in korean.Keys)
                    if (!original.ContainsKey(key)) original[key] = Language.GetTextValue(key);
                foreach (string key in chinese.Keys)
                    if (!original.ContainsKey(key)) original[key] = Language.GetTextValue(key);
                ready = true;
                ApplyCurrentLanguage();
            }
            catch (Exception exception)
            {
                Mod.Logger.Error("Could not prepare CAmod language switching.", exception);
            }
        }

        public static void RefreshLanguage()
        {
            // Config OnChanged may also run before localization has finished loading.
            if (Main.dedServ || instance?.ready != true) return;
            Main.QueueMainThreadAction(() =>
            {
                if (instance?.ready == true) instance.ApplyCurrentLanguage();
            });
        }

        private void ApplyCurrentLanguage()
        {
            try
            {
                // Reset every translated key first to prevent strings leaking across languages.
                foreach (var pair in original)
                    setValue(Language.GetText(pair.Key), pair.Value);
                var selected = ModContent.GetInstance<LanguageConfig>().Language;
                var values = selected == "简体中文" ? chinese : selected == "한국어" ? korean : original;
                foreach (var pair in values)
                    setValue(Language.GetText(pair.Key), pair.Value);
                // Formatted LocalizedText and already-viewed item tooltips both cache strings.
                recalculateBoundTexts.Invoke(LanguageManager.Instance, null);
                ItemTooltip.InvalidateTooltips();
            }
            catch (Exception exception)
            {
                Mod.Logger.Error("Could not switch CAmod language.", exception);
            }
        }

        private void ReadFile(string path, string prefix, Dictionary<string, string> destination)
        {
            string source = System.Text.Encoding.UTF8.GetString(Mod.GetFileBytes(path)).TrimStart('\uFEFF');
            string json = Hjson.HjsonValue.Parse(source).ToString(Hjson.Stringify.Plain);
            using JsonDocument document = JsonDocument.Parse(json);
            Read(document.RootElement, prefix, destination);
        }

        private void Read(JsonElement element, string prefix, Dictionary<string, string> destination)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                string key = prefix.Length == 0 ? property.Name : prefix + "." + property.Name;
                if (property.Value.ValueKind == JsonValueKind.Object)
                    Read(property.Value, key, destination);
                else if (property.Value.ValueKind == JsonValueKind.String)
                    destination[key] = property.Value.GetString();
            }
        }

        public override void Unload()
        {
            ready = false;
            instance = null;
            original.Clear();
            korean.Clear();
            chinese.Clear();
            setValue = null;
            recalculateBoundTexts = null;
        }
    }
}
