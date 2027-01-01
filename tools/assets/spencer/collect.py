"""Sample Spencer cloth in the moving swivel frame and fit the peak supports."""

import bpy
from mathutils import Vector
from tools.assets.collector import BaseCollector
from tools.assets.mesh import CONVERSION, local_point
from tools.assets.spencer import canvas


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
            vertices = self.panel_vertices("main", obj, origin)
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
        self.scene.frame_set(d.rest_frame)
        layer = bpy.context.view_layer
        for collection in layer.layer_collection.children:
            collection.exclude = collection.name == d.collections["animation"]
        layer.update()
        origin = self.origin("gaff")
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
            sheaveRadius=self.measure("sheaveRadius"),
            spliceLength=splice_length,
            peakEye=peak_eye,
            wind=wind,
            widths=[objects[f"support{i}"].data.bevel_depth * 2 for i in range(2)],
            supports=[point(f"pin{i}") for i in range(2)],
            pivot=self.measure("pivot"),
            deckDrop=self.measure("deckDrop"),
            lineFoot=self.measure("lineFoot"),
            radius=self.measure("radius"),
            supportHeight=point("peak").y,
        )


def collect(*, definition):
    return SpencerCollector(definition=definition).collect()
