# T.E.R.R.A. 3D Simulation Plan

## 1. Objective

Build a playable, scientifically traceable 3D simulation of the NASA/JPL Open Source Rover operating on a real mapped region of Mars. The world pipeline will follow the data-driven approach demonstrated by Sebastian Lague's *Geographical Adventures*: ingest real planetary datasets, convert geographic coordinates into renderable geometry, generate custom mesh tiles and normals, and use explicit LOD/culling rather than relying on a stock game-engine landscape. The simulator will:

- show a high-detail rover, including visible wiring, fasteners, gears, electronics, and the later T.E.R.R.A. modification;
- reproduce the rover's six-wheel rocker-bogie suspension, differential pivot, four-wheel steering, drive limits, mass distribution, and wheel contact behavior;
- use real Mars elevation and imagery for a named site;
- let the user change physical, mechanical, and environmental conditions;
- report measurable outcomes such as wheel slip, speed, attitude, motor load, energy use, stability, and whether the rover becomes stuck or tips;
- support an A/B comparison between the original rover and the modified rover.

The 15-day deliverable is a validated educational/research simulator, not a flight-qualified engineering model.

## 2. Scope and fidelity contract

“Exact” must be defined in three layers because no single model can be exact in every respect and still run interactively.

### Rover visual fidelity

- Use the current NASA/JPL Onshape assembly as the dimensional base.
- Add parts absent from the source model using the bill of materials, build documentation, vendor CAD, PCB STEP files, and measurements.
- Include wires, connectors, visible fasteners, gear teeth, PCBs, motor housings, and the new component.
- Maintain three levels of detail: hero/inspection, gameplay, and distant.
- Gear teeth and wires remain visually exact but normally do not participate in collision physics. Hidden gear rotation may be driven from the associated joint for an inspection/cutaway view.

### Rover physical fidelity

- Simulate only bodies that materially affect motion: chassis, rocker-bogie links, differential, wheel/steering assemblies, payload, and the added component.
- Use simplified convex colliders, measured mass, center of mass, inertia, joint limits, motor torque/speed curves, damping, and friction.
- Wires, individual screws, PCB components, and individual gear teeth are not collision bodies unless the chosen limitation specifically requires them.
- Keep a provenance table for every parameter: measured, manufacturer-specified, NASA-source, calculated, estimated, or calibrated.

### Mars fidelity

- Use authentic elevation and orthographic imagery for a selected site.
- Preserve horizontal scale, vertical scale, projection, and coordinates.
- Add sub-pixel rocks and regolith procedurally because orbital terrain models do not resolve every wheel-scale stone or soil grain.
- Label the result “data-derived Mars terrain,” not an exact replica of every rock.

The global MOLA model is about 463 m per pixel, while selected HiRISE DTMs can be about 1 m per pixel. Neither contains centimetre-scale wheel-contact geometry. The correct approach is a multi-resolution terrain: real global/regional topography plus statistically grounded microterrain.

## 3. Technical choice

### Primary stack

- **Engine host:** Unity 6 LTS, Universal Render Pipeline
- **Language:** C#
- **Rover dynamics:** Unity `ArticulationBody` hierarchy with revolute joints and drives
- **Camera:** Cinemachine third-person follow/orbit camera
- **Planet and terrain rendering:** custom C#/compute-shader mesh generator, tiled height data, generated normals, distance-based LOD, and frustum culling
- **Terrain preprocessing:** GDAL/QGIS command-line pipeline to crop, reproject, resample, and convert PDS/GeoTIFF elevation data into versioned mesh-tile inputs
- **CAD preparation:** Onshape export plus Blender or FreeCAD for hierarchy cleanup, pivots, UVs, LODs, and FBX/glTF export
- **Data/configuration:** ScriptableObjects or JSON for rover, terrain, environment, and scenario presets
- **Version control:** Git with Git LFS for large terrain and model assets

### Why this stack

