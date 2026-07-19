# CAD handoff contract

CAD review owner: Vansh

## Official source now in use

The baseline rover is NASA/JPL's public **OSR v2 `full-rover` Onshape assembly**:

- Onshape document: <https://cad.onshape.com/documents/e4f00b1a3d2edb1a84bbba1c/w/8ab8f394324bcc586236ef5d/e/9191e5ad2a70f387b419bc55>
- project repository: <https://github.com/nasa-jpl/open-source-rover>
- licence: Apache License 2.0 (see the upstream repository)

The local archival sources are the AP242 STEP export, fine glTF export, and the
untouched Blender master. The Unity FBX is a runtime derivative, not the CAD
master. NASA/JPL notes that the public CAD does not include every screw, so any
claim of literal fastener-level completeness must be checked against the
physical build documentation as well as the Onshape assembly.

## Source delivery

Keep large master files under `Data/Raw/Rover/` so Unity does not continuously
re-import them:

- `NASA_JPL_OSR_v2_full_rover_AP242.step` as the solid-CAD master;
- `NASA_JPL_OSR_v2_full_rover_Fine.gltf` as the visual interchange source;
- `NASA_JPL_OSR_v2_full_rover_Master.blend` as the untouched Blender master;
- component mass/material table as CSV;
- joint/axis table as CSV;
- source/measurement notes;
- optional corrected Blender master after CAD review.

## Required rigid-body groups

- chassis/root;
- left and right rocker;
- left and right bogie;
- differential linkage;
- six wheel hubs;
- four steering knuckles;
- modular T.E.R.R.A. modification.

## Required coordinate rules

- forward: +Z in Unity;
- up: +Y in Unity;
- right: +X in Unity;
- one Unity unit: one metre;
- pivots must sit on the measured mechanical axes;
- left/right parts must be genuinely mirrored where the source Onshape model is known to be incorrect.

## Runtime exports

Place reviewed exports under `Assets/TERRA/Models/Rover/Imported/`:

- `Rover_Hero`: full inspection detail, including wires and visible gears;
- `Rover_Gameplay_LOD0` through `LOD2`;
- `Rover_Physics`: simplified convex proxies only;
- the modification as a separate subassembly with a documented mount transform.

Fasteners, wire strands, PCB components, and individual gear teeth belong to the visual model unless the selected experiment explicitly depends on their contact physics.
