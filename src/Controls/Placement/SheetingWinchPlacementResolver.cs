// Allocates complete sheet pairs from matching physical mast pairs, then authored positions moving aft.
using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Controls.Configuration;
using MoreSailwindSails.Controls.Discovery;
using UnityEngine;

namespace MoreSailwindSails.Controls.Placement
{
    // Resolves native sheet pairs and validates authored pairs against the fitted aft boundary.
    internal sealed class SheetingWinchPlacementResolver
    {
        private readonly NativeWinchInventory native;
        private readonly WinchReservations ledger;
        private readonly bool forceSheetFallbacks;

        internal SheetingWinchPlacementResolver(
            NativeWinchInventory native,
            WinchReservations ledger,
            bool forceSheetFallbacks
        )
        {
            this.native = native;
            this.ledger = ledger;
            this.forceSheetFallbacks = forceSheetFallbacks;
        }

        private IEnumerable<SheetFallbackDefinition> Fallbacks(float aftBoundaryZ) =>
            SheetFallbackOrder.FromBoundary(
                fallbacks: native.Profile?.SheetFallbacks ?? Array.Empty<SheetFallbackDefinition>(),
                aftBoundaryZ: aftBoundaryZ
            );

        internal WinchResolution Resolve(
            object owner,
            Mast forward,
            Mast requested,
            WinchCandidate current,
            float aftBoundaryZ,
            NativeControlSourcePolicy sourcePolicy = NativeControlSourcePolicy.MatchingStays,
            Mast fittedMast = null
        )
        {
            var pairs = new List<WinchPlacementCandidate>();
            bool supportsActive =
                native.ActiveSupport(mast: forward) && native.ActiveSupport(mast: requested);
            if (supportsActive)
            {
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
                            var indices in NativeSheetPairing.Indices(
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
                                id: $"native/{left[indices[0]].GetInstanceID()}/{right[indices[1]].GetInstanceID()}",
                                context: $"requestedMast={requested.orderIndex}, sourceRig={mast.orderIndex}, index={indices[0]}",
                                templates: new[] { left[indices[0]], right[indices[1]] }
                            );
                            if (candidate != null)
                                pairs.Add(candidate);
                        }
                    }
                }
                // Append authored pairs moving aft from the fitted sail boundary.
                // The policy skips unavailable pairs and acquires both sides together.
                foreach (var category in Fallbacks(aftBoundaryZ: aftBoundaryZ))
                {
                    var fallback = Fallback(category: category);
                    if (fallback != null)
                        pairs.Add(fallback);
                }
            }
            var result = WinchPlacementPolicy.Resolve(
                ledger: ledger,
                owner: owner,
                current: current,
                native: pairs.ToArray()
            );
            if (!supportsActive)
                result.MissingSupports++;
            return result;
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

        private WinchPlacementCandidate Fallback(SheetFallbackDefinition category)
        {
            var pair = category.Fallback;
            var definitions = new[] { pair.Port, pair.Starboard };
            var template = Template(pair: pair);
            if (!template)
                return null;
            var rotation = native.Rotation(c: template);
            var seats = definitions
                .Select(
                    (definition, index) =>
                        new WinchSeat(
                            identity: category.FallbackName + "/" + index,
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
                Id = category.FallbackName,
                Context =
                    $"fallback={category.FallbackName}, templateRig={pair.TemplateMast}, role={pair.TemplateRole}, index={pair.TemplateIndex}",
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
