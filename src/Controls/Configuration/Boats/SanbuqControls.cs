// Owns Sanbuq's authored sheet pairs and generated/manual halyard fallbacks.
using System.Collections.Generic;
using UnityEngine;

namespace MoreSailwindSails.Controls.Configuration.Boats
{
    // Supplies hull-mounted sheet pairs and per-base-mast halyard seats.
    internal static class SanbuqControls
    {
        internal static readonly BoatControlDefinition Definition = new BoatControlDefinition(
            ancestry: new MastAncestry(
                mastParents: new Dictionary<int, int>
                {
                    { 10, -1 },
                    { 11, -1 },
                    { 12, -1 },
                    { 55, -1 },
                    { 69, -1 },
                    { 13, 10 },
                    { 14, 11 },
                    { 51, -1 },
                    { 62, -1 },
                    { 64, 51 },
                    { 59, 55 },
                    { 70, 69 },
                    { 80, 12 },
                }
            ),
            sheetFallbacks: new[]
            {
                new SheetFallbackDefinition(
                    name: "Midships",
                    fallback: new SheetFallbackPair(
                        // Same inspected native donor and mounting frame as the stern pair.
                        templateMast: 12,
                        templateRole: WinchRole.Left,
                        templateIndex: 0,
                        sourceNormal: new Vector3(0.06932204f, 0.99134989f, 0.11144437f),
                        offset: 0.065328836f,
                        // F9 #3/#4 on structure/Cube_013, 2026-10-20; average |X|, Y/Z
                        // and mirrored normals to make the pair symmetric across boat X=0.
                        port: new SheetFallbackSeat(
                            contact: new Vector3(-2.2968935f, 2.4462205f, 0.385985f),
                            normal: new Vector3(0.999634f, 0f, -0.0270515f)
                        ),
                        starboard: new SheetFallbackSeat(
                            contact: new Vector3(2.2968935f, 2.4462205f, 0.385985f),
                            normal: new Vector3(-0.999634f, 0f, -0.0270515f)
                        )
                    )
                ),
                new SheetFallbackDefinition(
                    name: "MidshipsAft",
                    fallback: new SheetFallbackPair(
                        // Same inspected native donor and mounting frame as the stern pair.
                        templateMast: 12,
                        templateRole: WinchRole.Left,
                        templateIndex: 0,
                        sourceNormal: new Vector3(0.06932204f, 0.99134989f, 0.11144437f),
                        offset: 0.065328836f,
                        // F9 #2/#3 on structure/Cube_013, 2026-11-10; average |X|, Y/Z
                        // and mirror across boat X=0. Both captures share the same normal.
                        port: new SheetFallbackSeat(
                            contact: new Vector3(-2.418497f, 3.3136765f, -2.679495f),
                            normal: new Vector3(0f, 0.999992f, 0.003991f)
                        ),
                        starboard: new SheetFallbackSeat(
                            contact: new Vector3(2.418497f, 3.3136765f, -2.679495f),
                            normal: new Vector3(0f, 0.999992f, 0.003991f)
                        )
                    )
                ),
                new SheetFallbackDefinition(
                    name: "Aft",
                    fallback: new SheetFallbackPair(
                        // Same inspected native donor and mounting frame as the stern pair.
                        templateMast: 12,
                        templateRole: WinchRole.Left,
                        templateIndex: 0,
                        sourceNormal: new Vector3(0.06932204f, 0.99134989f, 0.11144437f),
                        offset: 0.065328836f,
                        // F9 #7/#8 (superseding #4/#5) on structure/Cube_013, 2026-11-10; average |X|, Y/Z
                        // and mirror across boat X=0. Both captures share the same normal.
                        port: new SheetFallbackSeat(
                            contact: new Vector3(-2.4448315f, 3.324036f, -5.2734345f),
                            normal: new Vector3(0f, 0.999992f, 0.003991f)
                        ),
                        starboard: new SheetFallbackSeat(
                            contact: new Vector3(2.4448315f, 3.324036f, -5.2734345f),
                            normal: new Vector3(0f, 0.999992f, 0.003991f)
                        )
                    )
                ),
                new SheetFallbackDefinition(
                    name: "Stern",
                    fallback: new SheetFallbackPair(
                        // Sailwind 0.39.2: rope_winch_back_angle_left (1); inspected 2026-10-20.
                        // Boat-local +Z normal and rendered rear depth at native scale.
                        templateMast: 12,
                        templateRole: WinchRole.Left,
                        templateIndex: 0,
                        sourceNormal: new Vector3(0.06932204f, 0.99134989f, 0.11144437f),
                        offset: 0.065328836f,
                        // F9 #2/#1 on structure/Cube_013, 2026-10-20; average |X|, Y/Z
                        // and mirrored normals to make the pair symmetric across boat X=0.
                        port: new SheetFallbackSeat(
                            contact: new Vector3(-2.073849f, 3.511429f, -10.657480f),
                            normal: new Vector3(0.998812f, 0f, 0.0487285f)
                        ),
                        starboard: new SheetFallbackSeat(
                            contact: new Vector3(2.073849f, 3.511429f, -10.657480f),
                            normal: new Vector3(-0.998812f, 0f, 0.0487285f)
                        )
                    )
                ),
                new SheetFallbackDefinition(
                    name: "SternAft",
                    fallback: new SheetFallbackPair(
                        // Same inspected native donor and mounting frame as the stern pair.
                        templateMast: 12,
                        templateRole: WinchRole.Left,
                        templateIndex: 0,
                        sourceNormal: new Vector3(0.06932204f, 0.99134989f, 0.11144437f),
                        offset: 0.065328836f,
                        // F9 #9/#10 on structure/Cube_013, 2026-11-10; average |X|, Y/Z
                        // and reflected normals to mirror across boat X=0.
                        port: new SheetFallbackSeat(
                            contact: new Vector3(-2.0230825f, 3.637566f, -11.659580f),
                            normal: new Vector3(0.998411f, 0.018453f, 0.053246f)
                        ),
                        starboard: new SheetFallbackSeat(
                            contact: new Vector3(2.0230825f, 3.637566f, -11.659580f),
                            normal: new Vector3(-0.998411f, 0.018453f, 0.053246f)
                        )
                    )
                ),
            },
            halyardFallbacks: HalyardFallbacks()
        );

