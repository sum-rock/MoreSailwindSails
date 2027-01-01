// Builds a free-standing hinge. Mast installation supplies the ship body and connected anchor.
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Prefabs
{
    internal static class SailPhysics
    {
        internal static void Configure(
            Sail sail,
            HingeJoint source,
            bool useGravity,
            float mass,
            float angularDrag,
            float? minAngle = null,
            float? maxAngle = null
        )
        {
            var body = sail.GetComponent<Rigidbody>();
            body.useGravity = useGravity;
            body.isKinematic = true;
            body.mass = mass;
            body.angularDrag = angularDrag;
            // Both native sail bodies preserve linear and angular momentum when
            // the floating origin moves. Leave boat probe handling off.
            var shifting = sail.gameObject.AddComponent<ShiftingRigidbody>();
            shifting.preserveAngular = true;
            shifting.preserveVelocity = true;
            shifting.setToSleep = true;
            shifting.wakeUp = true;
            var hinge = sail.GetComponent<HingeJoint>();
            hinge.axis = source.axis;
            hinge.anchor = source.anchor;
            hinge.autoConfigureConnectedAnchor = source.autoConfigureConnectedAnchor;
            var limits = source.limits;
            // Mast sails start with the native hinge stops until fitting supplies
            // collision limits. The two Fisherman's families set their own travel.
            if (minAngle.HasValue && maxAngle.HasValue)
            {
                limits.min = sail.minAngle = minAngle.Value;
                limits.max = sail.maxAngle = maxAngle.Value;
            }
            hinge.limits = limits;
            hinge.useLimits = true;
            var master = sail.GetComponent<JibAngleMaster>();
            if (master)
                master.sailHinge = hinge;
        }
    }
}
