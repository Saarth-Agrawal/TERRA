# Asset provenance

## Rover

- NASA/JPL Open Source Rover repository, Apache-2.0.
- Pinned source commit: `50dca639560b4b8cebf1852e6c7c2048ac770762`.
- The linked Onshape model is a dimensional reference but is known to omit some screws and contain documented left/right assembly issues.
- Vansh's corrected CAD must identify every added or corrected part and its source.

## Terrain

- Publisher: USGS Astrogeology Science Center.
- Product: Mars 2020 Terrain Relative Navigation HiRISE DTM Mosaic.
- DOI: https://doi.org/10.5066/P9REJ9JN
- DTM: 1 m/pixel, Float32, Mars 2000 spherical equirectangular projection.
- Orthoimage: matching 0.25 m/pixel grayscale mosaic.
- Starter crop bounds and source URLs are in `Data/Manifests/jezero_starter.json`.
- Unity coordinate mapping and runtime construction are documented in `Docs/TERRAIN_IMPLEMENTATION.md`.
- Access constraints are listed as none; users should cite the authors and product.

## Geographic-rendering reference

- Sebastian Lague, *Geographical Adventures*, MIT licence.
- Pinned commit: `82fcda20bebb033c749b2339e9ce3a6e58007699`.
- Used as an architectural reference for geographic coordinates, custom meshes, compute processing, LOD, culling, and shaders.
- Earth-specific assets and gameplay are not runtime dependencies of T.E.R.R.A.

## Attribution rule

Every external file entering the project must record its origin, licence/usage terms, transformation history, and checksum before it can be used in a release.
