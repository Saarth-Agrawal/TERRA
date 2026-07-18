# T.E.R.R.A. setup

## Pinned baseline

- macOS target: Apple silicon
- Unity Editor: `6000.3.18f1` (Unity 6.3 LTS)
- Render pipeline: URP `17.3.0`
- Cinemachine: `3.1.7`
- Input System: `1.19.0`
- Starter Mars site: 500 m square around 18.4447 N, 77.4508 E in Jezero Crater
- Starter elevation: USGS Mars 2020 TRN HiRISE DTM, 1 m/pixel
- Starter imagery: matching USGS HiRISE orthomosaic, 0.25 m/pixel

## Installed prerequisites

The setup uses only free tools:

- Unity Hub and Unity Personal;
- Blender;
- GDAL, with QGIS optional for visual inspection;
- Git and Git LFS.

Run:

```bash
./Scripts/verify_setup.sh
```

The verifier also checks that the generated Jezero runtime assets and the exact pinned Unity Editor are present.

## Unity Editor installation

Unity Hub can be installed automatically, but Unity requires a personal sign-in and licence activation that must be completed by the user.

1. Open Unity Hub.
2. Sign in or create a Unity ID.
3. Activate Unity Personal.
4. Install Editor `6000.3.18f1` for Apple silicon from the Unity archive/Hub.
5. The macOS build module is sufficient. Do not install Android, iOS, WebGL, documentation, language packs, or server modules unless the target changes.
6. Choose **Add > Add project from disk** and select this repository.
7. Allow Package Manager to resolve the pinned packages on first open.

Do not upgrade the Editor or packages during the 15-day build without recording the reason and testing the project first.

## Download references

```bash
./Scripts/download_references.sh
```

This performs sparse, pinned checkouts of the two reference projects into the ignored `External/References` directory. They are reference material, not runtime dependencies.

## Download the starter Mars terrain

```bash
./Scripts/download_starter_data.sh
```

The script uses GDAL's HTTP range access to retrieve only the selected 500 m square from the official USGS products. It creates:

- a 501 × 501 Float32 elevation crop at 1 m/pixel;
- a 2001 × 2001 grayscale orthoimage crop at 0.25 m/pixel;
- an ENVI Float32 binary plus header for the custom mesh generator;
- a PNG surface image;
- GDAL metadata reports and SHA-256 checksums.

The exact dimensions can include an extra edge sample depending on GDAL's pixel-window rounding. The importer must read the ENVI header rather than assuming dimensions.

## Build the real Jezero terrain scene

Prepare the verified runtime files:

```bash
./Scripts/prepare_unity_terrain.sh
```

After activating Unity Personal and opening the project, choose
**T.E.R.R.A. > Create or Refresh Jezero Terrain Scene**. This creates
`Assets/TERRA/Scenes/JezeroTerrain.unity` with:

- a 500 m x 500 m custom mesh at true 1 m horizontal and vertical scale;
- sixteen independently rendered and collidable mesh chunks;
- the geographically aligned 0.25 m/pixel HiRISE orthomosaic;
- Mars gravity, lighting, and a terrain exploration camera;
- right-mouse look, WASD movement, Q/E vertical movement, and Shift for faster travel.

The mesh subtracts the center sample's absolute elevation from Unity's local Y coordinates to preserve floating-point precision. This changes only the coordinate origin, not the slopes or relief.

## Large-file policy

- Do not commit `Data/Raw`, `Data/Derived`, or downloaded reference repositories.
- Do not commit Unity `Library`, `Temp`, or build directories.
- Team-authored CAD and runtime binary assets may use Git LFS after review.
- Preserve source URLs, coordinate bounds, transformations, and citations in tracked manifests.

## First technical test

The first scene should contain only:

1. a custom mesh generated from the starter ENVI elevation file;
2. the aligned orthoimage;
3. a single articulated wheel or two-link suspension test;
4. Mars gravity;
5. an orbit/follow camera;
6. an on-screen frame-time and physics-step display.

Do not import the full rover until this test runs reliably on the target Mac.