Unity is the host, not the terrain solution. Its articulated-body system is intended for hierarchical physical mechanisms and exposes mass, joint friction, joint limits, drives, force limits, and joint telemetry. It is better suited to a rocker-bogie chain than a normal car controller. We will build the Mars geometry and shading ourselves instead of treating Unity's built-in Terrain component as the primary world model. URP is selected over a heavier rendering pipeline because the development machine is an Apple M2 MacBook Air with 16 GB RAM.

ROS 2 integration is optional after the standalone simulation works. The NASA rover software is ROS-based, and Unity has a ROS TCP connector, but adding live ROS control before the physics and data pipeline are stable would put the 15-day deadline at risk.

### Sebastian Lague approach being adopted

Sebastian Lague's public *Geographical Adventures* repository is itself a Unity project (`2021.3.2f1`). Its unusual appearance comes from the amount of engine-level work implemented in custom C#, HLSL/ShaderLab, and compute shaders. The useful architectural ideas are:

- geographic coordinates remain first-class data rather than being discarded after import;
- elevation is processed as tiled height data;
- vertices and normals are generated through custom code/compute shaders;
- terrain is split into independently renderable mesh regions;
- high- and low-resolution meshes are selected by a custom LOD system;
- camera-frustum culling avoids rendering unseen high-detail geometry;
- planetary surface, atmosphere, lighting, and overlays use custom shaders;
- expensive derived assets such as normals are generated ahead of gameplay where possible;
- source datasets and their transformations are recorded separately from runtime assets.

For T.E.R.R.A., this becomes a two-scale Mars system:

1. **Mars globe:** a low-to-medium-resolution cube-sphere built from MOLA elevation and global Mars imagery, used for visual context and site selection.
2. **Rover simulation zone:** a high-resolution local tangent-plane mesh built from HiRISE or mission-site DTM data, used for collision and rover physics.

The player will transition between the globe/context view and the local simulation scene. The rover will not physically drive on a planet-sized spherical collider. That would reduce numerical accuracy and spend performance where it does not improve the experiment.

The following Earth-specific choices will not be copied blindly: GEBCO bathymetry, Natural Earth country borders, Earth atmosphere values, exaggerated elevation, delivery-game systems, and the original project's older Unity configuration. Reused MIT-licensed code, if any, will retain its licence and attribution.

## 4. Source baseline and asset audit

Freeze all work to a reproducible baseline on Day 1:

- NASA/JPL hardware repository: `nasa-jpl/open-source-rover`
- baseline commit inspected for this plan: `50dca639560b4b8cebf1852e6c7c2048ac770762`
- current Onshape assembly linked by that repository;
- corresponding parts list, mechanical instructions, wiring diagrams, PCB files, and vendor data sheets;
- the matching rover software repository and configuration.

Important audit findings:

- the repository says the rover has ten motors, a top speed around 1.6 m/s depending on motor selection, rocker-bogie suspension, differential pivot, and six-wheel Ackermann steering;
- the full rover CAD is hosted in Onshape rather than stored as a complete assembly in the Git repository;
- the build documentation explicitly says the Onshape model omits some screws for performance;
- the build documentation reports known left/right mirroring and slit-orientation defects in some Onshape assemblies;
- the repository includes detailed wiring documentation and PCB component STEP models, but these still need integration into the hero model.

Therefore, Vansh's CAD model must be treated as a corrected and completed digital assembly, not a blind export.

## 5. System architecture

```text
Input and camera
      |
Scenario/condition manager ---- UI preset editor
      |
Rover controller ---- Base/modified configuration switch
      |
Articulated physics model ---- Soil/contact approximation
      |                              |
Visual rover model             Mars terrain + rocks
      |
Telemetry recorder ---- graphs, events, CSV/JSON export
```

Keep five parts independent:

