"""Sample the cloth simulations and moving spars in one forward pass."""

import bpy
from tools.assets.validation import wind_centers
from tools.assets.gaff import canvas, reef, rigging
from tools.assets.mesh import CONVERSION, unity, sensor
from tools.assets.collector import BaseCollector
from mathutils import Matrix, Vector


def scale_parts(data, scale):
    for mesh in data.values():
        if isinstance(mesh, dict) and "Vertices" in mesh:
            mesh["RestTransform"].translation *= scale
            mesh["Vertices"] = [tuple(x * scale for x in v) for v in mesh["Vertices"]]
            for key in ("BoundsMin", "BoundsMax"):
                mesh[key] = [x * scale for x in mesh[key]]
    data["GaffLength"] *= scale


class GaffCollector(BaseCollector):
    def collect_cloth(self):
        order = reversed(self.definition.animation["reef"].stages)
        self.roles = [stage.name for stage in order]
        self.cloth = [self.definition.cloth[role].rest for role in self.roles]
        graph = bpy.context.evaluated_depsgraph_get()
        for role in self.roles:
            name = self.definition.cloth[role].rest
            panel = self.scene.objects[name]
            # The ringtail's triangulation modifier establishes its solver topology.
            rest = panel.evaluated_get(graph).data
            self.topology[role] = [tuple(p.vertices) for p in rest.polygons]
            if panel.data.shape_keys or any(
                m.type == "CLOTH" and m.settings.use_dynamic_mesh
                for m in panel.modifiers
            ):
                raise ValueError(
                    f"{self.definition.asset}: cloth {name}: gather fixed-size cloth with hooked empties"
                )
        layer = {p.rest: p.layer for p in self.definition.cloth.values() if p.layer}
        return dict(
            Sail=self.part(self.cloth, Matrix.Identity(4), cloth=True, panel_uv=layer)
        )

    def collect(self):
        definition = self.definition
        objects = self.objects
        scene = self.scene
        reef_channel = definition.animation["reef"]
        ringtail = "ringtail" in definition.cloth
        if tuple(objects["assembly"].scale) != (1, 1, 1):
            raise ValueError(
                f"{definition.asset}: assembly {objects['assembly'].name} must have unit scale"
            )
        scale = scene.unit_settings.scale_length
        scene.frame_set(0)
        self.origins["sheetBlock"] = rigging.sheet_frame(objects["pin"])
        data = super().collect()
        sail = data["Sail"]
        cloth = self.cloth
        gaff_rest = self.origin("gaff")
        with self.resource("collections.reef", definition.collections["reef"]):
            data["ReefLines"] = reef.collect(self, scale)
        with self.resource("objects.sheet", objects["sheet"].name):
            data["SheetPath"] = rigging.sheet_path(self, scale)
        data.update(
            CanvasUV=canvas.deployed(cloth),
            GaffLength=objects["gaff"].dimensions.y,
            BoomLength=objects["boom"].dimensions.y,
            ReferenceMastRadius=objects["mast"].dimensions.x / 2,
            Routes=list(rigging.routes(self, scale)),
            HoopVertices=[
                min(
                    range(len(sail["Vertices"])),
                    key=lambda i: (
                        (
                            CONVERSION @ marker.matrix_world.translation
                            - Vector(sail["Vertices"][i])
                        ).length
                    ),
                )
                for marker in [
                    *reversed(self.series["mainHoops"]),
                    *self.series["topHoops"],
                ]
            ],
            TopsailVertexStart=len(objects["main"].data.vertices),
            TopsailTriangleStart=len(objects["main"].data.polygons) * 6,
            Tack=0,
            Throat=1,
            Clew=2,
            Peak=3,
        )
        data["GaffJawReach"] = (
            self.origin("gaffJaw").translation - gaff_rest.translation
        ).length
        for name in wind_centers(definition):
            m = objects[name].matrix_world
            data[name] = dict(
                Position=CONVERSION @ m.translation, Rotation=sensor(m.to_quaternion())
            )
        if ringtail:
            club = objects["club"]
            extension = objects["extension"]
            ties = self.groups["RingtailClubTies"]
            data.update(
                RingtailVertexStart=sum(
                    len(scene.objects[n].data.vertices) for n in cloth[:2]
                ),
                RingtailTriangleStart=sum(
                    len(scene.objects[n].data.loop_triangles) * 3 for n in cloth[:2]
                ),
            )
            for role in ("halyard", "clewTie", "forward"):
                if role in objects:
                    objects[role].data.bevel_depth = 0
            if "forward" in objects:
                start, end = line_points(
                    objects["forward"], bpy.context.evaluated_depsgraph_get()
                )
                data["ForwardHalyard"] = (
                    data["GaffSpar"]["RestTransform"].inverted() @ start,
                    data["RingtailClub"]["RestTransform"].inverted() @ end,
                )
        strikes = {s.name: s.frames[-1] for s in reef_channel.stages[:-1]}
        holds = {s.frames[0] for s in reef_channel.stages[1:]}
        data["ReefPoses"] = []
        samples = {}
        for frame, sample in self.frames():
            graph = bpy.context.evaluated_depsgraph_get()
            for role in self.roles:
                name = objects[role].name
                # Ringtail variants keep the last visible sample for each stowed sail.
                # Topsail-only variants still sample the hidden topsail after the hold.
                if ringtail and role in strikes:
                    if scene.objects[name].hide_viewport != (frame > strikes[role]):
                        raise ValueError(
                            f"{definition.asset}: cloth.{role} ({name}): unexpected visibility at frame {frame}"
                        )
                    if frame > strikes[role]:
                        continue
                with self.evaluated_panel(role, graph) as (obj, mesh):
                    if sample:
                        samples[role] = [
                            tuple(CONVERSION @ obj.matrix_world @ v.co)
                            for v in mesh.vertices
                        ]
            if not sample:
                continue
            points = [point for role in self.roles for point in samples[role]]
            if len(points) != len(sail["Vertices"]):
                raise ValueError(f"Cloth topology changed at frame {frame}")
            # End each auxiliary strike with the remaining sails already in
            # their settled pose so the hold is exactly stationary.
            if frame in holds:
                previous = data["ReefPoses"][-1]
                if not ringtail:
                    start = data["TopsailVertexStart"]
                    points[start:] = previous["points"][start:]
                previous["points"] = points
            pose = dict(points=points, spar=unity(objects["gaff"].matrix_world))
            if ringtail and frame in reef_channel.stages[0].frames:
                pose.update(
                    ClubTransform=unity(club.matrix_world),
                    BoomTransform=unity(extension.matrix_world),
                    ClubTiesVisible=not scene.objects[ties[0]].hide_viewport,
                    Halyard=line_points(objects["halyard"], graph),
                    ClewTie=line_points(objects["clewTie"], graph),
                )
            data["ReefPoses"].append(pose)
        scale_parts(data, scale)
        for key in (
            "BoomLength",
            "ReferenceMastRadius",
            "GaffJawReach",
            "SheetLineAttachment",
            "HalyardTie",
            "HalyardRoute",
        ):
            data[key] *= scale
        for name in wind_centers(definition):
            data[name]["Position"] *= scale
        if "ForwardHalyard" in data:
            data["ForwardHalyard"] = tuple(v * scale for v in data["ForwardHalyard"])
        for pose in data["ReefPoses"]:
            pose["points"] = [tuple(x * scale for x in v) for v in pose["points"]]
            pose["spar"].translation *= scale
            if "ClubTransform" in pose:
                for key in ("ClubTransform", "BoomTransform"):
                    pose[key].translation *= scale
                for key in ("Halyard", "ClewTie"):
                    pose[key] = [v * scale for v in pose[key]]
        return data


def line_points(curve, graph):
    obj = curve.evaluated_get(graph)
    mesh = obj.to_mesh()
    try:
        if len(mesh.vertices) != 2:
            raise ValueError(f"{curve.name} needs two endpoints")
        return [CONVERSION @ obj.matrix_world @ v.co for v in mesh.vertices]
    finally:
        obj.to_mesh_clear()


def collect(*, definition):
    return GaffCollector(definition=definition).collect()
