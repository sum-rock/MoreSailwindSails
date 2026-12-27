// Lists complete sheet pairs from matching physical mast pairs, then authored positions moving aft.
using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Controls.Configuration;
using MoreSailwindSails.Controls.Discovery;
using UnityEngine;

namespace MoreSailwindSails.Controls.Placement
{
    // Resolves native sheet pairs and validates authored pairs against the fitted aft boundary.
    internal sealed class SheetResolver
    {
        private readonly NativeWinchInventory native;
        private readonly bool forceSheetFallbacks;

        internal SheetResolver(NativeWinchInventory native, bool forceSheetFallbacks)
        {
            this.native = native;
            this.forceSheetFallbacks = forceSheetFallbacks;
        }

        private IEnumerable<SheetFallbackPair> Fallbacks(float aftBoundaryZ) =>
            SheetFallbackOrder.FromBoundary(
                fallbacks: native.Profile?.SheetFallbacks ?? Array.Empty<SheetFallbackPair>(),
                aftBoundaryZ: aftBoundaryZ
            );

        internal IReadOnlyList<WinchPlacementCandidate> Resolve(
            Mast forward,
            Mast requested,
            float aftBoundaryZ,
            out bool supportsActive,
            NativeControlSourcePolicy sourcePolicy = NativeControlSourcePolicy.MatchingStays,
            Mast fittedMast = null
        )
        {
            var pairs = new List<WinchPlacementCandidate>();
            supportsActive =
                native.ActiveSupport(mast: forward) && native.ActiveSupport(mast: requested);
            if (!supportsActive)
                return pairs;
            if (!forceSheetFallbacks)
            {
                foreach (
                    var mast in native.ControlSources(
                        forward: forward,
                        requested: requested,
                        policy: sourcePolicy,
                        fittedMast: fittedMast
                    )
                )
                {
                    var left = mast.leftAngleWinch ?? Array.Empty<GPButtonRopeWinch>();
                    var right = mast.rightAngleWinch ?? Array.Empty<GPButtonRopeWinch>();
                    foreach (
                        var index in NativeSheetPairing.Indices(
                            port: left,
                            starboard: right,
                            usable: native.TemplateUsable,
                            invalid: index =>
                                native.Diagnose(
                                    key: $"pair/{mast.GetInstanceID()}/{index}",
                                    message: $"Unmatched native sheet pair: boat={native.Boat.name}, source={mast.orderIndex}, index={index}."
                                )
                        )
                    )
                    {
                        var candidate = native.Candidate(
                            id: $"native/{left[index].GetInstanceID()}/{right[index].GetInstanceID()}",
                            context: $"requestedMast={requested.orderIndex}, sourceRig={mast.orderIndex}, index={index}",
                            templates: new[] { left[index], right[index] }
                        );
                        if (candidate != null)
                            pairs.Add(candidate);
                    }
                }
            }
            // Append authored pairs moving aft from the fitted sail boundary.
            // The allocator skips unavailable pairs and acquires both sides together.
            foreach (var pair in Fallbacks(aftBoundaryZ: aftBoundaryZ))
            {
                var fallback = Fallback(pair: pair);
                if (fallback != null)
                    pairs.Add(fallback);
            }
            return pairs;
        }

        private GPButtonRopeWinch Template(SheetFallbackPair pair)
        {
            if (pair == null)
                return null;
            var mast = native.Mast(id: pair.TemplateMast);
            var sources = NativeWinchInventory.Sources(mast: mast, role: pair.TemplateRole);
            if (sources == null || pair.TemplateIndex >= sources.Length)
                return null;
            var template = sources[pair.TemplateIndex];
            // A donor can be occupied or on an unfitted mast; only the destination is reserved.
            return native.TemplateUsable(control: template) ? template : null;
        }

        private WinchPlacementCandidate Fallback(SheetFallbackPair pair)
        {
            var definitions = new[] { pair.Port, pair.Starboard };
            var template = Template(pair: pair);
            if (!template)
                return null;
            var rotation = native.Rotation(c: template);
            var seats = definitions
                .Select(
                    (definition, index) =>
                        new WinchSeat(
                            identity: pair.FallbackName + "/" + index,
                            aliases: null,
                            position: definition.Position(offset: pair.Offset),
                            rotation: definition.Rotation(
                                sourceNormal: pair.SourceNormal,
                                templateRotation: rotation
                            )
                        )
                )
                .ToArray();
            return new WinchPlacementCandidate
            {
                Id = pair.FallbackName,
                Context =
                    $"fallback={pair.FallbackName}, templateRig={pair.TemplateMast}, role={pair.TemplateRole}, index={pair.TemplateIndex}",
                Fallback = true,
                Templates = new[] { template, template },
                Seats = seats,
                Supported = definitions.All(definition =>
                    definition.Supports.All(id => native.ActiveSupport(mast: native.Mast(id: id)))
                ),
                Vacant = seats.All(native.Available),
            };
        }
    }
}