1. **Visual model:** high-detail meshes, wiring, materials, LODs, and inspection mode.
2. **Physics model:** low-complexity colliders, masses, joints, wheel contacts, and actuators.
3. **Control model:** commands, Ackermann steering, per-wheel target speed, motor limits, and failures.
4. **World model:** Mars globe, geographic coordinate service, streamed local mesh tiles, rocks, regolith/contact properties, gravity, lighting, dust, and temperature inputs.
5. **Experiment model:** presets, A/B runs, telemetry, scoring, replay, and export.

This separation allows the later innovative component to change visuals, mass, control, or physics without rebuilding the entire project.

## 6. Rover construction pipeline

### CAD delivery contract from Vansh

Deliver by the end of Day 4:

- one master STEP assembly at correct millimetre scale;
- separate named parts for every moving rigid body;
- fixed parts grouped by physical body rather than by every screw;
- wheel axes, steering axes, rocker pivots, bogie pivots, and differential pivot marked explicitly;
- corrected left/right assemblies;
- visible harnesses and connectors;
- a component table containing material, mass, center of mass, and source;
- the future modification as a separate subassembly with mounting coordinates;
- a lighter gameplay export and a full inspection export.

### Runtime hierarchy

- chassis/root;
- left and right rocker assemblies;
- left and right bogies;
- differential linkage or equivalent constrained coupling;
- six wheel hubs with revolute drive joints;
- four corner steering joints;
- passive joints with measured limits and damping;
- added component mounted through a defined interface.

Do not simulate the rover with six independent animated wheels attached to a rigid chassis. The suspension must carry load through its real linkage, or obstacle traversal and wheel contact will be misleading.

## 7. Mars terrain pipeline

### Site selection gate

Choose one primary site on Day 1. The recommended default is a HiRISE-covered patch in Jezero Crater because it connects naturally to Mars 2020 research and has high-resolution orbital products. Gale Crater is an equally valid alternative if the mission comparison centers on Curiosity.

### Data hierarchy

1. **Planet/context:** MOLA global DEM and global Mars imagery mapped onto a custom cube-sphere with low/medium LODs.
2. **Regional approach view:** a lower-resolution mesh surrounding the selected site so the playable patch does not appear to end abruptly.
3. **Playable region:** tiled custom meshes generated from a HiRISE DTM plus matching orthoimage, or a merged mission-site DEM where available.
4. **Wheel scale:** procedural rocks, roughness, and soil layers generated from the imagery and documented distributions.

### Geographic coordinate model

- Keep latitude, longitude, areoid-referenced elevation, dataset pixel coordinates, local east/north/up coordinates, and Unity world coordinates as separate named types.
- Store the selected site's latitude/longitude as the local origin.
- Convert source coordinates into a local tangent plane in metres for rover physics.
- Preserve an invertible mapping so telemetry points can be exported with real Mars coordinates.
- Use a floating local origin if travel distance becomes large enough to affect precision.
- Never apply vertical exaggeration in the physics scene. A separate presentation-only globe may use subtle exaggeration if clearly labelled.

### Processing steps

1. Record dataset identifier, source URL, acquisition date, projection, datum, resolution, and license/usage note.
2. Download elevation and matching orthoimage.
3. Crop a modest playable region, initially 500 m x 500 m or smaller.
4. Reproject to a local metric coordinate system.
5. Remove invalid pixels and retain the actual elevation range.
6. Split source rasters into versioned tiles with overlap/skirt data to prevent cracks.
7. Generate mesh vertices from the elevation samples at true X/Y/Z scale.
8. Generate several mesh resolutions per tile and store tile bounds and geometric error.
9. Generate normals from the unexaggerated height field using an offline or Metal-compatible compute step.
10. Drape the orthographic imagery using geographic UVs rather than manually stretching it.
11. Build simple, lower-density collision meshes independently from the visual meshes.
12. Select mesh LOD by distance and projected error; frustum-cull invisible tiles.
13. Generate normal/detail maps without altering the underlying macro elevation.
14. Scatter rocks deterministically from a saved random seed.
15. Validate known coordinate points, elevations, slopes, seams, normals, and tile transitions before decorating the scene.

