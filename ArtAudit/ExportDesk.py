"""Blender background export. Run with factory defaults and scripts disabled."""
from pathlib import Path
import json
import math
import bpy

root = Path(__file__).resolve().parents[1]
folder = root / 'Assets/models/classroom'
blend = Path(bpy.data.filepath).resolve()
if blend != (folder / 'school_desk.blend').resolve():
    raise ValueError("Expected registered canonical school desk")
obj, = (o for o in bpy.data.objects if o.type == 'MESH')
mesh = obj.data
if (len(mesh.vertices), len(mesh.polygons)) != (2262, 2273):
    raise ValueError("Unexpected desk topology")
uvs = mesh.uv_layers.active.data
mesh.calc_loop_triangles()
# Keep local coordinates in metres. XZY converts Z-up to Y-up and reverses winding.
points, normals, uv, indices = [], [], [], []
unique = {}
def rounded(values):
    return tuple(round(v, 7) for v in values)
for triangle in mesh.loop_triangles:
    a, b, c = triangle.loops
    for idx in (a, c, b):
        pos = mesh.vertices[mesh.loops[idx].vertex_index].co
        n = mesh.corner_normals[idx].vector
        vertex = (rounded((pos.x,pos.z,pos.y)), rounded((n.x,n.z,n.y)), rounded(uvs[idx].uv))
        if vertex not in unique:
            unique[vertex] = len(unique)
            points.extend(vertex[0])
            normals.extend(vertex[1])
            uv.extend(vertex[2])
        indices.append(unique[vertex])
assert all(math.isfinite(f) for f in points + normals + uv)
assert len(unique) < 65535 and len(indices) == 3 * len(mesh.loop_triangles)
record = dict(source='school_desk', version=1, positions=points, normals=normals, uv=uv, indices=indices)
target = folder / 'school_desk_mesh.json'
payload = (json.dumps(record, separators=(',', ':'),allow_nan=False)+'\n').encode()
if target.exists():
    if target.read_bytes()!=payload:
        raise RuntimeError('Different derived mesh exists. Back it up before exporting.')
else:
    with target.open('xb') as output:
        output.write(payload)
print('DESK_EXPORTED vertices=%d triangles=%d bytes=%d' % (len(unique), len(indices)//3, len(payload)))
