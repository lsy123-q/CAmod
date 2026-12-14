// Numeric/texture helpers adapted from ParticleLibrary 3.2.1, GPL-3.0.
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria.ModLoader;
using XnaVector2 = Microsoft.Xna.Framework.Vector2;
using Vector2 = System.Numerics.Vector2;
namespace CAmod.Internal.ParticleLibrary.Utilities;
public static class LibUtilities {
 private static readonly Dictionary<string,Asset<Texture2D>> textures = new();
 public static Vector2 ToNumerics(this in XnaVector2 v) => new(v.X,v.Y);
 public static float ToRotation(this in Vector2 v) => MathF.Atan2(v.Y,v.X);
 public static Vector2 RotatedBy(this in Vector2 v,float radians) {
  float c=MathF.Cos(radians),s=MathF.Sin(radians);return new(v.X*c-v.Y*s,v.X*s+v.Y*c);
 }
 public static Vector2 DirectionTo(this in Vector2 from,in Vector2 to) => Vector2.Normalize(to-from);
 public static float AngleTo(this in Vector2 from,in Vector2 to) => MathF.Atan2(to.Y-from.Y,to.X-from.X);
 public static Texture2D GetTexture(string path) {
  if(!textures.TryGetValue(path,out var asset)) textures[path]=asset=ModContent.Request<Texture2D>(path,AssetRequestMode.ImmediateLoad);
  return asset.Value;
 }
 internal static void Clear() => textures.Clear();
}
