using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
namespace CAmod.Internal.Graphics;
public sealed class ShaderManager : ModSystem {
 private static readonly Dictionary<string,ManagedShader> shaders=new();
 public override void PostSetupContent() {
  if(Main.dedServ)return;
  foreach(string name in new[]{"ElectricShield","SimpleAlchemicalSeal_A","SimpleAlchemicalSeal_B"}) {
   var effect=ModContent.Request<Effect>("CAmod/Effects/"+name,AssetRequestMode.ImmediateLoad).Value;
   shaders["CAmod."+name]=new ManagedShader("CAmod."+name,new Ref<Effect>(effect));
  }
 }
 public static bool TryGetShader(string name,out ManagedShader shader) => shaders.TryGetValue(name,out shader);
 public override void Unload() {
  // Assets own GPU resource disposal; wrappers release only their caches.
  foreach(var shader in shaders.Values)shader.ResetCache();
  shaders.Clear();
 }
}