        private static HalyardFallbackDefinition[] HalyardFallbacks() =>
            new HalyardFallbackDefinition[]
            {
                // Generated by mss generate-fallback-halyards sanbuq.
                // Sailwind_Data/level24 sha256=dc76290ed188bf4f017489428c2b610dbe0f98628debe9ce7e5253ff0d8e0974
                // BepInEx/plugins/ShipyardExpansion/shipyard_expansion.assets sha256=6894f7ca439b489c82a1b2f3d0c0c7f5821b9d08342b736e3c525dde0e64dbab
                // Sanbuq mast 10; template level24:177917; clearance 0.01 m
                new HalyardFallbackDefinition(
                    mast: 10,
                    fallback: new HalyardFallbackSeat(
                        contact: new Vector3(0.297488332f, 4.42799997f, 4.98063326f),
                        normal: new Vector3(0.980758965f, 0.00734848296f, 0.195084125f),
                        sourceNormal: new Vector3(4.93781087e-08f, -1.1920929e-07f, -1f),
                        offset: 0.0819172338f,
                        templateIndex: 0
                    )
                ),
                // Retained manual fallback; generator found no clear seat within the default height range.
                new HalyardFallbackDefinition(
                    mast: 11,
                    fallback: new HalyardFallbackSeat(
                        // F9 capture #3, structure/mast_1, 2026-10-07.
                        contact: new Vector3(-0.000560f, 4.040192f, -0.299039f),
                        normal: new Vector3(-0.195080f, 0.008149f, -0.980753f),
                        sourceNormal: new Vector3(0f, 0f, -1f),
                        offset: 0.08191725f,
                        templateIndex: 0
                    )
                ),
                // Sanbuq mast 12; template level24:177920; clearance 0.01 m
                new HalyardFallbackDefinition(
                    mast: 12,
                    fallback: new HalyardFallbackSeat(
                        contact: new Vector3(0.28484115f, 4.51301003f, -9.16333199f),
                        normal: new Vector3(0.980710149f, -0.00727088703f, -0.195332408f),
                        sourceNormal: new Vector3(-1f, 1.1920929e-07f, -1.68587391e-07f),
                        offset: 0.0630132556f,
                        templateIndex: 0
                    )
                ),
                // Sanbuq mast 51; template CAB-027b2b1c061051d0fa7aa2e47cc92195:1712435932837384922; clearance 0.01 m
                new HalyardFallbackDefinition(
                    mast: 51,
                    fallback: new HalyardFallbackSeat(
                        contact: new Vector3(-0.266421109f, 4.73787594f, 8.05566311f),
                        normal: new Vector3(-0.831440449f, 0.0083510438f, -0.555551112f),
                        sourceNormal: new Vector3(5.85819919e-07f, -5.9604556e-08f, -1f),
                        offset: 0.081917055f,
                        templateIndex: 0
                    )
                ),
                // Retained manual fallback; generator found no clear seat within the default height range.
                new HalyardFallbackDefinition(
                    mast: 55,
                    fallback: new HalyardFallbackSeat(
                        // F9 capture #2 supersedes #1 on SE_cols_sanbuq/mizzen_mast2.
                        contact: new Vector3(0.008465f, 4.537066f, -8.221054f),
                        normal: new Vector3(0.195080f, 0.007966f, -0.980755f),
                        sourceNormal: new Vector3(0f, 0f, -1f),
                        // Installed SE reef mesh rear bound -0.063862, scale 1.282720.
                        offset: 0.08191708f,
                        templateIndex: 0
                    )
                ),
                // Sanbuq mast 62; template CAB-027b2b1c061051d0fa7aa2e47cc92195:-4392160088757539438; clearance 0.01 m
                new HalyardFallbackDefinition(
                    mast: 62,
                    fallback: new HalyardFallbackSeat(
                        contact: new Vector3(0.230498224f, 3.67352414f, 9.14653301f),
                        normal: new Vector3(0.831443191f, -0.164701745f, 0.530636907f),
                        sourceNormal: new Vector3(1.16914393e-07f, 0.309017152f, -0.95105648f),
                        offset: 0.0829170272f,
                        templateIndex: 0
                    )
                ),
                // Sanbuq mast 69; template CAB-027b2b1c061051d0fa7aa2e47cc92195:3744291732535404025.
                new HalyardFallbackDefinition(
                    mast: 69,
                    fallback: new HalyardFallbackSeat(
                        // F9 capture #8, SE_cols_sanbuq/mizzen_mast, 2026-10-21.
                        contact: new Vector3(-0.219128f, 4.053619f, -5.133003f),
                        normal: new Vector3(-0.555551f, 0.008284f, -0.831441f),
                        sourceNormal: new Vector3(1.68587405e-07f, -1.19209282e-07f, -1f),
                        offset: 0.0819170624f,
                        templateIndex: 0
                    )
                ),
            };
    }
}
