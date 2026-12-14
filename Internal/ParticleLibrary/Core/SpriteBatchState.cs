// Adapted from ParticleLibrary 3.2.1 (GPL-3.0). Private FNA fields use .NET accessors, not a publicized FNA dependency.
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace CAmod.Internal.ParticleLibrary.Core;
public readonly struct SpriteBatchState {
 public readonly bool BeginCalled;
 public readonly SpriteSortMode SortMode;
 public readonly BlendState BlendState;
 public readonly SamplerState SamplerState;
 public readonly DepthStencilState DepthStencilState;
 public readonly RasterizerState RasterizerState;
 public readonly Effect Effect;
 public readonly Matrix Matrix;
 [UnsafeAccessor(UnsafeAccessorKind.Field,Name="beginCalled")] private static extern ref bool Started(SpriteBatch value);
 [UnsafeAccessor(UnsafeAccessorKind.Field,Name="sortMode")] private static extern ref SpriteSortMode Sort(SpriteBatch value);
 [UnsafeAccessor(UnsafeAccessorKind.Field,Name="blendState")] private static extern ref BlendState Blend(SpriteBatch value);
 [UnsafeAccessor(UnsafeAccessorKind.Field,Name="samplerState")] private static extern ref SamplerState Sampler(SpriteBatch value);
 [UnsafeAccessor(UnsafeAccessorKind.Field,Name="depthStencilState")] private static extern ref DepthStencilState Depth(SpriteBatch value);
 [UnsafeAccessor(UnsafeAccessorKind.Field,Name="rasterizerState")] private static extern ref RasterizerState Raster(SpriteBatch value);
 [UnsafeAccessor(UnsafeAccessorKind.Field,Name="customEffect")] private static extern ref Effect CustomEffect(SpriteBatch value);
 [UnsafeAccessor(UnsafeAccessorKind.Field,Name="transformMatrix")] private static extern ref Matrix Transform(SpriteBatch value);
 public SpriteBatchState(SpriteBatch value) {
  BeginCalled=Started(value);SortMode=Sort(value);BlendState=Blend(value);SamplerState=Sampler(value);
  DepthStencilState=Depth(value);RasterizerState=Raster(value);Effect=CustomEffect(value);Matrix=Transform(value);
 }
 public static void Apply(SpriteBatch value,in SpriteBatchState state) {
  if(Started(value)) value.End();
  value.Begin(state.SortMode,state.BlendState,state.SamplerState,state.DepthStencilState,state.RasterizerState,state.Effect,state.Matrix);
 }
}
