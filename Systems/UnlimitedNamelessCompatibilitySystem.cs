using System;
using System.Reflection;
using Terraria.ModLoader;

namespace CAmod.Systems
{
    // Optional integration: never reference the WoTG assembly at compile time.
    public sealed class UnlimitedNamelessCompatibilitySystem : ModSystem
    {
        private static Func<bool> uiDestroyed;
        internal static bool IsSuppressed => uiDestroyed?.Invoke() ?? false;

        public override void PostSetupContent()
        {
            uiDestroyed = null;
            if (!ModLoader.TryGetMod("NoxusBoss", out Mod wrath)) return;
            const string typeName = "NoxusBoss.Content.NPCs.Bosses.NamelessDeity.SpecificEffectManagers.RipperUIDestructionSystem";
            Type type = wrath.Code.GetType(typeName);
            PropertyInfo property = type?.GetProperty("IsUIDestroyed", BindingFlags.Public | BindingFlags.Static);
            MethodInfo getter = property?.GetGetMethod();
            if (property?.PropertyType != typeof(bool) || getter == null || getter.GetParameters().Length != 0)
            {
                Mod.Logger.Warn("WoTG Unlimited compatibility unavailable: static bool IsUIDestroyed getter was not found.");
                return;
            }
            try
            {
                // Resolve metadata once. Normal gameplay invokes a cached delegate, not reflection.
                uiDestroyed = (Func<bool>)getter.CreateDelegate(typeof(Func<bool>));
            }
            catch (Exception exception)
            {
                Mod.Logger.Warn($"WoTG Unlimited compatibility getter could not be cached: {exception.Message}");
            }
        }

        public override void Unload() => uiDestroyed = null;
    }
}
