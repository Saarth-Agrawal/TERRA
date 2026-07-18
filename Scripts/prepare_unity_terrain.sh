#!/usr/bin/env bash
set -euo pipefail

root_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
source_dir="$root_dir/Data/Derived/Mars/Jezero"
target_dir="$root_dir/Assets/StreamingAssets/TERRA/Mars/Jezero"

height_name="jezero_landing_500m_dtm_float32.bin"
header_name="jezero_landing_500m_dtm_float32.hdr"
image_name="jezero_landing_500m_ortho_25cm.png"

for required_file in "$height_name" "$header_name" "$image_name"; do
  if [[ ! -f "$source_dir/$required_file" ]]; then
    echo "Missing $source_dir/$required_file"
    echo "Run Scripts/download_starter_data.sh first."
    exit 1
  fi
done

mkdir -p "$target_dir"
cp "$source_dir/$height_name" "$target_dir/$height_name"
cp "$source_dir/$header_name" "$target_dir/$header_name"
cp "$source_dir/$image_name" "$target_dir/$image_name"
cp "$root_dir/Data/Manifests/jezero_starter.json" "$target_dir/dataset_manifest.json"

expected_height_bytes=$((501 * 501 * 4))
actual_height_bytes="$(stat -f '%z' "$target_dir/$height_name")"
if [[ "$actual_height_bytes" -ne "$expected_height_bytes" ]]; then
  echo "Unexpected height-field size: $actual_height_bytes bytes; expected $expected_height_bytes."
  exit 1
fi

echo "Prepared Unity Jezero runtime data in $target_dir"
