// Adapted from ParticleLibrary 3.2.1, GPL-3.0; private asset path and no development watcher.
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
namespace CAmod.Internal.ParticleLibrary.Core.V3.Particles;
public sealed class InstancedParticleEffect {
 private readonly Effect effect;
 private readonly EffectParameter transform,offset;
 public bool UseOffScreenRange { get; set; }
 public InstancedParticleEffect() {
  effect=ModContent.Request<Effect>("CAmod/Internal/ParticleLibrary/Assets/InstancedParticle",AssetRequestMode.ImmediateLoad).Value;
  transform=effect.Parameters["Transform"];offset=effect.Parameters["Offset"];
 }
 public void Apply() {
  Vector2 screenOffset=-Main.screenPosition;
  if(UseOffScreenRange) {screenOffset+=new Vector2(Main.offScreenRange);UseOffScreenRange=false;}
  transform.SetValue(Main.GameViewMatrix.NormalizedTransformationmatrix);offset.SetValue(screenOffset);
  effect.CurrentTechnique.Passes[0].Apply();
 }
}
