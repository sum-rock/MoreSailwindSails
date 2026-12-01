// Exercises physical station selection independently of boat profiles and world orientation.
using System;
using MoreSailwindSails.Sails.FishermansFlyingSail;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks.FishermansFlyingSail;

internal static class RigChecks
{
    internal static void Run()
    {
        var axis = new Vector3(0, 1, -0.2f);
        Vector3 Section(float station, float height) =>
            FishermansFlyingSailMastInstallationGeometry.Station(
                new Vector3(0, 0, station) + height * axis,
                axis,
                height
            );
        var sections = new[]
        {
            Section(2, 12),
            Section(0, 5),
            Section(0, 20),
            Section(-9, 14),
            Section(-4, 16),
            Section(-4, 8),
            new Vector3(0, float.NaN, -1),
            Section(0, 30), // Detached section aligned with the forward mast.
        };
        var roots = new[] { "bow", "fore", "fore", "stern", "main", "main", null, "detached" };
        foreach (int mounted in new[] { 1, 2 })
            if (
                !FishermansFlyingSailMastInstallationGeometry.SelectMastheads(
                    sections,
                    roots,
                    mounted,
                    out int fore,
                    out int aft
                )
                || fore != 2
                || aft != 4
            )
                throw new Exception(
                    "Expected highest heads on the mounted and nearest aft physical masts."
                );
        if (
            FishermansFlyingSailMastInstallationGeometry.SelectMastheads(
                sections,
                roots,
                3,
                out _,
                out _
            )
            || FishermansFlyingSailMastInstallationGeometry.SelectMastheads(
                new[] { sections[1], sections[2] },
                new[] { "fore", "fore" },
                0,
                out _,
                out _
            )
        )
            throw new Exception(
                "An aftmost mast or a lone raked mast cannot supply its own aft support."
            );
    }
}
