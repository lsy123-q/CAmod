// Adapted from SnowyStarfall/ParticleLibrary 3.2.1 (GPL-3.0); see LICENSE.txt.
using System;

namespace CAmod.Internal.ParticleLibrary.Core.V3.Interfaces
{
	public interface IInstancedBuffer<TVertex, TInstance> : IBuffer, IRenderable
		where TVertex : struct
		where TInstance : struct
	{
	}
}
