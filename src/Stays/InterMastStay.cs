// Resolves the two physical supports of a fitted Sailwind stay in its live boat frame.
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace MoreSailwindSails.Stays
{
    internal sealed class InterMastStay
    {
        internal BoatRefs Boat;
        internal Mast Mount,
            Fore,
            Aft;
        private Vector3 foreLocal,
            aftLocal;
        private readonly HashSet<Mast> luffSections = new HashSet<Mast>();
        private readonly HashSet<BoatPartOption> required = new HashSet<BoatPartOption>();
        private Vector3 bottomLocal;
        internal Vector3 ForePoint => Fore.transform.TransformPoint(foreLocal);
        internal Vector3 AftPoint => Aft.transform.TransformPoint(aftLocal);
        internal Vector3 SupportBottom => Fore.transform.TransformPoint(bottomLocal);
        internal bool Active =>
            Mount
            && Mount.gameObject.activeInHierarchy
            && Fore
            && Fore.gameObject.activeInHierarchy
            && Aft
            && Aft.gameObject.activeInHierarchy;

        internal bool SharesLuffMast(Mast section) => luffSections.Contains(section);

        internal static bool SamePhysicalMast(Mast first, Mast second)
        {
            if (!first || !second)
                return false;
            if (first == second)
                return true;
            return PhysicalMastSections(mast: first).Contains(second);
        }

        internal static HashSet<Mast> PhysicalMastSections(Mast mast)
        {
            var sections = new HashSet<Mast>();
            var boat = mast.GetComponentInParent<BoatRefs>();
            if (!boat || boat.masts == null)
                return sections;
            var shafts = Shafts(boat);
            if (shafts.ContainsKey(mast))
                StayShaftGeometry.CollectSections(
                    shafts: shafts,
                    fore: mast,
                    up: boat.transform.up,
                    sections: sections
                );
            return sections;
        }

        // Resolve each fitted shaft group once when a sail needs all the boat's physical masts.
        internal static Dictionary<Mast, Mast> PhysicalMastBases(BoatRefs boat)
        {
            var shafts = Shafts(boat);
            var up = boat.transform.up;
            var bases = new Dictionary<Mast, Mast>();
            var sections = new HashSet<Mast>();
            foreach (var shaft in shafts)
            {
                if (bases.ContainsKey(shaft.Key) || !shaft.Value.Upright(up))
                    continue;
                sections.Clear();
                var root = StayShaftGeometry.CollectSections(
                    shafts: shafts,
                    fore: shaft.Key,
                    up: up,
                    sections: sections
                );
                foreach (var section in sections)
                    bases.Add(section, root);
            }
            return bases;
        }

        internal bool DependsOn(BoatPartOption option) => required.Contains(option);

        internal static bool TryResolve(Mast mount, out InterMastStay pair)
        {
            pair = null;
            if (!mount || !mount.onlyStaysails || !mount.gameObject.activeInHierarchy)
                return false;
            var boat = mount.GetComponentInParent<BoatRefs>();
            if (!boat || boat.masts == null || !(mount.mastHeight > 0))
                return false;
            var start = mount.transform.position;
            var end = mount.transform.TransformPoint(Vector3.back * mount.mastHeight);
            var startFitting = start;
            var endFitting = end;
            var mesh = mount.GetComponent<MeshFilter>();
            if (mesh && mesh.sharedMesh)
            {
                var ends = meshEnds.GetValue(mesh.sharedMesh, ReadEnds);
                start = mount.transform.TransformPoint(ends[0]);
                end = mount.transform.TransformPoint(ends[1]);
            }
            if (
                boat.transform.InverseTransformPoint(start).z
                < boat.transform.InverseTransformPoint(end).z
            )
            {
                (start, end) = (end, start);
                (startFitting, endFitting) = (endFitting, startFitting);
            }
            var resolved = new InterMastStay { Boat = boat, Mount = mount };
            if (
                !StayShaftGeometry.TryResolve(
                    shafts: Shafts(boat),
                    forePoint: ref start,
                    foreFittingEnd: startFitting,
                    aftPoint: ref end,
                    aftFittingEnd: endFitting,
                    up: boat.transform.up,
                    sections: resolved.luffSections,
                    fore: out var fore,
                    aft: out var aft,
                    bottom: out var bottom
                )
            )
                return false;
            resolved.Fore = fore;
            resolved.Aft = aft;
            resolved.foreLocal = fore.transform.InverseTransformPoint(start);
            resolved.aftLocal = aft.transform.InverseTransformPoint(end);
            resolved.bottomLocal = fore.transform.InverseTransformPoint(bottom);
            var option = mount.GetComponent<BoatPartOption>();
            if (
                option
                && option.requiresDisabled != null
                && option.requiresDisabled.Exists(part => part && part.gameObject.activeInHierarchy)
            )
                return false;
            resolved.Require(option);
            resolved.Require(fore.GetComponent<BoatPartOption>());
            resolved.Require(aft.GetComponent<BoatPartOption>());
            foreach (var part in resolved.required)
                if (!part.gameObject.activeInHierarchy)
                    return false;
            pair = resolved;
            return true;
        }

        // Native ropes may sag away from their local Z axis. Average the end rings
        // once per shared mesh; unreadable meshes still expose their axial bounds.
        private static readonly ConditionalWeakTable<Mesh, Vector3[]> meshEnds =
            new ConditionalWeakTable<Mesh, Vector3[]>();

        private static Vector3[] ReadEnds(Mesh mesh)
        {
            var bounds = mesh.bounds;
            var upper = Vector3.forward * bounds.max.z;
            var lower = Vector3.forward * bounds.min.z;
            if (mesh.isReadable)
            {
                var first = Vector3.zero;
                var last = Vector3.zero;
                int heads = 0,
                    feet = 0;
                foreach (var p in mesh.vertices)
                {
                    if (p.z >= upper.z - 0.005f)
                    {
                        first += p;
                        heads++;
                    }
                    if (p.z <= lower.z + 0.005f)
                    {
                        last += p;
                        feet++;
                    }
                }
                if (heads > 0)
                    upper = first / heads;
                if (feet > 0)
                    lower = last / feet;
            }
            return new[] { upper, lower };
        }

        private void Require(BoatPartOption option)
        {
            if (!option || !required.Add(option) || option.requires == null)
                return;
            foreach (var parent in option.requires)
                Require(parent);
        }

        private static Vector3 Direction(CapsuleCollider c) =>
            c.direction == 0 ? Vector3.right
            : c.direction == 1 ? Vector3.up
            : Vector3.forward;

        private static Dictionary<Mast, StayShaftGeometry> Shafts(BoatRefs boat)
        {
            var result = new Dictionary<Mast, StayShaftGeometry>();
            var up = boat.transform.up;
            foreach (var mast in boat.masts)
            {
                if (!mast || mast.onlyStaysails || !mast.gameObject.activeInHierarchy)
                    continue;
                var c = mast.GetComponent<CapsuleCollider>();
                if (!c || !(c.height > 0))
                    continue;
                var axis = Direction(c);
                var delta = mast.transform.TransformVector(axis * (0.5f * c.height));
                if (Vector3.Dot(delta, up) < 0)
                    delta = -delta;
                var center = mast.transform.TransformPoint(c.center);
                var scale = mast.transform.lossyScale;
                float radiusScale = Mathf.Max(
                    c.direction == 0 ? 0 : Mathf.Abs(scale.x),
                    c.direction == 1 ? 0 : Mathf.Abs(scale.y),
                    c.direction == 2 ? 0 : Mathf.Abs(scale.z)
                );
                var shaft = new StayShaftGeometry(
                    center - delta,
                    center + delta,
                    c.radius * radiusScale
                );
                result[mast] = shaft;
            }
            return result;
        }
    }
}
