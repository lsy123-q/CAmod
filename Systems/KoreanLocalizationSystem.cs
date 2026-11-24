using System;
using System.Reflection;
using System.Text.Json;
using CAmod.Configs;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace CAmod.Systems
{
    // Terraria does not ship a ko-KR GameCulture. Keep the English template as the
    // native fallback and overlay only this mod's registered keys when requested.
    public sealed class KoreanLocalizationSystem : ModSystem
    {
        private Action<LocalizedText, string> setValue;

        public override void OnLocalizationsLoaded()
        {
            if (Main.dedServ || !ModContent.GetInstance<LanguageConfig>().UseKorean)
                return;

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
                }
                using JsonDocument document = JsonDocument.Parse(Mod.GetFileBytes("Translations/ko-KR_Mods.CAmod.hjson"));
                Apply(document.RootElement, "Mods.CAmod");
            }
            catch (Exception exception)
            {
                Mod.Logger.Error("Could not apply CAmod Korean localization.", exception);
            }
        }

        private void Apply(JsonElement element, string prefix)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                string key = prefix + "." + property.Name;
                if (property.Value.ValueKind == JsonValueKind.Object)
                    Apply(property.Value, key);
                else if (property.Value.ValueKind == JsonValueKind.String)
                    setValue(Language.GetText(key), property.Value.GetString());
            }
        }

        public override void Unload() => setValue = null;
    }
}
