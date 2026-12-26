// Exercises live shaft resolution using arbitrary mount identities and no boat profile.
using System;
using System.Collections.Generic;
using MoreSailwindSails.Boats.Rigging;
using MoreSailwindSails.Sails.FishermansStaysail;
using MoreSailwindSails.Sails.Utils.Fitting;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks.FishermansStaysail;

internal static class SupportChecks
{
    internal static void Run()
    {
        CheckHalyardHeight();
        CheckPlacement();
        var up = Vector3.up;
        // Reproduce the Brig mizzen joint spacing (0.598 m against 0.582 m combined radius).
        var fore = new StayShaftGeometry(new Vector3(0, 0, 7), new Vector3(0, 12, 7), 0.45f);
        var top = new StayShaftGeometry(
            new Vector3(0, 10, 7.598f),
            new Vector3(0, 16, 7.598f),
            0.132f
        );
        var aft = new StayShaftGeometry(new Vector3(0, 0, -2), new Vector3(0, 18, -3), 0.35f);
        var sprit = new StayShaftGeometry(new Vector3(0, 2, 12), new Vector3(0, 9, 20.4f), 0.33f);
        var shafts = new Dictionary<string, StayShaftGeometry>
        {
            ["207"] = fore,
            ["394"] = top,
            ["141"] = aft,
        };
        if (sprit.Upright(up) || !top.Upright(up))
            throw new Exception("Only upright shafts can supply stay endpoints.");
        var hierarchy = new MastSectionHierarchy<string>(
            fitted: shafts.Keys,
            requirements: mast => mast == "394" ? new[] { "207" } : Array.Empty<string>()
        );
        var luffSections = new HashSet<string>();
        bool Resolve(
            Vector3 start,
            Vector3 end,
            out string front,
            out string back,
            out Vector3 bottom
        ) =>
            StayShaftGeometry.TryResolve(
                shafts,
                hierarchy,
                ref start,
                ref end,
                start,
                end,
                luffSections,
                out front,
                out back,
                out bottom
            );
        if (
            !Resolve(top.Top, aft.Top, out var front, out var back, out var bottom)
            || front != "394"
            || back != "141"
            || !luffSections.SetEquals(new[] { "207", "394" })
            || bottom != fore.Bottom
            || FishermansStaysailInstallationGeometry.FitError(
                width: 3,
                luff: 9,
                drop: 0,
                room: Vector3.Dot(top.Top - bottom, up)
                    - FishermansStaysailInstallationGeometry.HeadClearance,
                span: 8
            ) != null
            || Resolve(sprit.Top, aft.Top, out _, out _, out _)
            || Resolve(top.Top, fore.Bottom, out _, out _, out _)
            || Resolve(Vector3.forward * 40, aft.Top, out _, out _, out _)
        )
            throw new Exception(
                "Profile-free endpoint, topmast or bowsprit classification failed."
            );
        var shaftCenter = (fore.Bottom + fore.Top) * 0.5f;
        var wrappedFore = shaftCenter + new Vector3(0, 0, 0.6f);
        var aftTip = aft.Top;
        if (
            !StayShaftGeometry.TryResolve(
                shafts,
                hierarchy,
                ref wrappedFore,
                ref aftTip,
                shaftCenter - Vector3.forward,
                aft.Top,
                new HashSet<string>(),
                out _,
                out _,
                out _
            )
            || (wrappedFore - shaftCenter).magnitude > 0.001f
        )
            throw new Exception(
                "Stay tips extending around the shaft must resolve to their contact point."
            );
        foreach (
            var (intended, expected) in new[]
            {
                (-15, 0),
                (0, 0),
                (20, 20),
                (30, 30),
                (40, 30),
                (70, 30),
            }
        )
        {
            var stay = Vector3.forward + up * (float)Math.Tan(intended * Math.PI / 180);
            float slope = FishermansStaysailInstallationGeometry.HeadSlope(stay, up);
            if (Math.Abs(slope - expected) > 0.0001f)
                throw new Exception(
                    $"Expected fitted head slope {expected} for {intended}, got {slope}."
                );
            BehaviorCases.CreateA(1, slope);
            BehaviorCases.CreateB(1, slope);
            BehaviorCases.CreateC(1, slope);
        }
        foreach (
            var cut in new Func<float, float, FishermansStaysailMeshData>[]
            {
                BehaviorCases.CreateA,
                BehaviorCases.CreateB,
                BehaviorCases.CreateC,
            }
        )
        {
            var mesh = cut(1, 20);
            if (
                FishermansStaysailInstallationGeometry.FitError(1, -mesh.Corners[2].x, 0, 12, 8)
                    != null
                || FishermansStaysailInstallationGeometry.FitError(9, -mesh.Corners[2].x, 0, 12, 8)
                    == null
            )
                throw new Exception("Fitted cut must respect the live mast span.");
        }
        Console.WriteLine(
            "PASS: unregistered mast pair, topmast continuity, forestay exclusion and three fitted cuts."
        );
    }

