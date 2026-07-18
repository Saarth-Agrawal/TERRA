# CAD handoff contract

Owner: Vansh

## Source delivery

Place the master files under `Assets/TERRA/Models/Rover/Source/`:

- corrected master STEP assembly at millimetre scale;
- component mass/material table as CSV;
- joint/axis table as CSV;
- source/measurement notes;
- optional full-detail Blender file after STEP cleanup.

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

