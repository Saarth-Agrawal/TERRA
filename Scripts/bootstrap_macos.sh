#!/usr/bin/env bash
set -euo pipefail

required_commands=(git git-lfs gdalinfo gdal_translate)
missing=()

for command_name in "${required_commands[@]}"; do
  if ! command -v "$command_name" >/dev/null 2>&1; then
    missing+=("$command_name")
  fi
done

if ((${#missing[@]} > 0)); then
  echo "Missing command-line tools: ${missing[*]}"
  echo "Install them with: brew install gdal git-lfs"
  exit 1
fi

for app in "Unity Hub" Blender; do
  if [[ ! -d "/Applications/$app.app" ]]; then
    echo "Missing application: $app"
  fi
done

if [[ ! -d "/Applications/QGIS.app" ]]; then
  echo "Optional application not installed: QGIS (GDAL is sufficient for the scripted pipeline)"
fi

git lfs install --local

echo "Command-line setup is ready."
echo "Use Unity Hub to install Unity 6000.3.18f1 for Apple silicon, then add this repository as a project."
