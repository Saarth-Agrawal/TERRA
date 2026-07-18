# T.E.R.R.A.

Terrain Exploration Rover for Research and Analysis.

This repository contains the reproducible setup for a Unity-based Mars rover simulation. The Mars terrain pipeline follows the data-driven ideas used in Sebastian Lague's *Geographical Adventures*: geographic source data is preserved, transformed into custom mesh tiles, and rendered with explicit LOD and culling. Unity is used as the host for rendering, rover articulation, controls, UI, and packaging.

## Start here

1. Read [`Docs/SETUP.md`](Docs/SETUP.md).
2. Run `./Scripts/verify_setup.sh`.
3. Open this directory from Unity Hub with Unity `6000.3.18f1`.
4. Vansh should follow [`Docs/CAD_HANDOFF.md`](Docs/CAD_HANDOFF.md).

To generate the real Jezero terrain, run `./Scripts/prepare_unity_terrain.sh`, then use
**T.E.R.R.A. > Create or Refresh Jezero Terrain Scene** inside Unity.
See [`Docs/TERRAIN_IMPLEMENTATION.md`](Docs/TERRAIN_IMPLEMENTATION.md) for scale, coordinates, provenance, and resolution limits.

Raw planetary datasets, generated terrain, imported CAD, Unity caches, and downloaded reference repositories are intentionally excluded from Git. Their provenance and reproducible download locations are tracked under `Data/Manifests` and `External/Manifests`.
