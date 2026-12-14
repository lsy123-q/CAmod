using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Particles;
using Terraria;
using Terraria.ID;

namespace CAmod.Particles
{
    // Owns only Unlimited's spiral simulation. No detours of shared generic V3 code.
    public sealed class UnlimitedSpiralBuffer : ParticleBuffer<UnlimitedSpiralBehavior>
    {
        private static readonly Type BaseBuffer = typeof(ParticleBuffer<UnlimitedSpiralBehavior>);
        private static readonly FieldInfo InfosField = BaseBuffer.GetField("_infos", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo InstancesField = BaseBuffer.GetField("_instances", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo InactiveField = BaseBuffer.GetField("_inactiveInstances", BindingFlags.Instance | BindingFlags.NonPublic);
        private readonly ParticleInfo[] infos;
        private readonly ParticleInstance[] instances;
        private readonly Stack<int> inactive;
        private readonly bool[] occupied;

        public UnlimitedSpiralBuffer(int capacity) : base(capacity)
        {
            infos = (ParticleInfo[])InfosField.GetValue(this);
            instances = (ParticleInstance[])InstancesField.GetValue(this);
            inactive = (Stack<int>)InactiveField.GetValue(this);
            occupied = new bool[infos.Length];
            SetBlendState(BlendState.AlphaBlend);
            SetSamplerState(SamplerState.LinearClamp);
        }

        public new void Create(ParticleInfo info)
        {
            if (Main.netMode == NetmodeID.Server || inactive.Count == 0) return;
            int index = inactive.Peek();
            base.Create(info);
            occupied[index] = true;
        }

        public new void Update()
        {
            for (int i = 0; i < infos.Length; i++)
            {
                if (!occupied[i]) continue;
                if (infos[i].Time > 0) Behavior.Update(ref infos[i]);
                if (infos[i].Time <= 0)
                {
                    occupied[i] = false;
                    inactive.Push(i);
                    instances[i].Color = Color.Transparent;
                    continue;
                }
                // Upload the updated state in the same tick, with no extra simulation pass.
                ref ParticleInfo info = ref infos[i];
                instances[i].Position_Scale = new Vector4(info.Position.X, info.Position.Y, info.Scale.X, info.Scale.Y);
                instances[i].Rotation_Depth = new Vector2(info.Rotation, info.Depth);
                instances[i].Color = info.Color;
            }
            if (inactive.Count < infos.Length) SetData(instances);
        }
    }
}
