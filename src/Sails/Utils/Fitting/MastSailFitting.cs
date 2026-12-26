// Applies shared shipyard placement, resizing and collision sweeps.
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Fitting
{
    internal static class MastSailFitting
    {
        internal static void InitializePreview(Sail sail)
        {
            sail.currentUnroll = 1;
            sail.ChangeSailColor(newColor: 11);
            sail.LoadScale(y: 1, z: 1);
        }

        internal static void PlaceNewSail(ShipyardSailInstaller installer, Sail sail, float rise)
        {
            var mast = installer.GetCurrentMast();
            float height = Mathf.Max(
                a: sail.GetScaledHeight(),
                b: MastSupport.MaximumHeight(mast: mast, rise: rise)
            );
            sail.ChangeInstallHeight(changeValue: height - sail.GetCurrentInstallHeight());
            sail.UpdateInstallPosition();
            mast.UpdateControllerAttachments();
            installer.RecheckAllSailsCols();
            ShipyardUI.instance.UpdateDescriptionText();
            GameState.currentShipyard.UpdateOrder();
        }

        internal static void PlacePanel(Sail sail, Mast mast)
        {
            sail.ChangeInstallHeight(changeValue: mast.mastHeight - sail.GetCurrentInstallHeight());
            sail.UpdateInstallPosition();
            sail.currentUnroll = 1f;
        }

        internal static void RefreshPanel(Mast mast)
        {
            mast.UpdateControllerAttachments();
            ShipyardUI.instance.UpdateDescriptionText();
            GameState.currentShipyard.UpdateOrder();
        }

        internal static void ChangeScale(Transform root, float height, float width)
        {
            var old = root.localScale;
            float y = MastFittingGeometry.ClampScale(value: old.y + height);
            float z = MastFittingGeometry.ClampScale(value: old.z + width);
            root.localScale = new Vector3(x: y, y: y, z: z);
        }

        internal static void RefreshArea(Sail sail)
        {
            sail.SetSailArea();
            if (GameState.currentShipyard && ShipyardUI.instance)
                ShipyardUI.instance.UpdateDescriptionText();
        }

        // Leave the checker parked during its native delay and finish the sweep at neutral.
        internal static bool TrySweep(ShipyardSailColChecker checker, int delay, out float angle)
        {
            angle = 0;
            if (delay > 2)
                return false;
            if (checker.currentAngle <= checker.startMaxAngle)
                angle = checker.currentAngle;
            return true;
        }

        internal static bool PositionClothChecker(
            Sail sail,
            Mast mast,
            Transform frame,
            Vector3 pivot,
            Vector3 pivotAxis,
            Transform checker,
            float angle,
            out Quaternion neutralRotation
        )
        {
            neutralRotation = Quaternion.identity;
            var walk = mast.walkColMast;
            if (!walk || checker.parent != walk)
                return false;
            var scaleRoot = sail.cloth.transform.parent;
            if (pivotAxis.sqrMagnitude < 0.000001f || !MastFittingGeometry.Finite(value: angle))
                return false;
            var travel = MastFittingGeometry.PivotRotation(
                center: pivot,
                axis: pivotAxis,
                degrees: angle
            );
            var origin = new Vector3(0, 0, sail.GetCurrentInstallHeight() - mast.mastHeight);
            var modelOffset = frame.localPosition + frame.localRotation * scaleRoot.localPosition;
            var position = origin + travel.MultiplyPoint3x4(point: modelOffset);
            neutralRotation = frame.localRotation * scaleRoot.localRotation;
            checker.SetPositionAndRotation(
                walk.TransformPoint(position),
                walk.rotation * travel.rotation * neutralRotation
            );
            checker.localScale = scaleRoot.localScale;
            return true;
        }

        internal static void PositionCollisionChecker(
            Transform root,
            Mast mast,
            Transform frame,
            Vector3 neutralPosition,
            float angle
        )
        {
            if (!mast)
                return;
            var travel = MastFittingGeometry.PivotRotation(
                center: frame.localPosition,
                axis: frame.localRotation * Vector3.up,
                degrees: angle
            );
            var position = neutralPosition + travel.MultiplyPoint3x4(point: Vector3.zero);
            var walk = mast.walkColMast;
            var parent = walk && root.parent == walk ? walk : mast.transform;
            root.SetPositionAndRotation(
                parent.TransformPoint(position: position),
                parent.rotation * travel.rotation
            );
            root.localScale = Vector3.one;
        }
    }
}
