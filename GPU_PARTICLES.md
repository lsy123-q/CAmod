# GPU particles: Inferno Fork pipeline port

Ordinary CA particles use the Fork prototype pipeline: pooled 512-instance chunks,
immutable spawn seeds, Discard/NoOverwrite upload of appended ranges only, and elapsed-time
vertex-shader evaluation. They do not use ping-pong simulation, simulation render targets,
or GPU-to-CPU lifetime readback. Original sprite textures, samplers, blend states and
metaball composite shaders remain in use. Shared animation clocks preserve load-dependent
aging; the Warbanner spark uses a read-only clock history for its variable-rate thresholds.
Terraria lighting receives analytic light queries on the CPU, without GPU readback.

The explicitly approved exceptions are LeafRecovery homing and the Lumen return-to-player
variant. Those retain the previous stateful backend. Ordinary Lumen stars use the Fork path.
NPC/player attachment uses current owner position as a draw uniform and no stateful simulation.

The global configurable 250,000-slot ceiling counts resident slots. As in the prototype,
dead slots remain resident until their 512-instance chunk can be recycled. Counter-based
legacy effects still receive individual expiry events at their original lifetime thresholds.
This allocation policy and ordinary off-screen retention follow the prototype; it is not
a claim of bit-for-bit identity with the old stateful allocator/culling policy.

Pyromancer Brand is rolled back to the original Fire1/Fire2/Fire3 sprite emitter. The
Brand metaballs, duplicate front/rear drawing, per-NPC attachment table, custom compositor
hook and BrandVfx tuning fields have been removed. The Fork GPU backend remains in use. BrandParticleCount=-1 retains automatic density;
nonnegative values are the full-stack base count, scaled linearly with stack strength and
fractional credit. Movement interpolation receives the same density scaling in manual mode.
BrandInterpolationLimit remains the final per-target/tick ceiling. Interpolation uses only
NPC.velocity: the eligible segment is [current center - velocity, current center]. Position
jumps are not accumulated and do not create a bridge from a teleport origin.

Validation artifacts live outside the mod in work/ca-gpu-migration/tests. Native D3D11 and
OpenGL tests compare original behavior equations and actual original sprite rendering.
Whole-game FPS and all third-party boss drawing integrations still require in-game checks.

Brand palette: PyromancerPlayer exposes BrandParticleInitialColor, BrandParticleHotColor, BrandParticleWarmColor, BrandParticleFlameColor, BrandParticleSmokeColor, BrandParticleDimColor and BrandParticleEndColor. InitialColor affects new births; other colors update existing particles through owner-specific shader uniforms. Untagged fire retains its original palette.
