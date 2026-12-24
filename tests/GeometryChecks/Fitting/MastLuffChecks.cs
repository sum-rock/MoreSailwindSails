// Exercises physical mast identity and deployed luff intervals in either fitting order.
using System;
using MoreSailwindSails.Boats.Rigging;
using MoreSailwindSails.Sails.Utils.Fitting;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks.Fitting;

internal static class MastLuffChecks
{
    internal static void Run()
    {
        CheckTopsailIntervals();
        CheckLuffIntervals();
    }

    private static void CheckTopsailIntervals()
    {
        var hierarchy = new MastSectionHierarchy<string>(
            fitted: new[] { "main", "top", "fore" },
            requirements: section => section == "top" ? new[] { "main" } : Array.Empty<string>()
        );
        // The mast head is at 10, the throat at 9 and the topsail tip at 14.
        // The other sail hangs from a connected section whose head is at 18.
        foreach (var axis in new[] { Vector3.up, new Vector3(x: 0, y: .8f, z: .6f) })
        {
            MastLuff<string> Edge(float mast, float throat, float luff, float rise)
            {
                var frame = Matrix4x4.identity;
                frame.SetColumn(2, (Vector4)axis);
                frame.SetColumn(3, (Vector4)(axis * mast));
                return MastLuff<string>.FromMast(
                    section: mast == 10 ? "main" : "top",
                    mastFrame: frame,
                    throat: throat - mast,
                    luff: luff,
                    rise: rise
                );
            }
            var gaff = Edge(mast: 10, throat: 9, luff: 6, rise: 5);
            var unrelated = new MastLuff<string>(section: "fore", head: gaff.Head, foot: gaff.Foot);
            if (
                gaff.SharesMast(other: unrelated, hierarchy: hierarchy)
                || unrelated.SharesMast(other: gaff, hierarchy: hierarchy)
            )
                throw new Exception("Identical luffs on separate masts must stay independent.");
            void Check(MastLuff<string> other, bool expected)
            {
                foreach (bool reverse in new[] { false, true })
                {
                    var first = reverse ? other : gaff;
                    var second = reverse ? gaff : other;
                    if (
                        !first.SharesMast(other: second, hierarchy: hierarchy)
                        || first.Overlaps(other: second, axis: axis) != expected
                    )
                        throw new Exception("Incorrect topsail reservation across mast sections.");
                }
            }
            Check(Edge(mast: 18, throat: 13, luff: 2, rise: 0), expected: true);
            Check(Edge(mast: 18, throat: 16, luff: 1.9f, rise: 0), expected: false);
            Check(Edge(mast: 10, throat: 10, luff: .5f, rise: 0), expected: true);
            Check(Edge(mast: 10, throat: 2, luff: 1, rise: 0), expected: false);
            Check(Edge(mast: 10, throat: 2, luff: 1, rise: 2), expected: true);
            if (axis == Vector3.up)
                Check(Edge(mast: 18, throat: 16, luff: 2, rise: 0), expected: true);
        }
        Console.WriteLine("PASS: topsail luffs reserve their full span in both fitting orders.");
    }

    private static void CheckLuffIntervals()
    {
        // A staysail luff spans heights 8..12. Include separated, touching,
        // partially overlapping and contained gaff/spritsail luffs in both orders.
        var cases = new[]
        {
            (Bottom: 0f, Top: 7.9f, Overlap: false),
            (Bottom: 0f, Top: 8f, Overlap: true),
            (Bottom: 4f, Top: 9f, Overlap: true),
            (Bottom: 9f, Top: 11f, Overlap: true),
            (Bottom: 0f, Top: 15f, Overlap: true),
            (Bottom: 12f, Top: 15f, Overlap: true),
            (Bottom: 12.1f, Top: 15f, Overlap: false),
        };
        foreach (float rake in new[] { -20f, 0f, 25f })
        {
            var rotation =
                MoreSailwindSails.Sails.LooseFootedSpritsail.LooseFootedSpritsailSailingGeometry.PivotRotation(
                    center: Vector3.zero,
                    axis: Vector3.right,
                    degrees: rake
                );
            var offset = new Vector3(x: 120f, y: 30f, z: -70f);
            Vector3 Point(float height) =>
                offset + rotation.MultiplyVector(vector: Vector3.up * height);
            var axis = rotation.MultiplyVector(vector: Vector3.up);
            foreach (var item in cases)
            foreach (bool reverse in new[] { false, true })
            {
                var stay = new MastLuff<string>(section: "main", head: Point(12), foot: Point(8));
                var other = new MastLuff<string>(
                    section: "main",
                    head: Point(item.Top),
                    foot: Point(item.Bottom)
                );
                var first = reverse ? other : stay;
                var second = reverse ? stay : other;
                if (first.Overlaps(other: second, axis: axis) != item.Overlap)
                    throw new Exception(
                        "Luff overlap changed with rake, position or installation order."
                    );
            }
        }
        Console.WriteLine(
            "PASS: separated, touching, crossing and contained luffs in both orders on upright/raked masts."
        );
    }
}
