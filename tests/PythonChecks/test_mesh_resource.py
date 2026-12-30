"""Pin the binary layout and float rounding used by the runtime factories."""

from hashlib import sha256
from struct import pack

from tools.assets.rendering import render


def test_mesh_layout(tmp_path):
    template = tmp_path / "fixture.jinja"
    template.write_text(
        '@MESH_HASH@\n{{ array("Vector3", points) }}\n{{ array("int", indices) }}'
    )
    # This midpoint rounds differently if passed directly to a float32 packer.
    data = dict(template=template, points=[[1 + 2**-24, -0.0, 2]], indices=[0, 1, 2])
    result = render(**data)
    assert result == render(**data)
    assert result.mesh == b"MSS1" + pack("<3f3H", 1 + 2**-23, 0, 2, 0, 1, 2)
    assert result.source.splitlines() == [
        sha256(result.mesh).hexdigest().upper(),
        "MeshData.Vectors(offset: 4, count: 1)",
        "MeshData.ShortIndices(offset: 16, count: 3)",
    ]


def test_large_indices_keep_full_width(tmp_path):
    template = tmp_path / "fixture.jinja"
    template.write_text('{{ array("int", indices) }}')
    result = render(template=template, indices=[0, 65535, 65536])
    assert result.mesh == b"MSS1" + pack("<3i", 0, 65535, 65536)
    assert result.source == "MeshData.Indices(offset: 4, count: 3)"
