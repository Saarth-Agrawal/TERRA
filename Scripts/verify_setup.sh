#!/usr/bin/env bash
set -euo pipefail

root_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
errors=0

check_command() {
  if command -v "$1" >/dev/null 2>&1; then
    echo "[ok] $1: $(command -v "$1")"
  else
    echo "[missing] $1"
    errors=$((errors + 1))
  fi
}

check_file() {
  if [[ -f "$root_dir/$1" ]]; then
    echo "[ok] $1"
  else
    echo "[missing] $1"
    errors=$((errors + 1))
  fi
}

check_command git
check_command git-lfs
check_command gdalinfo
check_command gdal_translate

check_file Packages/manifest.json
check_file ProjectSettings/ProjectVersion.txt
check_file Data/Manifests/jezero_starter.json
check_file External/Manifests/references.json
check_file Scripts/prepare_unity_terrain.sh
check_file Assets/TERRA/Scripts/Terrain/JezeroTerrain.cs
check_file Assets/TERRA/Editor/JezeroSceneBuilder.cs
check_file Data/Derived/Mars/Jezero/jezero_landing_500m_dtm_float32.bin
check_file Data/Derived/Mars/Jezero/jezero_landing_500m_dtm_float32.hdr
check_file Data/Derived/Mars/Jezero/jezero_landing_500m_ortho_25cm.png
check_file Assets/StreamingAssets/TERRA/Mars/Jezero/jezero_landing_500m_dtm_float32.bin
check_file Assets/StreamingAssets/TERRA/Mars/Jezero/jezero_landing_500m_ortho_25cm.png

if [[ -d "/Applications/Unity Hub.app" ]]; then
  echo "[ok] Unity Hub"
else
  echo "[missing] Unity Hub"
  errors=$((errors + 1))
fi

unity_editor="/Applications/Unity/Hub/Editor/6000.3.18f1/Unity.app"
if [[ -d "$unity_editor" ]]; then
  echo "[ok] Unity Editor 6000.3.18f1"
else
  echo "[missing] Unity Editor 6000.3.18f1"
  errors=$((errors + 1))
fi

if [[ -d "/Applications/Blender.app" ]]; then
  echo "[ok] Blender"
else
  echo "[missing] Blender"
  errors=$((errors + 1))
fi

if [[ -d "/Applications/QGIS.app" ]]; then
  echo "[ok] QGIS"
else
  echo "[optional] QGIS is not installed; the required GDAL command-line pipeline is available."
fi

if ((errors > 0)); then
  echo "Setup has $errors missing requirement(s)."
  exit 1
fi

echo "Setup prerequisites are present."
