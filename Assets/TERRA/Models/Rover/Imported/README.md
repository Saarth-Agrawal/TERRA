# Rover runtime model output

`NASA_JPL_OSR_v2_Runtime.fbx` is generated locally from the untouched official
Onshape glTF by `Scripts/prepare_rover_runtime.py`. It preserves all named
objects, the nine major assembly groups, repeated-part instancing, and source
materials, while reducing polygon density enough for interactive inspection.

Use **T.E.R.R.A. > Rover > Import and Place NASA JPL Rover in Jezero** to place
the model at true scale. The FBX is visual-only: gameplay LODs and simple convex
physics proxies must remain separate so fasteners, wires, and gear teeth do not
become thousands of colliders.

The generated FBX is intentionally ignored by ordinary Git until Git LFS and
distribution/licence policy have been agreed for the team repository.
