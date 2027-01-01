using System;
using System.Linq;
using MoreSailwindSails.Boats;
using MoreSailwindSails.FishermansStay;
using MoreSailwindSails.FishermansStay.Configuration;
using MoreSailwindSails.FishermansStay.Configuration.Boats;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks.FishermansStay;

internal static class StayChecks
{
    internal static void Run()
    {
        var slope = (Vector3.forward + Vector3.up).normalized;
        var rolled = FishermansStayGeometry.FrameUp(
            donorUp: Vector3.right,
            donorRight: Vector3.down,
            forward: slope
        );
        Check(
            (rolled - Vector3.right).sqrMagnitude < 1e-6f,
            "Sloping stays must preserve a native donor's quarter-turn roll."
        );
        var steep = FishermansStayGeometry.FrameUp(
            donorUp: Vector3.forward,
            donorRight: Vector3.right,
            forward: Vector3.forward
        );
        Check(
            (steep - Vector3.up).sqrMagnitude < 1e-6f,
            "A donor up axis along the stay must still produce a usable preview frame."
        );
        var measurements = StaySparMeasurement.Load();
        var oldSnapshot = Enumerable.Repeat(1, 20).ToArray();
        Check(
            FishermansStaySaveState.RestoreOption(oldSnapshot, 20) == 0
                && FishermansStaySaveState.RestoreOption(oldSnapshot, 21) == 0,
            "Cancellation of a pre-stay snapshot retained a preview selection."
        );
        var newSnapshot = oldSnapshot.Concat(new[] { 3, 0 }).ToArray();
        Check(
            FishermansStaySaveState.RestoreOption(newSnapshot, 20) == 3
                && FishermansStaySaveState.RestoreOption(newSnapshot, 21) == 0
                && FishermansStaySaveState.RestoreOption(null, 20) == 0,
            "Saved stay choices or empty snapshots were not restored correctly."
        );
        int variants = 0,
            fallback = 0;
        int[] counts = { 24, 9, 9, 26, 3, 8, 14, 3, 2, 1, 2, 2, 6 };
        var boats = BoatCatalog.All.Where(b => b.StayProfile != null).ToArray();
        for (int boatIndex = 0; boatIndex < boats.Length; boatIndex++)
        {
            var boat = boats[boatIndex];
            var masts = measurements[boat.BoatName];
            var stays = boat.StayProfile.Stays.SelectMany(g => g.Variants).ToArray();
            Check(
                stays.Length == counts[boatIndex],
                "Stay variant coverage changed: " + boat.BoatName
            );
            Check(
                stays
                    .Select(s => s.MountIndex)
                    .Distinct()
                    .SequenceEqual(
                        Enumerable.Range(128, stays.Select(s => s.MountIndex).Distinct().Count())
                    ),
                "Stable stay mount slots changed."
            );
            foreach (var stay in stays)
            {
                var fore = masts[stay.Fore].Point(stay.ForePoint);
                var aftSpar = masts[stay.Aft];
                var aft = aftSpar.Point(stay.AftPoint);
                Check(
                    OnSegment(fore, masts[stay.Fore]) && OnSegment(aft, aftSpar),
                    "Attachment left a physical spar."
                );
                var down = (aftSpar.Bottom - aftSpar.Top).normalized;
                if (stay.AlignGuideHeightToAftAnchor)
                {
                    var guide = FishermansStayGeometry.AlignGuideHeight(aftSpar.Guide, aft, -down);
                    Check(
                        Math.Abs(Vector3.Dot(guide - aft, down)) < 0.00001f
                            && Vector3.ProjectOnPlane(guide - aftSpar.Guide, down).magnitude
                                < 0.00001f,
                        "Aligned guide changed radial offset or missed attachment height."
                    );
                    var pose = new Vector3(25f, -8f, 17f);
                    Check(
                        (
                            FishermansStayGeometry.AlignGuideHeight(
                                Rotate(aftSpar.Guide) + pose,
                                Rotate(aft) + pose,
                                Rotate(-down)
                            ) - (Rotate(guide) + pose)
                        ).magnitude < 0.00001f,
                        "Aligned halyard guide drifted with boat pose."
                    );
                }
                else
                {
                    Check(
                        Math.Abs(Vector3.Dot(aft - aftSpar.Guide, down)) < 0.025f,
                        "Aft anchor left the authored halyard height."
                    );
                    float angle = Angle(fore - aft, down);
                    if (Math.Abs(angle - 70f) > 0.02f)
                    {
                        Check(angle < 70, "Fallback must steepen toward the shorter foremast.");
                        Check(
                            (fore - masts[stay.Fore].Top).magnitude < 0.002f,
                            "Fallback must meet the foremast head."
                        );
                        fallback++;
                    }
                    Check(fore.y < aft.y, "Stay must descend toward the foremast.");
                }
                // Fitted continuations must not disable a stay on a lower section.
                foreach (
                    var upper in masts.Values.Where(m =>
                        m.Parents.Contains(stay.Aft) || m.Parents.Contains(stay.Fore)
                    )
                )
                    Check(
                        !stay.Forbidden.Contains(upper.Id),
                        "A connected topmast disables a lower stay."
                    );
                Check(
                    stay.Required.Contains(stay.Fore) && stay.Required.Contains(stay.Aft),
                    "Missing supporting section dependency."
                );
                foreach (int endpoint in new[] { stay.Fore, stay.Aft })
                    Check(
                        masts[endpoint].Parents.All(stay.Required.Contains),
                        $"Stay {boat.BoatName}/{stay.MountIndex} omitted a supporting mast prerequisite."
                    );
                var shifted = new Vector3(150, -12, 78);
                float span = FishermansStayGeometry.Span(aft, fore);
                var center = new Vector3(1, -2, -3);
                var scale = FishermansStayGeometry.RopeScale(
                    span: span,
                    length: 10,
                    transverse: new Vector3(2, 3, 4)
                );
                var offset = FishermansStayGeometry.RopeOffset(
                    center: center,
                    maxZ: 2,
                    scale: scale
                );
                Vector3 Fit(float z) =>
                    offset + new Vector3(center.x * scale.x, center.y * scale.y, z * scale.z);
                Check(
                    scale.x == 2
                        && scale.y == 3
                        && Fit(2).magnitude < 0.00001f
                        && (aft + (aft - fore).normalized * Fit(-8).z - fore).magnitude < 0.00001f,
                    "Offset donor rope must retain its thickness and meet both configured endpoints."
                );

                Check(
                    Math.Abs(
                        span
                            - FishermansStayGeometry.Span(
                                Rotate(aft) + shifted,
                                Rotate(fore) + shifted
                            )
                    ) < 0.0001f,
                    "Stay span changed with boat pose."
                );
                variants++;
            }
        }
        Check(fallback == 22, "Shorter-foremast fallback coverage changed.");
        // The large dhow's foremast capsules extend 6.7 cm beyond the rendered
        // end rings. Both upright and raked options must use the visible spar.
        var dhowSpars = measurements["BOAT dhow large (30)"];
        foreach (int id in new[] { 0, 1 })
            Check(
                !OnSegment(dhowSpars[id].Point(new Vector3(-0.006836f, 0f, 2.29f)), dhowSpars[id]),
                "Large dhow capsule tip incorrectly accepted as a visible masthead."
            );
        Check(
            LargeDhowStays
                .Definition.Stays.SelectMany(g => g.Variants)
                .Count(s => s.Fore == 0 || s.Fore == 1) == 8,
            "Missing large dhow foremast endpoint coverage."
        );
        // Actual Brig coordinates straddle the boundary: the same authored aft
        // anchor meets a bare foremast head, or the preferred line on its topmast.
        var brig = boats[0].StayProfile.Stays[0].Variants;
        var bare = brig.Single(s => s.MountIndex == 129);
        var tall = brig.Single(s => s.MountIndex == 131);
        var data = measurements[boats[0].BoatName];
        var start = data[bare.Aft].Point(bare.AftPoint);
        var target = data[tall.Fore].Point(tall.ForePoint);
        var direction = (data[bare.Aft].Bottom - data[bare.Aft].Top).normalized;
        Check(
            Angle(data[bare.Fore].Point(bare.ForePoint) - start, direction) < 70,
            "Bare foremast did not steepen the stay."
        );
        Check(
            Math.Abs(Angle(target - start, direction) - 70) < 0.02,
            "Topmast lost the preferred angle."
        );
        Check(
            FishermansStayGeometry.OnSpar(new Vector3(0, 0, 10), new Vector3(0, 0, 5), 2, 10, 0.1f),
            "Exact masthead attachment rejected."
        );
        Check(
            !FishermansStayGeometry.OnSpar(
                new Vector3(0, 0, 10.1f),
                new Vector3(0, 0, 5),
                2,
                10,
                0.1f
            ),
            "Floating attachment accepted."
        );
        Reject(() => FishermansStayGeometry.Span(Vector3.zero, Vector3.zero));
        Reject(() => FishermansStayGeometry.Span(new Vector3(float.NaN, 0, 0), Vector3.zero));
        var sample = brig[0];
        Reject(() =>
            new FishermansStayVariantDefinition(
                mountIndex: 128,
                donor: 15,
                label: "bad",
                fore: 3,
                forePoint: Vector3.zero,
                foreCollarRadius: 0.1f,
                aft: 5,
                aftPoint: Vector3.zero,
                aftCollarRadius: 0.1f,
                extendedGuide: false,
                guideIndex: 0,
                required: new[] { 3, 5 },
                forbidden: new[] { 5 }
            )
        );
        Reject(() =>
            new FishermansStayDefinition(
                stays: new[] { new FishermansStayGroupDefinition("test", new[] { sample, sample }) }
            )
        );
        Reject(() =>
            new FishermansStayDefinition(
                stays: new[]
                {
                    new FishermansStayGroupDefinition(label: "first", variants: new[] { sample }),
                    new FishermansStayGroupDefinition(label: "second", variants: new[] { sample }),
                }
            )
        );
        Console.WriteLine(
            $"PASS: {variants} authored stays across {boats.Length} Fisherman boat profiles, {fallback} masthead fallbacks, physical endpoints, topmast dependencies, stable IDs and pose invariance."
        );
    }

    private static float Angle(Vector3 a, Vector3 b) =>
        (float)(
            Math.Acos(Math.Max(-1, Math.Min(1, Vector3.Dot(a.normalized, b.normalized))))
            * 180
            / Math.PI
        );

    private static bool OnSegment(Vector3 p, StaySparMeasurement s)
    {
        var axis = s.Top - s.Bottom;
        float t = Vector3.Dot(p - s.Bottom, axis) / axis.sqrMagnitude;
        return t >= -0.001f && t <= 1.001f && (p - (s.Bottom + axis * t)).magnitude < 0.002f;
    }

    private static Vector3 Rotate(Vector3 p) => new Vector3(p.y, p.z, p.x);

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }

    private static void Reject(Action action)
    {
        try
        {
            action();
        }
        catch (ArgumentException)
        {
            return;
        }
        throw new Exception("Invalid stay definition accepted.");
    }
}
