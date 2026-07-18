#!/usr/bin/env bash
set -euo pipefail

root_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
raw_dir="$root_dir/Data/Raw/Mars/Jezero"
derived_dir="$root_dir/Data/Derived/Mars/Jezero"

dtm_url="https://planetarymaps.usgs.gov/mosaic/mars2020_trn/HiRISE/JEZ_hirise_soc_006_DTM_MOLAtopography_DeltaGeoid_1m_Eqc_latTs0_lon0_blend40.tif"
ortho_url="https://asc-pds-services.s3.us-west-2.amazonaws.com/mosaic/mars2020_trn/HiRISE/JEZ_hirise_soc_006_orthoMosaic_25cm_Eqc_latTs0_lon0_first.tif"

dtm_crop="$raw_dir/jezero_landing_500m_dtm_1m.tif"
ortho_crop="$raw_dir/jezero_landing_500m_ortho_25cm.tif"
dtm_runtime="$derived_dir/jezero_landing_500m_dtm_float32.bin"
dtm_header="$derived_dir/jezero_landing_500m_dtm_float32.hdr"
ortho_runtime="$derived_dir/jezero_landing_500m_ortho_25cm.png"
checksums="$derived_dir/SHA256SUMS"

# 500 m square centered at 18.4447 N, 77.4508 E in the source Mars equirectangular CRS.
ulx="4590622.742938085"
uly="1093554.0134081263"
lrx="4591122.742938085"
lry="1093054.0134081263"

mkdir -p "$raw_dir" "$derived_dir"

export CPL_VSIL_CURL_ALLOWED_EXTENSIONS=".tif"

if [[ ! -f "$dtm_crop" ]]; then
  gdal_translate \
    -projwin "$ulx" "$uly" "$lrx" "$lry" \
    -of GTiff -co TILED=YES -co COMPRESS=DEFLATE -co PREDICTOR=3 \
    "/vsicurl/$dtm_url" "$dtm_crop"
fi

if [[ ! -f "$ortho_crop" ]]; then
  gdal_translate \
    -projwin "$ulx" "$uly" "$lrx" "$lry" \
    -of GTiff -co TILED=YES -co COMPRESS=DEFLATE \
    "/vsicurl/$ortho_url" "$ortho_crop"
fi

gdal_translate -of ENVI -ot Float32 -co INTERLEAVE=BSQ "$dtm_crop" "$dtm_runtime"
gdal_translate -of PNG "$ortho_crop" "$ortho_runtime"

(
  cd "$derived_dir"
  shasum -a 256 \
    "$(basename "$dtm_runtime")" \
    "$(basename "$dtm_header")" \
    "$(basename "$ortho_runtime")" >"$checksums"
)

gdalinfo -stats "$dtm_crop" >"$derived_dir/jezero_landing_500m_dtm_info.txt"
gdalinfo "$ortho_crop" >"$derived_dir/jezero_landing_500m_ortho_info.txt"

echo "Starter Jezero data is ready in $derived_dir"