### Mars globe pipeline

Following Lague's cube-to-sphere idea, generate six subdivided cube faces and normalize their vertices onto a Mars-radius sphere. Sample MOLA elevation and global imagery by latitude/longitude. Use aggressive LOD and frustum culling because the globe is a visual navigation layer, not the rover's collision environment. Selecting a marked site loads its local tangent-plane simulation scene.

### Runtime performance rules

- Precompute terrain meshes and normal maps where possible; do not regenerate the entire world when the simulator starts.
- Keep only nearby local tiles and colliders active.
- Use GPU compute only for work that is demonstrably faster and reliable on Apple Metal; keep an offline CPU fallback.
- Cap texture and mesh resolution based on measured memory use on the 16 GB target machine.
- Maintain seams with shared edge samples or skirts and test every LOD transition.

The simulator must display a terrain metadata panel so every screenshot can identify the site and the real-versus-synthetic layers.

## 8. Movement and physics model

### Minimum model

- Mars gravity: 3.71 m/s² baseline.
- Six driven wheels and four steering actuators.
- Ackermann steering geometry with per-wheel steering angles and velocities.
- Passive rocker-bogie articulation and differential load transfer.
- Configurable motor maximum RPM, peak/stall torque, control response, and encoder noise.
- Per-part mass, center of mass, inertia, joint friction, damping, and limits.
- Ground friction and restitution by surface layer.
- Fixed physics timestep, initially 100 Hz if performance allows, with render interpolation.

### Soil limitation

Unity contact friction alone cannot claim accurate Martian terramechanics. The 15-day version should add a documented simplified wheel-soil layer that estimates slip and sinkage from wheel load, soil friction/cohesion parameters, and commanded torque. If it cannot be calibrated, label outputs comparative rather than predictive.

### Validation tests

- straight-line speed and stopping distance;
- commanded turning radius and steering symmetry;
- all six wheels maintaining expected contact on a known obstacle;
- static pose on 0°, 10°, 20°, and increasing slopes;
- obstacle-climb threshold;
- mass and center-of-mass sanity check;
- energy/current trend versus speed, slope, and payload;
- repeated identical scenario produces acceptably similar results;
- base versus modified rover run uses the same terrain, start pose, controls, and seed.

Where physical rover measurements are unavailable, compare against hand calculations and clearly mark the parameter as estimated.

## 9. Adjustable conditions

### Motion-affecting controls

- gravity preset and custom value;
- terrain slope and route;
- surface friction, cohesion/softness proxy, roughness, and sinkage scale;
- rock size, density, and distribution seed;
- payload mass and mounting position;
- battery state/voltage and motor torque derating;
- drive motor or steering actuator failure;
- wheel jam, reduced traction, or damaged steering gear;
- added T.E.R.R.A. component enabled/disabled;
- manual driving, fixed command script, or waypoint route.

### Environmental/model-based controls

- temperature, dust level, wind, illumination, and time of day;
- optional thermal derating, solar/energy model, sensor noise, and visibility effects;
- optional communication delay and packet loss if remote operation is demonstrated.

Wind and dust must not be presented as changing rover dynamics unless an explicit force, thermal, sensor, or power model has been implemented.

### Output telemetry

- position, route, speed, acceleration, and distance;
- chassis roll, pitch, yaw, and tip-over margin;
- six wheel speeds and slip ratios;
- steering and suspension joint angles;
- wheel contact/load estimates;
- motor torque, current estimate, temperature estimate, and energy use;
- battery state of charge;
- stuck, collision, actuator saturation, wheel lift, and tip events;
- scenario result and base-versus-modified comparison.

Provide live graphs plus CSV/JSON export for the research report.

## 10. Player experience

