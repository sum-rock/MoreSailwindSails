"""Bind fittings in output order and leave unclaimed curves for rope extraction."""

from mathutils import Matrix, Vector
from tools.assets.extraction.mesh import CONVERSION


def station(obj):
    center = obj.matrix_world @ (sum(map(Vector, obj.bound_box), Vector()) / 8)
    return Matrix.Translation((0, 0, center.z))


class Fittings:
    def __init__(self, collector, panels):
        self.collector = collector
        self.groups = []
        self.frames = {}
        self.ids = {}
        self.pending = {}
        self.offsets = {}
        start = 0
        for role in panels:
            obj = collector.objects[role]
            self.offsets[obj] = start
            start += len(obj.data.vertices)
        for collection in collector.collections.values():
            self.pending.update(collection.objects.items())
        for role, b in sorted(
            collector.definition.bindings.items(), key=lambda pair: pair[1].order
        ):
            with collector.resource("binding." + role, b.target):
                self.bind(role, b)

    def vertex(self, anchor):
        index = anchor.parent_vertices[0]
        if anchor.parent not in self.offsets or index >= len(
            anchor.parent.data.vertices
        ):
            raise ValueError(f"{anchor.name}: invalid cloth anchor {index}")
        return self.offsets[anchor.parent] + index

    def add(self, b, name, frame, items, vertex=-1):
        names = [o.name for o in items]
        if not names or name in self.ids:
            raise ValueError(f"Empty or duplicate fitting: {name}")
        self.ids[name] = len(self.groups)
        self.frames[name] = frame.copy()
        self.groups.append(
            dict(
                name=name,
                kind=b.target,
                vertex=vertex,
                top=b.top,
                mesh=self.collector.part(names, frame),
            )
        )
        for key in names:
            del self.pending[key]

    def bind(self, role, b):
        c = self.collector
        patterns = c.definition.patterns
        pool = (
            c.collections[b.collection].objects
            if b.collection
            else self.pending.values()
        )
        items = [o for o in pool if o.name in self.pending]
        if b.mode == "vertex":
            for obj in items:
                a = obj.parent
                if a and a.parent_type == "VERTEX" and obj.name in self.pending:
                    self.add(
                        b,
                        obj.name,
                        Matrix.Translation(a.matrix_world.translation),
                        [x for x in items if x.parent == a],
                        self.vertex(a),
                    )
            return
        if b.mode == "numbered":

            def numbered(key, i):
                prefix = tuple(p.format(i) for p in patterns[key])
                return [
                    o
                    for o in items
                    if o.name in self.pending and o.name.startswith(prefix)
                ]

            for i, obj in enumerate(c.series[b.source]):
                members = numbered(b.pattern, i)
                if b.extra and i >= b.start:
                    members += numbered(b.extra, i + b.offset)
                self.add(b, role.format(i), station(obj), members)
            return
        obj = c.objects[b.source]
        if b.exclude:
            exclude = patterns[b.exclude]
            items = [
                o
                for o in items
                if not (
                    o.name in exclude if b.collection else o.name.startswith(exclude)
                )
            ]
        if b.mode == "children":
            items = [
                o
                for o in items
                if o.parent == obj or o.name.startswith(patterns.get(b.pattern, ()))
            ]
        elif b.pattern:
            items = [o for o in items if o.name.startswith(patterns[b.pattern])]
        self.add(
            b, role, station(obj) if b.mode == "station" else obj.matrix_world, items
        )

    def rope_points(self, curve, owners, points, *, offset_panel=None):
        """Negative indices encode cloth vertices as -(i + 1)."""
        result = []
        for owner, point in zip(owners, points, strict=True):
            if isinstance(owner, int):
                local = Vector()
                if offset_panel:
                    local = (
                        point
                        - offset_panel.matrix_world
                        @ offset_panel.data.vertices[-owner - 1].co
                    )
                index = owner
            elif owner not in self.frames:
                raise ValueError(f"{curve.name}: unbound rope point {len(result)}")
            else:
                local = self.frames[owner].inverted() @ point
                index = self.ids[owner]
            result.append((index, CONVERSION @ local))
        return result


def route_points(curve, route):
    points = curve.data.splines[0].points
    anchors = route.expand(len(points)) if route else (None,) * len(points)
    return [
        (anchor, curve.matrix_world @ p.co.xyz)
        for anchor, p in zip(anchors, points, strict=True)
    ]
