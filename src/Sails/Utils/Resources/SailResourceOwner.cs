// Keeps committed templates alive for the directory, independently of installed rigs.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Resources
{
    internal sealed class SailResourceOwner : MonoBehaviour
    {
        internal readonly MeshSet<Mesh> Templates = new MeshSet<Mesh>(destroy: DestroyMesh);
        internal event Action Released;

        internal static void DestroyMesh(Mesh mesh)
        {
            if (mesh)
                Destroy(obj: mesh);
        }

        private void OnDestroy()
        {
            Released?.Invoke();
            Released = null;
            Templates.Dispose();
        }
    }
}