    private static void CheckPlacement()
    {
        // The saved mount height and the length of the forward support are independent.
        const float mountHeight = 6;
        var axis = new Vector3(0, 0.8f, 0.6f);
        var bottom = new Vector3(2, 3, 4);
        float room = FishermansStaysailInstallationGeometry.LuffRoom(
            forePoint: bottom + axis * 10.15f,
            supportBottom: bottom,
            axis: axis
        );
        float Preview(float requested, float luff) =>
            MastFittingGeometry.PreviewHeight(
                requestedHeight: requested,
                minimumHeight: FishermansStaysailInstallationGeometry.MinimumHeight(
                    mountHeight: mountHeight,
                    room: room,
                    luff: luff
                ),
                maximumHeight: mountHeight
            );
        if (
            Math.Abs(room - 10) > 1e-5f
            || Math.Abs(Preview(requested: -5, luff: 7) - 3) > 1e-5f
            || Preview(requested: 4, luff: 7) != 4
            || Preview(requested: 9, luff: 7) != mountHeight
            || Preview(requested: -5, luff: 11) != mountHeight
        )
            throw new Exception(
                "Stay travel must end at the connected mast foot and keep oversized previews at the stay."
            );
        string Error(float luff, float drop) =>
            FishermansStaysailInstallationGeometry.FitError(
                width: 4,
                luff: luff,
                drop: drop,
                room: room - drop,
                span: 5
            );
        if (
            Error(luff: 7.019f, drop: 3) != null
            || Error(luff: 7.021f, drop: 3) != "(LUFF EXCEEDS SUPPORTED FORWARD MAST)"
            || Error(luff: 11, drop: 0) == null
            || Error(luff: 7, drop: -0.002f) != "(SAIL HEAD ABOVE STAY)"
        )
            throw new Exception(
                "Stay validation must include the installed drop and preserve clearance tolerances."
            );
    }

    private static void CheckHalyardHeight()
    {
        foreach (var up in new[] { Vector3.up, new Vector3(0.6f, 0.8f, 0) })
        foreach (float rake in new[] { 0f, -0.35f })
        {
            var axis = (up + Vector3.forward * rake).normalized;
            var face = Vector3.ProjectOnPlane(Vector3.forward, axis).normalized * 0.3f;
            var head = new Vector3(12, 18, -5);
            foreach (float anchorOffset in new[] { -2f, -0.3f, -0.15f, 0f, 0.1f })
            {
                var lead = head + axis * (anchorOffset + 0.3f) + face;
                var capped = FishermansStaysailFrameGeometry.CapLeadAtMasthead(
                    lead: lead,
                    masthead: head,
                    mastAxis: axis * 2,
                    boatUp: up
                );
                float expectedHeight = Math.Min(0, Vector3.Dot(lead - head, up));
                if (
                    Math.Abs(Vector3.Dot(capped - head, up) - expectedHeight) > 0.00001f
                    || (Vector3.ProjectOnPlane(capped - head, axis) - face).magnitude > 0.00001f
                )
                    throw new Exception(
                        "Halyard lead must stay on the spar face at or below masthead height."
                    );
            }
        }
    }
}
