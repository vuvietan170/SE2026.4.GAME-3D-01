using UnityEngine;
using UnityEngine.AI;

namespace HUSEscape.AI
{
    /// <summary>Scene-owned path data. PatrolGuard retains authority over collision and movement.</summary>
    public sealed class PatrolNavigation : MonoBehaviour
    {
        public NavMeshData data;
        private NavMeshDataInstance instance;

        private void OnEnable()
        {
            if (data) instance = NavMesh.AddNavMeshData(data);
        }

        private void OnDisable()
        {
            if (instance.valid) instance.Remove();
        }
    }
}
