#!/usr/bin/env bash
set -euo pipefail

root_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
reference_dir="$root_dir/External/References"

mkdir -p "$reference_dir"

fetch_sparse_reference() {
  local name="$1"
  local repository="$2"
  local commit="$3"
  shift 3
  local destination="$reference_dir/$name"

  if [[ -d "$destination/.git" ]]; then
    echo "$name already exists; verifying pinned commit."
  else
    git clone --filter=blob:none --no-checkout "$repository" "$destination"
  fi

  git -C "$destination" sparse-checkout init --cone
  git -C "$destination" sparse-checkout set "$@"
  git -C "$destination" fetch --depth 1 origin "$commit"
  git -C "$destination" checkout --detach "$commit"
}

fetch_sparse_reference \
  "nasa-jpl-open-source-rover" \
  "https://github.com/nasa-jpl/open-source-rover.git" \
  "50dca639560b4b8cebf1852e6c7c2048ac770762" \
  README.md LICENSE.txt mechanical electrical parts_list expansion

fetch_sparse_reference \
  "sebastian-lague-geographical-adventures" \
  "https://github.com/SebLague/Geographical-Adventures.git" \
  "82fcda20bebb033c749b2339e9ce3a6e58007699" \
  README.md LICENSE ProjectSettings Packages Assets/Scripts Assets/Plugins

echo "Pinned reference repositories are available in $reference_dir"

