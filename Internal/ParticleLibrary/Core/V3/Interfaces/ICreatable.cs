// Adapted from SnowyStarfall/ParticleLibrary 3.2.1 (GPL-3.0); see LICENSE.txt.
namespace CAmod.Internal.ParticleLibrary.Core.V3.Interfaces
{
	public interface ICreatable<TInfo>
		where TInfo : struct
	{
		void Create(TInfo info);
	}
}