- GTA-style third-person chase camera with orbit, zoom, damping, and collision avoidance.
- Switchable rover-front, wheel, top-down, free-fly, and cinematic cameras.
- Keyboard/gamepad driving.
- Pause, slow motion, reset, replay, and single-step physics.
- Condition panel with presets and tooltips containing units.
- Inspection/cutaway mode that hides the chassis panels and exposes wires, PCBs, motors, and gears.
- Toggle between original and modified rover.
- Experiment mode that reruns the same scenario and produces a side-by-side result summary.

## 11. Fifteen-day schedule

| Day | Primary work | End-of-day acceptance gate |
|---|---|---|
| 1 | Freeze repository commit, rover configuration, target Mars site, engine version, and fidelity contract. Acquire source datasets. | Written asset manifest and no unresolved site/version ambiguity. |
| 2 | Create only the minimum technical spike; test one articulated chain, one driven wheel, one custom DTM-derived mesh tile, basic LOD/culling, and camera on the target Mac. Vansh begins corrected CAD. | Measured frame rate and proof that both custom terrain and articulated physics work. |
| 3 | Define rover hierarchy, joints, naming, scale, masses, coordinate types, configuration schema, and telemetry schema. Process a small terrain crop. | Rover physics specification and a correctly scaled, georeferenced custom mesh tile. |
| 4 | Import cleaned CAD, set pivots/LODs/materials, build simplified colliders, and review left/right corrections. | Complete visible rover and signed CAD checklist. |
| 5 | Build rocker-bogie, differential behavior, six drives, four steering joints, and Ackermann controller. | Rover traverses a flat test course without unstable joints. |
| 6 | Add motor limits, mass/CoM, friction, gravity, failure hooks, and baseline telemetry. | Straight, turn, brake, slope, and obstacle tests recorded. |
| 7 | Complete the tiled Mars DEM/ortho-to-mesh pipeline, collision-mesh generation, coordinate conversion, and geospatial metadata. | Real-scale playable terrain matches source coordinates/elevations and has seamless tiles. |
| 8 | Add custom Mars surface shader, deterministic rock scatter, sky/lighting, dust visuals, LOD selection, and frustum culling. Build a simple MOLA globe only after the local pipeline passes. | Terrain looks convincing while remaining above the agreed frame-rate floor. |
| 9 | Implement third-person, free, onboard, wheel, and inspection cameras plus controls. | Full playable drive loop. |
| 10 | Implement condition UI, presets, reset/replay, deterministic seeds, and configuration save/load. | A user can change a condition and rerun the same test. |
| 11 | Add graphs, event detection, results screen, CSV/JSON export, and route recording. | One complete experiment produces a reusable data file. |
| 12 | Integrate the new component through the prepared attachment/configuration interface; add base/modified A/B mode. | Identical scenario runs compare both designs. |
| 13 | Calibrate, validate, profile, fix numerical instability, and document assumptions/errors. | Validation matrix passes or deviations are explicitly recorded. |
| 14 | Polish UI, audio/visual feedback, documentation, citations, tutorial, and demo scenarios. | A new user can run the demonstration without verbal help. |
| 15 | Buffer for defects, final regression tests, packaged macOS build, repository cleanup, and recorded demo. | Tagged reproducible release, report assets, and backup video. |

## 12. Team coordination

### You

- Unity architecture, physics, controls, terrain pipeline, UI, telemetry, experiments, and final integration.
- Identify the limitation and define how the modification changes mass, control, geometry, or failure behavior.

### Vansh

- Corrected, completed, simulation-ready CAD.
- Joint/axis diagram, assembly explanation, material/mass table, LOD exports, and later modification subassembly.
- Daily integration export starting Day 3; do not wait until the final CAD is perfect.

### Namah

- Recommend the Mars site using mission relevance and available datasets.
- Provide cited environmental parameter ranges and a compact mission-comparison table that can become simulator presets or contextual panels.
- Help select defensible scenario values instead of arbitrary “Mars-like” numbers.

