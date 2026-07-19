"""Create a hierarchy-preserving Unity FBX from the full-detail rover master.

Run inside the Blender file produced by ``import_rover_gltf.py``:

    blender NASA_JPL_OSR_v2_full_rover_Master.blend --python \
      Scripts/prepare_rover_runtime.py -- output.fbx report.json

The untouched STEP, GLTF, and Blender master remain the inspection-quality
sources. This pass reduces polygon density for interactive use while retaining
all objects, materials, named assemblies, wires, gears, and fasteners.
"""

from __future__ import annotations

import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


TARGET_UNIQUE_TRIANGLES = 2_500_000
PRESERVE_MESHES_AT_OR_BELOW = 500


def display_path(path: Path) -> str:
    try:
        return str(path.relative_to(Path.cwd()))
    except ValueError:
        return str(path)


def arguments() -> tuple[Path, Path]:
    try:
        separator = sys.argv.index("--")
    except ValueError as exc:
        raise SystemExit("Expected: -- output.fbx report.json") from exc

    values = sys.argv[separator + 1 :]
    if len(values) != 2:
        raise SystemExit("Expected: -- output.fbx report.json")
    return tuple(Path(value).resolve() for value in values)


def triangle_count(mesh: bpy.types.Mesh) -> int:
    mesh.calc_loop_triangles()
    return len(mesh.loop_triangles)


def scene_bounds(mesh_objects: list[bpy.types.Object]) -> tuple[list[float], list[float]]:
    minimum = Vector((math.inf, math.inf, math.inf))
    maximum = Vector((-math.inf, -math.inf, -math.inf))
    for obj in mesh_objects:
        for corner in obj.bound_box:
            point = obj.matrix_world @ Vector(corner)
            minimum.x = min(minimum.x, point.x)
            minimum.y = min(minimum.y, point.y)
            minimum.z = min(minimum.z, point.z)
            maximum.x = max(maximum.x, point.x)
            maximum.y = max(maximum.y, point.y)
            maximum.z = max(maximum.z, point.z)
    return list(minimum), list(maximum)


def decimate_shared_mesh(mesh: bpy.types.Mesh, ratio: float) -> bpy.types.Mesh:
    users = [obj for obj in bpy.data.objects if obj.type == "MESH" and obj.data == mesh]
    representative = users[0]
    old_mesh = mesh

    # Blender forbids applying a modifier directly to multi-user mesh data.
    # Make one working copy, apply the modifier there, then reconnect every
    # original instance to that single optimised mesh.
    representative.data = old_mesh.copy()
    bpy.context.view_layer.objects.active = representative
    representative.select_set(True)
    modifier = representative.modifiers.new(name="TERRA Runtime Decimation", type="DECIMATE")
    modifier.decimate_type = "COLLAPSE"
    modifier.ratio = ratio
    modifier.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=modifier.name)

    runtime_mesh = representative.data
    runtime_mesh.name = old_mesh.name
    for obj in users[1:]:
        obj.data = runtime_mesh
    if old_mesh.users == 0:
        bpy.data.meshes.remove(old_mesh)
    representative.select_set(False)
    return runtime_mesh


def main() -> None:
    output_path, report_path = arguments()
    bpy.ops.object.mode_set(mode="OBJECT") if bpy.context.object and bpy.context.object.mode != "OBJECT" else None

    mesh_objects = [obj for obj in bpy.data.objects if obj.type == "MESH"]
    original_meshes = list(bpy.data.meshes)
    before_triangles = {mesh.name: triangle_count(mesh) for mesh in original_meshes}
    before_total = sum(before_triangles.values())
    bounds_min, bounds_max = scene_bounds(mesh_objects)

    preserved = sum(
        triangles
        for triangles in before_triangles.values()
        if triangles <= PRESERVE_MESHES_AT_OR_BELOW
    )
    reducible = before_total - preserved
    target_reducible = max(1, TARGET_UNIQUE_TRIANGLES - preserved)
    global_ratio = min(1.0, target_reducible / max(1, reducible))

    processed = 0
    for mesh in original_meshes:
        triangles = before_triangles[mesh.name]
        if triangles <= PRESERVE_MESHES_AT_OR_BELOW or global_ratio >= 0.98:
            continue
        decimate_shared_mesh(mesh, global_ratio)
        processed += 1
        if processed % 25 == 0:
            print(f"TERRA_ROVER_DECIMATION_PROGRESS={processed}/{len(original_meshes)}")

    runtime_meshes = list(bpy.data.meshes)
    after_total = sum(triangle_count(mesh) for mesh in runtime_meshes)
    instanced_total = sum(triangle_count(obj.data) for obj in mesh_objects)

    output_path.parent.mkdir(parents=True, exist_ok=True)
    report_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(output_path),
        use_selection=False,
        object_types={"EMPTY", "MESH"},
        use_mesh_modifiers=True,
        use_custom_props=True,
        add_leaf_bones=False,
        axis_forward="-Z",
        axis_up="Y",
        apply_scale_options="FBX_SCALE_UNITS",
        bake_space_transform=False,
        path_mode="AUTO",
    )

    report = {
        "source_blend": display_path(Path(bpy.data.filepath)),
        "runtime_fbx": display_path(output_path),
        "objects": len(bpy.data.objects),
        "mesh_objects": len(mesh_objects),
        "materials": len(bpy.data.materials),
        "unique_meshes": len(runtime_meshes),
        "original_unique_triangles": before_total,
        "runtime_unique_triangles": after_total,
        "runtime_instanced_triangles": instanced_total,
        "decimated_meshes": processed,
        "preserved_small_mesh_threshold_triangles": PRESERVE_MESHES_AT_OR_BELOW,
        "global_decimation_ratio": global_ratio,
        "bounds_min_metres": bounds_min,
        "bounds_max_metres": bounds_max,
        "dimensions_metres": [bounds_max[i] - bounds_min[i] for i in range(3)],
    }
    report_path.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("TERRA_ROVER_RUNTIME_REPORT=" + json.dumps(report, separators=(",", ":")))


if __name__ == "__main__":
    main()
