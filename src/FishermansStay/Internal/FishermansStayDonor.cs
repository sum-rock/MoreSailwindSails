// Resolves a donor's render geometry once per boat, without borrowing any live controls.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MoreSailwindSails.FishermansStay
{
    internal sealed class FishermansStayDonor
    {
        internal readonly Mesh Rope;
        internal readonly MeshRenderer Renderer;
        internal readonly Collar Fore,
            Aft;

        internal readonly struct Collar
        {
            internal readonly Mesh Mesh;
            internal readonly MeshRenderer Renderer;
            internal readonly FishermansStayCollarFrame Frame;

            internal Collar(Mesh mesh, MeshRenderer renderer, Vector3[] points)
            {
                Mesh = mesh;
                Renderer = renderer;
                Frame = new FishermansStayCollarFrame(points: points);
            }
        }

        internal FishermansStayDonor(Mast source, List<Mesh> owned)
        {
            var filter = source.GetComponent<MeshFilter>();
            Rope = filter ? filter.sharedMesh : null;
            Renderer = source.GetComponent<MeshRenderer>();
            if (!Rope || !Renderer || !(Rope.bounds.size.z > 0))
            {
                Plugin.Log.LogWarning(
                    $"Stay donor {source.orderIndex} has no usable visual. Keeping the sail mount."
                );
                Rope = null;
                return;
            }
            var mesh = Rope;
            try
            {
                var coils = source
                    .GetComponentsInChildren<MeshFilter>(includeInactive: true)
                    .Where(f =>
                        f != filter
                        && f.sharedMesh
                        && f.sharedMesh.isReadable
                        && f.sharedMesh.name.StartsWith("coiled_rope_", StringComparison.Ordinal)
                        && f.GetComponent<MeshRenderer>()
                        && !f.GetComponentInParent<Sail>()
                        && !f.GetComponentInParent<GPButtonRopeWinch>()
                    )
                    .OrderBy(f =>
                        source
                            .transform.InverseTransformPoint(
                                f.transform.TransformPoint(f.sharedMesh.bounds.center)
                            )
                            .z
                    )
                    .ToArray();
                if (coils.Length > 0)
                {
                    Collar FromCoil(MeshFilter coil) =>
                        new Collar(
                            mesh: coil.sharedMesh,
                            renderer: coil.GetComponent<MeshRenderer>(),
                            points: coil.sharedMesh.vertices
                        );
                    Fore = FromCoil(coils[0]);
                    Aft = coils.Length == 1 ? Fore : FromCoil(coils[coils.Length - 1]);
                    return;
                }

                // A standalone static rope can be fitted directly from its bounds.
                if (!Rope.isReadable)
                    return;
                var vertices = mesh.vertices;
                var regions = FishermansStayMeshRegions.Partition(
                    vertices: vertices,
                    triangles: mesh.triangles
                );
                if (regions == null)
                    return;

                // Combined donors need independent transforms. Only filter the clone's
                // submesh indices, preserving all native vertex channels and material slots.
                Mesh Part(int region, out Vector3[] points)
                {
                    var copy = Object.Instantiate(mesh);
                    owned.Add(copy);
                    for (int i = 0; i < mesh.subMeshCount; i++)
                        copy.SetTriangles(
                            triangles: FishermansStayMeshRegions.Select(
                                triangles: mesh.GetTriangles(i),
                                regions: regions,
                                region: region
                            ),
                            submesh: i,
                            calculateBounds: false
                        );
                    points = vertices.Where((v, i) => regions[i] == region).ToArray();
                    var bounds = new Bounds(center: points[0], size: Vector3.zero);
                    foreach (var point in points)
                        bounds.Encapsulate(point);
                    copy.bounds = bounds;
                    return copy;
                }

                Rope = Part(FishermansStayMeshRegions.Rope, out _);
                Fore = new Collar(
                    mesh: Part(FishermansStayMeshRegions.Fore, out var fore),
                    renderer: Renderer,
                    points: fore
                );
                Aft = new Collar(
                    mesh: Part(FishermansStayMeshRegions.Aft, out var aft),
                    renderer: Renderer,
                    points: aft
                );
            }
            catch (ArgumentException exception)
            {
                // Unfamiliar end fittings must not invalidate every saved stay on this boat.
                Rope = mesh;
                Fore = Aft = default;
                Plugin.Log.LogWarning(
                    $"Fitting stay donor {source.orderIndex} as one mesh: {exception.Message}"
                );
            }
        }
    }
}
