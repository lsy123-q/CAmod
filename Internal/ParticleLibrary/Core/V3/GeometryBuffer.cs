// Adapted from SnowyStarfall/ParticleLibrary 3.2.1 (GPL-3.0); see LICENSE.txt.
using Microsoft.Xna.Framework.Graphics;
using global::CAmod.Internal.ParticleLibrary.Core.V3.Interfaces;
using System;
using Terraria;

namespace CAmod.Internal.ParticleLibrary.Core.V3
{
	/// <summary>
	/// An instanced representation of geometry.
	/// </summary>
	/// <typeparam name="TVertex">The geometry vertex.</typeparam>
	/// <typeparam name="TInstance">The instance struct.</typeparam>
	public abstract class GeometryBuffer<TVertex, TInstance> : IInstancedBuffer<TVertex, TInstance>
		where TVertex : struct
		where TInstance : struct
	{
		// Buffers
		private VertexBuffer _geometryBuffer;
		private IndexBuffer _indexBuffer;
		private DynamicVertexBuffer _instanceBuffer;
		private VertexBufferBinding[] _bufferBindings;

		// Instance
		private VertexDeclaration _instanceDeclaration;
		private readonly int _maxInstances;

		// Geometry
		private TVertex[] _vertices;
		private short[] _indices;
        private VertexElement[] _instanceElements;
        private TInstance[] _pendingData;
        private int _pendingStartIndex;
        private volatile bool _ready, _disposed;
        public bool IsReady => _ready && !_disposed;

		public GeometryBuffer(int maxInstances)
		{
			VendorRuntime.Log.Info("Registering new buffer...");

			_maxInstances = ParticleManagerV3.RegisterBuffer(this, maxInstances);

			VendorRuntime.Log.Info("...Registered geometry buffer of size " + maxInstances + " successfully");
		}

		/// <summary>
		/// Initializes the vertex and index buffers. This must be called.
		/// </summary>
		/// <param name="vertices">The geometry.</param>
		/// <param name="indices">The indices for the geometry.</param>
		/// <param name="instanceElements">The elements describing the instance struct.</param>
        public void Initialize(TVertex[] vertices, short[] indices, VertexElement[] instanceElements)
        {
            if (_maxInstances == 0 || _disposed) return;
            _vertices = vertices;
            _indices = indices;
            _instanceElements = instanceElements;
            if (Terraria.Program.IsMainThread) InitializeBuffers();
            else Main.QueueMainThreadAction(InitializeBuffers);
        }

        private void InitializeBuffers()
        {
            if (_disposed || _ready || _maxInstances == 0) return;
            var device = Main.graphics.GraphicsDevice;
            _geometryBuffer = new(device, typeof(TVertex), _vertices.Length, BufferUsage.WriteOnly);
            _indexBuffer = new(device, IndexElementSize.SixteenBits, _indices.Length, BufferUsage.WriteOnly);
            _geometryBuffer.SetData(_vertices);
            _indexBuffer.SetData(_indices);
            _instanceDeclaration = new(_instanceElements);
            _instanceBuffer = new(device, _instanceDeclaration, _maxInstances, BufferUsage.WriteOnly);
            _bufferBindings = new[] { new VertexBufferBinding(_geometryBuffer), new VertexBufferBinding(_instanceBuffer, 0, 1) };
            _ready = true;
            FlushPendingData();
        }

        private void FlushPendingData()
        {
            if (!IsReady || _pendingData == null || !Terraria.Program.IsMainThread) return;
            var data = _pendingData;
            int start = _pendingStartIndex;
            _pendingData = null;
            Upload(data, start);
        }

        private void Upload(TInstance[] data, int startIndex)
        {
            if (startIndex == 0) _instanceBuffer.SetData(data);
            else _instanceBuffer.SetData(data, startIndex, data.Length - startIndex, SetDataOptions.None);
        }

        public bool PrepareForRender()
        {
            if (!IsReady) return false;
            FlushPendingData();
            return true;
        }

		/// <summary>
		/// Overwrites the instance buffer data with new data.
		/// </summary>
		/// <param name="data"></param>
		public void SetData(TInstance[] data) => SetData(data, 0);

		/// <summary>
		/// Overwrites a section of the instance buffer data with new data, starting at index <paramref name="startIndex"/> with a length of <paramref name="data"/>.Length.
		/// </summary>
		/// <param name="data">The data</param>
		/// <param name="startIndex">The index to begin replacement.</param>
		public void SetData(TInstance[] data, int startIndex)
        {
            if (_disposed || _maxInstances == 0) return;
            ArgumentNullException.ThrowIfNull(data);
            if (startIndex < 0 || startIndex > data.Length) throw new ArgumentOutOfRangeException(nameof(startIndex));
            if (!IsReady || !Terraria.Program.IsMainThread)
            {
                // Preserve the latest CPU state instead of uploading into a queued/uninitialized GPU buffer.
                _pendingStartIndex = startIndex;
                _pendingData = data;
                return;
            }
            _pendingData = null;
            Upload(data, startIndex);
        }

		/// <summary>
		/// Provides direct access to the buffers and their values.
		/// </summary>
		/// <param name="bufferBindings"></param>
		/// <param name="indexBuffer"></param>
		public void GetBuffers(out VertexBufferBinding[] bufferBindings, out IndexBuffer indexBuffer)
		{
			bufferBindings = _bufferBindings;
			indexBuffer = _indexBuffer;
		}

		/// <summary>
		/// Gets the maximum amount of instances.
		/// </summary>
		/// <returns>The maximum amount of instances</returns>
		public int GetMaxInstances()
		{
			return _maxInstances;
		}

		public abstract void Render();

		public virtual void Dispose()
		{
            if (_disposed) return;
            _disposed = true;
            _ready = false;
            _pendingData = null;
            _instanceElements = null;
			_geometryBuffer?.Dispose();
			_geometryBuffer = null;
			_indexBuffer?.Dispose();
			_indexBuffer = null;
			_instanceBuffer?.Dispose();
			_instanceBuffer = null;
			_instanceDeclaration?.Dispose();
			_instanceDeclaration = null;
			_bufferBindings = null;
			_vertices = null;
			_indices = null;

			GC.SuppressFinalize(this);
		}
	}
}

