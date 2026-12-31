// Checks native recoloring, private textures and material sharing for multi-renderer sails.
using System;
using System.Linq;
using System.Reflection;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.Compatibility;

internal static class NativeAppearanceChecks
{
    internal static void Run(Assembly assembly)
    {
        foreach (string family in new[] { "FishermansFlyingSail", "FishermansStaysail" })
        {
            var appearance = assembly.GetType(
                $"MoreSailwindSails.Sails.{family}.{family}Appearance",
                true
            );
            var calls = CalledMethods(
                    appearance.GetMethod("Configure", BindingFlags.Static | BindingFlags.NonPublic)
                )
                .ToArray();
            int recolor = Array.FindIndex(
                calls,
                m => m.Name == "ChangeSailColor" && m.DeclaringType.Name == "Sail"
            );
            int sync = Array.FindIndex(
                calls,
                m => m.Name == "SyncColor" && m.DeclaringType.Name == family + "Rig"
            );
            if (recolor < 0 || sync <= recolor)
                throw new Exception(
                    $"{family} must isolate the donor material before applying the canvas."
                );
            var restore = CalledMethods(calls[sync]).ToArray();
            if (
                !restore.Any(m => m.Name == "get_sharedMaterial")
                || !restore.Any(m => m.DeclaringType.Name == "SailTexture" && m.Name == "Apply")
                || restore.Count(m => m.Name == "set_sharedMaterial")
                    != (family == "FishermansFlyingSail" ? 2 : 0)
            )
                throw new Exception($"{family} must restore the canvas on its deployed renderers.");
            if (family == "FishermansStaysail")
            {
                var reefing = assembly.GetType($"{appearance.Namespace}.{family}Reefing", true);
                var bundle = CalledMethods(
                        reefing.GetMethod(
                            "DrawBundle",
                            BindingFlags.Instance | BindingFlags.NonPublic
                        )
                    )
                    .ToArray();
                if (
                    bundle.Any(m => m.Name == "get_whiteTexture")
                    || !bundle.Any(m => m.DeclaringType.Name == "SailTexture" && m.Name == "Apply")
                    || !bundle.Any(m => m.Name == "set_color")
                )
                    throw new Exception(
                        "The struck staysail must use its own canvas and the current dye."
                    );
            }
            // Verify the installed native behavior relied on for donor isolation.
            var nativeRecolor = calls.First(m => m.Name == "ChangeSailColor");
            if (
                !CalledMethods(nativeRecolor)
                    .Any(m => m.DeclaringType.Name == "Renderer" && m.Name == "get_material")
            )
                throw new Exception("Native recoloring no longer obtains a private material.");
        }
        Console.WriteLine(
            "PASS: native material isolation, authored canvas initialization and reefed material sharing; live appearance remains an in-game check."
        );
    }
}
