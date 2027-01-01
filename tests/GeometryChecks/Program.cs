using MoreSailwindSails.Tests.GeometryChecks.FishermansFlyingSail;
using MoreSailwindSails.Tests.GeometryChecks.FishermansStay;

namespace MoreSailwindSails.Tests.GeometryChecks;

internal static class Program
{
    private static void Main(string[] args)
    {
        Utils.BakeParity.Run();
        SpencerChecks.Run();
        FlutterAudioChecks.Run();
        Utils.BakedMeshResourceChecks.Run();
        LooseFootedSpritsail.BakedAssetChecks.Run();
        TopsailGaff.TopsailGaffChecks.Run();
        LooseFootedSpritsail.FittingChecks.Run();
        LooseFootedSpritsail.SailingChecks.Run();
        Ropes.RoutedRopeChecks.Run();
        RigChecks.Run();
        ProfileChecks.Run();
        NativeAvailabilityChecks.Run();
        StayChecks.Run();
        DonorMeshChecks.Run();
        Utils.WinchCaptureChecks.Run();
        Utils.WinchMountOverlayChecks.Run();
        Controls.NativeSeatProfileChecks.Run();
        Controls.SheetSpanChecks.Run();
        Controls.HalyardProfileChecks.Run();
        Controls.KakamWinchChecks.Run();
        Controls.NativeSeatAllocationChecks.Run();
        Controls.NativeSeatPolicyChecks.Run();
        Controls.WinchRefreshChecks.Run();
        Compatibility.OrderTextChecks.Run();
        FlyingSailChecks.Run();
        RopeChecks.Run();
        KnotChecks.Run();
        TravelChecks.Run();
        MastInstallationChecks.Run();
        AerodynamicChecks.Run();
        BakedMeshChecks.Run();
        FishermansStaysail.MkA.CutChecks.Run();
        FishermansStaysail.BakedMeshChecks.Run();
        FishermansStaysail.WindCenterChecks.Run();
        FishermansStaysail.MkB.CutChecks.Run();
        FishermansStaysail.AnimationChecks.Run();
        FishermansStaysail.FlutterChecks.Run();
        FishermansStaysail.MkC.CutChecks.Run();
        FishermansStaysail.SupportChecks.Run();
        Fitting.MastFittingChecks.Run();
        Fitting.MastLuffChecks.Run();
        FishermansStaysail.CollisionChecks.Run();
        FishermansStaysail.FixedHeadChecks.Run();
        FishermansStaysail.TravelChecks.Run();
        FishermansStaysail.FurledPlacementChecks.Run();
        Utils.MeshLifecycleChecks.Run();
    }
}
