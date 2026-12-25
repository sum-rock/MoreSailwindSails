// Applies shared shipyard placement, resizing and rigid spar collision sweeps.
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

        internal static void PlacePreview(
            ShipyardSailInstaller installer,
            Sail sail,
            Mast mast,
            float requestedHeight,
            float minimumHeight,
            float rise,
            bool newSail
        )
        {
            float height = MastFittingGeometry.PreviewHeight(
                requestedHeight: requestedHeight,
                minimumHeight: minimumHeight,
                mastHeight: mast.mastHeight,
                supportHeight: MastSupport.Height(mast: mast),
                rise: rise
            );
            sail.ChangeInstallHeight(changeValue: height - sail.GetCurrentInstallHeight());
            sail.UpdateInstallPosition();
            if (!newSail)
                mast.UpdateSailOrder();
            mast.UpdateControllerAttachments();
            if (!newSail)
            {
                ShipyardUI.instance.UpdateMastSailsList();
                ShipyardUI.instance.UpdateButtonSelections();
            }
            installer.RecheckAllSailsCols();
            if (newSail)
                ShipyardUI.instance.UpdateDescriptionText();
            GameState.currentShipyard.UpdateOrder();
        }

        internal static bool FitsMast(Sail sail, Mast mast, float minimumHeight, float rise) =>
            MastFittingGeometry.FitsMast(
                minimumHeight: minimumHeight,
                rise: rise,
                installHeight: sail.GetCurrentInstallHeight(),
                mastHeight: mast.mastHeight,
                supportHeight: MastSupport.Height(mast: mast)
            );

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
        internal static bool TrySweep(
            ShipyardSailColChecker checker,
            int delay,
            ref Quaternion initialRotation,
            out float angle
        )
        {
            angle = 0;
            if (delay > 2)
                return false;
            if (checker.currentAngle <= checker.startMaxAngle)
                angle = checker.currentAngle;
            initialRotation = Quaternion.identity;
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
