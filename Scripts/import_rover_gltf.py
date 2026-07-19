"""Import and audit the official NASA/JPL OSR Onshape GLTF in Blender.

Run with Blender, not system Python:

    blender --background --python Scripts/import_rover_gltf.py -- \
      input.gltf output.blend report.json

The script preserves the original hierarchy and materials in a Blender master
outside Unity's live Assets directory. A later preparation pass can build
runtime LODs without repeatedly parsing the one-gigabyte GLTF source.
"""

from __future__ import annotations

import json
import sys
from pathlib import Path

import bpy


def display_path(path: Path) -> str:
    try:
        return str(path.relative_to(Path.cwd()))
    except ValueError:
        return str(path)


def arguments() -> tuple[Path, Path, Path]:
    try:
        separator = sys.argv.index("--")
    except ValueError as exc:
        raise SystemExit("Expected: -- input.gltf output.blend report.json") from exc

    values = sys.argv[separator + 1 :]
    if len(values) != 3:
        raise SystemExit("Expected: -- input.gltf output.blend report.json")
    return tuple(Path(value).resolve() for value in values)


def object_depth(obj: bpy.types.Object) -> int:
    depth = 0
    parent = obj.parent
    while parent is not None:
        depth += 1
        parent = parent.parent
    return depth


def main() -> None:
    source_path, blend_path, report_path = arguments()
    if not source_path.is_file():
        raise SystemExit(f"GLTF source does not exist: {source_path}")

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(source_path), import_shading="NORMALS")

    mesh_objects = [obj for obj in bpy.data.objects if obj.type == "MESH"]
    empty_objects = [obj for obj in bpy.data.objects if obj.type == "EMPTY"]
    unique_meshes = list(bpy.data.meshes)

    for mesh in unique_meshes:
        mesh.calc_loop_triangles()

    unique_vertices = sum(len(mesh.vertices) for mesh in unique_meshes)
    unique_triangles = sum(len(mesh.loop_triangles) for mesh in unique_meshes)
    instanced_vertices = sum(len(obj.data.vertices) for obj in mesh_objects)
    instanced_triangles = sum(len(obj.data.loop_triangles) for obj in mesh_objects)

    roots = [obj for obj in bpy.data.objects if obj.parent is None]
    top_level = []
    for root in roots:
        for child in root.children:
            top_level.append(
                {
                    "name": child.name,
                    "type": child.type,
                    "descendant_meshes": sum(
                        1 for obj in child.children_recursive if obj.type == "MESH"
                    ),
                }
            )

    report = {
        "source": display_path(source_path),
        "source_bytes": source_path.stat().st_size,
        "blender_version": bpy.app.version_string,
        "objects": len(bpy.data.objects),
        "mesh_objects": len(mesh_objects),
        "empty_objects": len(empty_objects),
        "unique_meshes": len(unique_meshes),
        "materials": len(bpy.data.materials),
        "unique_vertices": unique_vertices,
        "unique_triangles": unique_triangles,
        "instanced_vertices": instanced_vertices,
        "instanced_triangles": instanced_triangles,
        "maximum_hierarchy_depth": max(
            (object_depth(obj) for obj in bpy.data.objects), default=0
        ),
        "roots": [obj.name for obj in roots],
        "top_level": top_level,
    }

    blend_path.parent.mkdir(parents=True, exist_ok=True)
    report_path.parent.mkdir(parents=True, exist_ok=True)
    report_path.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")

    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path), compress=True)
    print("TERRA_ROVER_IMPORT_REPORT=" + json.dumps(report, separators=(",", ":")))


if __name__ == "__main__":
    main()
