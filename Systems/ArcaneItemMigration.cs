using System;
using System.Collections.Generic;
using System.Reflection;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace CAmod.Systems
{
    public sealed class ArcaneItemMigration : ModSystem
    {
        private readonly List<ILHook> hooks = new();
        public override void Load()
        {
            foreach (MethodInfo method in typeof(ItemIO).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
            {
                if (method.Name != "Load") continue;
                var parameters = method.GetParameters();
                for (int i = 0; i < parameters.Length; i++)
                {
                    if (parameters[i].ParameterType != typeof(TagCompound)) continue;
                    int argument = i;
                    hooks.Add(new ILHook(method, il =>
                    {
                        var cursor = new ILCursor(il);
                        cursor.Emit(OpCodes.Ldarg, il.Method.Parameters[argument]);
                        cursor.EmitDelegate<Func<TagCompound, TagCompound>>(Migrate);
                        cursor.Emit(OpCodes.Starg, il.Method.Parameters[argument]);
                    }));
                }
            }
        }

        internal static TagCompound Migrate(TagCompound tag)
        {
            if (tag == null || !tag.ContainsKey("mod") || !tag.ContainsKey("name")) return tag;
            string mod = tag.GetString("mod"), name = tag.GetString("name");
            string destinationMod = null, destinationName = name;
            if (mod == "CAmod" && name == "GlassCannon" && ModLoader.HasMod("asd")) destinationMod = "asd";
            else if (mod == "asd" && name == "Borderless")
            { destinationMod = "CAmod"; destinationName = "PhantomDragonLauncher"; }
            if (destinationMod == null) return tag;
            var copy = new TagCompound();
            foreach (var pair in tag) copy[pair.Key] = pair.Value;
            copy["mod"] = destinationMod; copy["name"] = destinationName;
            return copy;
        }

        public override void Unload()
        {
            foreach (ILHook hook in hooks) hook.Dispose();
            hooks.Clear();
        }
    }
}