### Daily integration rule

Hold a 15-minute asset freeze each evening: new CAD export, parameter changes, terrain dataset changes, known defects, and the next day's dependency. Keep one owner for each source-of-truth file.

## 13. Priority and cut line

### Must ship

- articulated rover physics;
- authentic regional Mars terrain rendered through custom georeferenced mesh tiles;
- third-person camera and controls;
- condition presets;
- telemetry and repeatable experiments;
- base/modified configuration interface;
- documented fidelity and validation.

### Should ship

- hero-detail inspection model with wiring and gears;
- MOLA-based Mars globe/context view with site selection;
- simplified soil slip/sinkage model;
- A/B graphs and replays;
- several failure modes.

### Only if time remains

- live ROS 2 control;
- full-planet navigation;
- deformable ruts;
- detailed thermal model;
- multiplayer;
- individual gear-tooth collision physics;
- real-time flexible wire simulation.

If the schedule slips, preserve physical credibility and repeatability before adding visual detail.

## 14. Main risks and mitigations

| Risk | Mitigation |
|---|---|
| CAD arrives late or is too heavy | Accept daily partial exports; use a physics proxy immediately; keep hero model separate. |
| Source Onshape defects are copied | Validate against build photos/instructions and use a signed left/right checklist. |
| Terrain files overwhelm the laptop | Crop aggressively, tile, use custom LOD/culling, compress textures, separate render/collision meshes, and keep a 500 m-class initial region. |
| Custom terrain renderer consumes the schedule | Prove one complete tile on Day 2, precompute assets, and treat the globe as a should-ship layer rather than blocking rover physics. |
| Compute shaders behave differently on Apple Metal | Test on Day 2 and retain an offline CPU preprocessing path for mesh and normal generation. |
| Rover joints explode or jitter | Use ArticulationBody, correct anchors, simple colliders, smaller timestep, solver tuning, and realistic masses. |
| Results look realistic but are not defensible | Show parameter provenance, uncertainty, and “comparative/not calibrated” labels. |
| Innovative fix is chosen too late | Keep a generic add-on mount, configuration switch, mass/CoM override, sensor interface, and failure-hook API from Day 3. |
| Too much time is spent on the whole planet | Ship one authentic, high-quality regional site; use global Mars only as context. |

## 15. Definition of done

The simulation is complete when a fresh user can:

1. choose a documented Mars scenario;
2. drive or run a repeatable route with the articulated rover;
3. observe plausible suspension, steering, wheel contact, and failure behavior;
4. change at least five meaningful conditions;
5. compare the original and modified rover under identical conditions;
6. inspect the detailed rover model;
7. export telemetry and understand the units and assumptions;
8. trace the rover model, terrain, and physical parameters back to their sources;
9. run the packaged build reliably on the target Mac.

## 16. Reference sources

- NASA/JPL Open Source Rover: https://github.com/nasa-jpl/open-source-rover
- Mars Trek: https://trek.nasa.gov/mars/
- Mars Trek API: https://trek.nasa.gov/tiles/apidoc/trekAPI.html?body=mars
- USGS MOLA global DEM: https://astrogeology.usgs.gov/search/map/mars_mgs_mola_dem_463m
- HiRISE digital terrain models: https://www.uahirise.org/dtm/
- NASA Mars physical facts: https://solarsystem.nasa.gov/mars-by-the-numbers/
- Unity ArticulationBody documentation: https://docs.unity3d.com/Manual/class-ArticulationBody.html
- Unity compute shaders: https://docs.unity3d.com/Manual/class-ComputeShader.html
- Unity ROS TCP Connector: https://github.com/Unity-Technologies/ROS-TCP-Connector
- Sebastian Lague, Geographical Adventures source (MIT): https://github.com/SebLague/Geographical-Adventures
- Sebastian Lague, real-world geographic data development video: https://www.youtube.com/watch?v=sLqXFF8mlEU
