<div align="center">

# T.E.R.R.A.

### Terrain Exploration Rover for Research and Analysis

**A data-derived Mars rover simulation built around NASA/JPL's Open Source Rover.**

[![Unity](https://img.shields.io/badge/Unity-6.3%20LTS-000000?logo=unity&logoColor=white)](https://unity.com/releases/lts)
[![Platform](https://img.shields.io/badge/Platform-macOS-000000?logo=apple&logoColor=white)](Docs/SETUP.md)
[![Language](https://img.shields.io/badge/Language-C%23-512BD4?logo=csharp&logoColor=white)](Assets/TERRA/Scripts)
[![Status](https://img.shields.io/badge/Status-Active%20Development-C65D2E)](#project-status)

</div>

---

## Overview

T.E.R.R.A. is an educational and research-oriented simulation of the
[NASA/JPL Open Source Rover](https://github.com/nasa-jpl/open-source-rover)
operating on real mapped terrain from Jezero Crater, Mars.

The project combines authentic planetary elevation and orbital imagery with a
custom Unity terrain pipeline. Its long-term goal is to simulate the rover's
rocker-bogie suspension, steering, drivetrain and proposed T.E.R.R.A.
modification under adjustable environmental and mechanical conditions.

This is a **data-derived simulation**, not a flight-qualified engineering model.
Orbital datasets preserve the mapped large-scale surface, while future
wheel-scale rocks and regolith must be added as clearly identified synthetic
layers.

## Current features

- Interactive Mars globe with orbit and zoom controls.
- Real-scale Jezero landing-zone terrain generated from a USGS HiRISE DTM.
- Detailed 500 m × 500 m surface inset:
  - 1 m elevation sampling;
  - 0.25 m/pixel orthographic imagery;
  - 500,000 rendered terrain triangles;
  - sixteen independently rendered mesh chunks and colliders.
- Approximately 32 km × 30 km regional Jezero context generated from USGS CTX
  elevation and imagery.
- Ground, local-survey and regional-survey camera modes.
- Adjustable solar time, atmospheric dust and wind.
- Optional 1×–4× presentation relief, with scientifically accurate 1× scale as
  the default.
- True-scale NASA/JPL OSR v2 visual assembly with 1,215 mesh instances.
- Force-based rover driving with six suspension contact points, braking,
  recovery and a chase-camera mode.
- On-screen mode, position, terrain-height and dataset information.
- Editor tools for rebuilding and validating the Mars globe and Jezero scenes.

## Project status

| Area | Status |
| --- | --- |
| Unity project and reproducible setup | Complete |
| Global Mars globe | Functional |
| HiRISE Jezero landing terrain | Functional and validated |
| Regional CTX Jezero terrain | Functional locally |
| Environmental condition controls | Functional |
| Adaptive whole-Mars terrain and streaming | Planned |
| Olympus Mons regional environment | Planned |
| Detailed rover CAD integration | Functional locally |
| Six-point rover driving physics | Functional prototype |
| Fully articulated rocker-bogie and drivetrain | Planned |
| Rover telemetry and scenario comparison | Planned |
| T.E.R.R.A. innovative modification | Awaiting limitation selection |

## Controls

### Jezero camera

| Input | Action |
| --- | --- |
| `W A S D` | Move |
| Mouse movement | Look around |
| `Shift` | Move faster |
| Mouse wheel | Move forward/backward while flying |
| `F` | Toggle ground and flight modes |
| `1` | Rover-height landing-site view |
| `2` | Detailed HiRISE survey view |
| `3` | Regional CTX survey view |
| `G` | Return to the Mars globe |
| `T` | Advance solar time |
| `[` / `]` | Decrease/increase dust |
| `,` / `.` | Decrease/increase wind |
| `X` | Cycle terrain relief between 1× and 4× |

### Rover driving

| Input | Action |
| --- | --- |
| `W` / `S` | Drive forward/reverse |
| `A` / `D` | Steer left/right, including skid steering at low speed |
| `Shift` | Use fast driving speed |
| `Space` | Brake |
| `C` | Toggle the rover-mounted walking-style camera and free camera |
| `R` | Recover the rover at its starting position if stuck or overturned |
| `P` | Run the automated forward/steer/brake/reverse drive check |

### PS4 DUALSHOCK 4 rover driving

Connect the controller by USB or Bluetooth before starting the simulation. The
HUD reports **DS4: CONNECTED** when Unity detects it.

| Input | Action |
| --- | --- |
| Left stick | Drive forward/reverse and steer |
| Right stick | Look around from rover camera |
| D-pad Left / Up / Right | Walk Explorer / Flight Explorer / Rover |
| `X` | Fast drive / explorer speed boost |
| Circle | Brake |
| Options | Toggle rover/free camera |
| Triangle | Run the drive self-test |
| `R2` | Toggle between Mars globe and Jezero open world |
| `L2` | Cycle terrain relief / globe elevation scale |

### Mars globe

| Input | Action |
| --- | --- |
| Mouse drag | Orbit Mars |
| Mouse wheel | Zoom |
| `J` | Open the Jezero surface scene |

## Technical architecture

```text
Real planetary datasets
        │
        ├── MOLA/global imagery ──> Mars globe
        │
        ├── CTX DTM + imagery ────> 32 km regional context mesh
        │
        └── HiRISE DTM + imagery ─> 500 m collidable landing mesh
                                        │
Unity simulation host                  ├── Camera and navigation
        │                              ├── Environment controls
        ├── Rover visual model         └── Terrain metadata
        ├── Articulated physics
        ├── Control system
        └── Telemetry and experiments
```

The terrain is constructed with custom C# meshes rather than Unity's built-in
Terrain component. Geographic coordinates remain traceable through the
processing pipeline, and one Unity unit represents one metre.

See [the simulation plan](SIMULATION_PLAN.md) for the complete architecture,
fidelity contract and 15-day development plan.

## Getting started

### Requirements

- macOS on Apple silicon;
- Unity Hub with a free Unity Personal licence;
- Unity `6000.3.18f1` (Unity 6.3 LTS);
- Git and Git LFS;
- GDAL;
- Blender for future CAD preparation.

All required development tools have free versions. See the
[complete setup guide](Docs/SETUP.md) for pinned package versions and installation
details.

### Clone and prepare

```bash
git clone https://github.com/Saarth-Agrawal/TERRA.git
cd TERRA
git lfs install

./Scripts/download_starter_data.sh
./Scripts/prepare_unity_terrain.sh
./Scripts/verify_setup.sh
```

Then:

1. Open Unity Hub.
2. Choose **Add project from disk** and select the cloned `TERRA` directory.
3. Open the project with Unity `6000.3.18f1`.
4. Allow Unity Package Manager to restore the pinned packages.
5. Choose **T.E.R.R.A. → Create or Refresh Jezero Terrain Scene**.
6. Open `Assets/TERRA/Scenes/JezeroTerrain.unity` and enter Play mode.

> [!IMPORTANT]
> Raw NASA/USGS downloads, generated terrain binaries, imported CAD, downloaded
> reference repositories and Unity caches are intentionally excluded from Git.
> The starter script recreates the 500 m HiRISE terrain. Automation for the
> locally prepared 32 km CTX runtime derivatives is still being completed; those
> derivatives must currently be prepared separately before rebuilding the full
> regional scene.

## Repository structure

```text
TERRA/
├── Assets/TERRA/
│   ├── Editor/              # Scene builders and validators
│   ├── Scenes/              # Mars globe and Jezero scenes
│   └── Scripts/             # Runtime terrain, camera and simulation code
├── Data/
│   ├── Manifests/           # Dataset provenance and reproducibility records
│   ├── Raw/                 # Ignored source downloads
│   └── Derived/             # Ignored processed terrain assets
├── Docs/                    # Setup, CAD handoff and terrain documentation
├── External/Manifests/      # Pinned third-party repository references
├── Packages/                # Unity package manifest and lock file
├── ProjectSettings/         # Pinned Unity configuration
└── Scripts/                 # Setup, download, preparation and verification tools
```

## Scientific data and fidelity

The playable landing zone is centred near **18.4447° N, 77.4508° E** in Jezero
Crater. Unity X represents projected east, Z represents projected north and Y
represents elevation relative to the landing-zone reference sample.

| Layer | Source | Runtime presentation |
| --- | --- | --- |
| Global context | MOLA and global Mars imagery | Globe visualization |
| Regional terrain | USGS Mars 2020 CTX DTM and orthomosaic | ~32 km × 30 km context |
| Landing terrain | USGS Mars 2020 HiRISE DTM | 501 × 501 elevation samples at 1 m |
| Landing imagery | Matching USGS HiRISE orthomosaic | 2001 × 2001 pixels at 0.25 m |

The 1 m HiRISE DTM cannot directly resolve individual grains, wheel ruts or most
small rocks. Such features must be introduced through a documented microterrain
model and must not be described as measured orbital elevation.

Implementation details, coordinates and resolution boundaries are documented in
[Docs/TERRAIN_IMPLEMENTATION.md](Docs/TERRAIN_IMPLEMENTATION.md).

## Team

| Member | Responsibilities |
| --- | --- |
| **Saarth** | Simulation, limitation analysis and innovative rover modification |
| **Vansh** | System-design approaches and detailed rover CAD |
| **Namah** | NASA Mars-mission research and rover comparison |

## Roadmap

### Foundation

- [x] Create the Unity project and free-tool workflow.
- [x] Generate an interactive Mars globe.
- [x] Implement the real HiRISE Jezero landing zone.
- [x] Add regional CTX terrain and environmental controls.

### Whole-Mars exploration

- [ ] Catalogue and version the global MOLA elevation and Mars imagery sources.
- [ ] Replace the presentation globe with geographically indexed terrain tiles.
- [ ] Generate a multi-resolution tile pyramid for the entire planet.
- [ ] Implement an adaptive spherical mesh that adds triangles according to
  terrain error, slope and distance from the camera.
- [ ] Add distance-based levels of detail so orbital views never load
  ground-resolution geometry.
- [ ] Frustum-cull, horizon-cull and unload tiles that cannot be seen.
- [ ] Stream only the terrain and textures required around the current camera.
- [ ] Precompute expensive meshes, bounds and normal maps instead of rebuilding
  the planet at runtime.
- [ ] Add a floating-origin system to preserve coordinate and physics precision
  across planet-scale travel.
- [ ] Maintain reversible conversions between latitude/longitude, dataset pixels,
  local east/north/up coordinates and Unity coordinates.
- [ ] Create seamless, coordinate-preserving transitions from the Mars globe to
  regional flight and local ground scenes.
- [ ] Blend MOLA, HRSC, CTX and HiRISE layers without visible gaps at dataset
  boundaries.
- [ ] Add terrain skirts or shared edge samples to prevent cracks between tiles
  and between levels of detail.
- [ ] Move apparent small-scale detail into shaders and normal maps where real
  collision geometry is unnecessary.
- [ ] Add atmospheric scattering, altitude haze, dust and calibrated lighting to
  make global terrain readable without pretending that the shaders are measured
  surface geometry.
- [ ] Display the active dataset, resolution, measured/synthetic status and
  vertical scale for every location.
- [ ] Benchmark tile loading, memory, frame time and precision on the 16 GB Apple
  silicon target laptop.

### Mars destinations

- [ ] Automate the download and preparation of the existing 32 km Jezero CTX
  context so a fresh clone can rebuild the complete scene.
- [ ] Create a site registry that can load multiple destinations from manifests
  instead of hard-coded scene logic.
- [ ] Add Olympus Mons as the first extreme-terrain destination:
  - [ ] build the complete volcano from MOLA and the regional HRSC mosaic;
  - [ ] add higher-resolution HRSC/CTX coverage for the summit, flanks and scarp;
  - [ ] select a CaSSIS or suitable stereo-derived local DTM for rover driving;
  - [ ] create slope, traction, motor-load, energy and rollover scenarios;
  - [ ] preserve true 1× relief for experiments and label any presentation-only
    exaggeration.
- [ ] Add Gale Crater as a Curiosity-linked comparison environment.
- [ ] Add Gusev Crater for Spirit mission comparisons.
- [ ] Add Meridiani Planum for Opportunity mission comparisons.
- [ ] Add Elysium Planitia for InSight terrain context.
- [ ] Add Chryse Planitia for Viking 1 and Pathfinder comparisons.
- [ ] Add Utopia Planitia for Viking 2 comparisons.
- [ ] Add Oxia Planum as the planned Rosalind Franklin destination.
- [ ] Allow the user to select supported destinations directly from the globe.

### Local surface fidelity

- [ ] Define separate visual, collision and scientific-resolution levels for
  every local site.
- [ ] Stream detailed HiRISE terrain only inside supported driving zones.
- [ ] Generate deterministic wheel-scale rocks, roughness and regolith where
  orbital measurements are too coarse.
- [ ] Clearly distinguish measured terrain from statistically generated
  microterrain in the interface and exported results.
- [ ] Add local high-detail physics bubbles while keeping distant terrain visual
  only.
- [ ] Validate geographic alignment, elevation, slope, seams and transitions for
  every added dataset.

### Rover and experiments

- [x] Import and optimize the complete rover CAD assembly.
- [x] Add an initial six-contact driving and suspension physics prototype.
- [ ] Implement the articulated rocker-bogie suspension and drivetrain.
- [ ] Add documented wheel-soil interaction parameters.
- [ ] Implement configurable mechanical and environmental failure scenarios.
- [ ] Identify an Open Source Rover limitation and implement the modification.
- [ ] Add telemetry, repeatable experiments and original-versus-modified A/B runs.
- [ ] Compare rover behaviour across Jezero, Olympus Mons and the other supported
  terrain classes.

## References and attribution

- [NASA/JPL Open Source Rover](https://github.com/nasa-jpl/open-source-rover) —
  hardware and design baseline, Apache License 2.0.
- [USGS Mars 2020 TRN HiRISE products](https://astrogeology.usgs.gov/search/map/mars_2020_terrain_relative_navigation_hirise_dtm_mosaic)
  — landing-zone elevation and imagery.
- [USGS Mars 2020 TRN CTX DTM](https://astrogeology.usgs.gov/search/map/mars_2020_terrain_relative_navigation_ctx_dtm_mosaic)
  and [CTX orthomosaic](https://astrogeology.usgs.gov/search/map/mars_2020_terrain_relative_navigation_context_camera_orthorectified_image_mosaic)
  — regional Jezero context.
- [Sebastian Lague's Geographical Adventures](https://github.com/SebLague/Geographical-Adventures)
  — inspiration for the data-driven planetary rendering approach, MIT License.

See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for additional licences and
attribution. No blanket licence has yet been declared for T.E.R.R.A.'s original
project code; third-party material remains subject to its respective licence.

---

<div align="center">

**T.E.R.R.A. — exploring real terrain to build a better rover.**

</div>
