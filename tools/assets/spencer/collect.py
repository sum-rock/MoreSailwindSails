"""Sample Spencer cloth in the moving swivel frame and fit the peak supports."""

import bpy
from mathutils import Matrix, Vector
from tools.assets.collector import BaseCollector
from tools.assets.mesh import CONVERSION, local_point
from tools.assets.spencer import canvas

CORNERS = dict(throat=0, peak=16, tack=255, clew=271)


class SpencerCollector(BaseCollector):
    def sample_reef(self):
        d = self.definition
        panel = d.cloth["main"]
        controls = self.objects[panel.animation_origin]
        reef = d.animation["reef"]
        if d.properties["reef"] not in controls:
            raise ValueError(
                f"properties.reef: missing {d.properties['reef']} on {controls.name}"
            )
        poses, wind = [], []
        for frame, sample in self.frames():
            obj = self.objects["main"].evaluated_get(
                bpy.context.evaluated_depsgraph_get()
            )
            if not sample:
                continue
            if abs(controls[d.properties["reef"]] - reef.fractions[len(poses)]) > 1e-4:
                raise ValueError(
                    f"Reef control disagrees with the declared fraction at frame {frame}"
                )
            origin = self.origin(panel.animation_origin)
            vertices = self.panel_vertices(
                "main", obj, origin, count=272, indices=CORNERS
            )
            if frame != reef.frames[-1]:
                transform = CONVERSION @ origin.inverted()
                poses.append(
                    dict(
                        vertices=vertices,
                        hanks=[
                            transform @ o.matrix_world.translation
                            for o in self.series["hanks"]
                        ],
                    )
                )
                wind.append(transform @ self.objects["wind"].matrix_world.translation)
        return poses, wind

    def collect(self):
        d = self.definition
        objects = self.objects
        with self.resource("cloth.main", d.cloth["main"].object_name):
            poses, wind = self.sample_reef()
        self.scene.frame_set(1)
        layer = bpy.context.view_layer
        for collection in layer.layer_collection.children:
            collection.exclude = collection.name == d.collections["animation"]
        layer.update()
        origin = self.origin("gaff")
        x, y, z = origin.translation
        self.origins.update(
            deck=Matrix.Translation((x, y, 0)), shaft=Matrix.Translation((0, 0, z))
        )
        parts = super().collect()
        parts["Sail"] = parts.pop("main")
        palette = parts.pop("Palette")
        reef = parts.pop("reef")
        if (reef - parts.pop("reefEye")).length > 0.001:
            raise ValueError(
                f"{d.asset}: reef attachment {d.attachments['reef']} misses the block eye"
            )

        def point(role):
            return local_point(origin, objects[role])

        splice_length = (point("tail0") - point("pin0")).length
        for i in range(2):
            splice = objects[f"splice{i}"]
            end = local_point(splice.matrix_world, objects[f"tail{i}"])
            if (point(f"pin{i}") - point(f"splice{i}")).length > 0.0001 or (
                end - Vector((0, splice_length, 0))
            ).length > 0.0001:
                raise ValueError(f"{d.asset}: peak support {i} misses {splice.name}")
        # Evaluated deadeye UVs vary by a few float bits across Blender runs.
        parts["Deck"]["UV"] = [
            (round(u, 5), round(v, 5)) for u, v in parts["Deck"]["UV"]
        ]
        peak_eye = parts.pop("peakEye") - point("peak")
        return dict(
            parts=parts,
            CanvasUV=canvas.deployed(d),
            Palette=palette,
            poses=poses,
            reef=reef,
            block=point("sheave"),
            sheaveRadius=objects["sheave"].dimensions.y / 2,
            spliceLength=splice_length,
            peakEye=peak_eye,
            wind=wind,
            widths=[objects[f"support{i}"].data.bevel_depth * 2 for i in range(2)],
            supports=[point(f"pin{i}") for i in range(2)],
            pivot=-y,
            deckDrop=z,
            lineFoot=self.origin("jackstay").translation.z,
            radius=objects["mast"].dimensions.x / 2,
            supportHeight=point("peak").y,
        )


def collect(*, definition):
    return SpencerCollector(definition=definition).collect()
