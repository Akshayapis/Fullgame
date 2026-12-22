using System.Collections.Generic;
using UnityEngine;

namespace IronHorizon.World
{
    /// <summary>Batched GPU instancing for trees and rocks, capped at 512 matrices per draw call for mobile GPUs.</summary>
    public class InstancedPropRenderer : MonoBehaviour
    {
        public Mesh Mesh;
        public Material Material;
        private readonly List<Matrix4x4[]> _batches = new List<Matrix4x4[]>();
        private bool _enabled = true;
        private const int BatchSize = 512;

        public void SetMatrices(List<Matrix4x4> matrices)
        {
            _batches.Clear();
            for (int i = 0; i < matrices.Count; i += BatchSize)
            {
                int count = Mathf.Min(BatchSize, matrices.Count - i);
                Matrix4x4[] batch = new Matrix4x4[count];
                for (int j = 0; j < count; j++) batch[j] = matrices[i + j];
                _batches.Add(batch);
            }
        }

        public void SetVisible(bool visible) { _enabled = visible; }

        private void Update()
        {
            if (!_enabled || Mesh == null || Material == null) return;
            for (int i = 0; i < _batches.Count; i++)
                Graphics.DrawMeshInstanced(Mesh, 0, Material, _batches[i], _batches[i].Length);
        }
    }
}
