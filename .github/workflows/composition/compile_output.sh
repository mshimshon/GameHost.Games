#!/bin/bash
set -euo pipefail

WORKSPACE="${GITHUB_WORKSPACE}"
VERSION="${VERSION_NEXT:-}"
VERSION_NS="${VERSION_NOSUFFIX:-}"
if [ -z "$VERSION_NS" ]; then
    VERSION_NS="$VERSION" # IF NOT PREVIEW SAY THE VERSION NO SUFFIX, IF PREVIEW YOU GET A x.x.x HERE
fi
MAJOR="${VERSION_NS%%.*}"
MAJOR_ZERO_ZERO="${MAJOR}.0.0" # FOR .NET PROJECT ASSEMBLY VERSION.

BRANCH="${BRANCH:-}"
echo "Releasing version: $VERSION"

OUT="/tmp/artifacts/output";
BUILD="/tmp/artifacts/build";
mkdir -p "$OUT"
mkdir -p "$BUILD"

PLUGIN="./src/GameHost/GameHost.csproj"
FILE_NAME=$(basename "$PLUGIN")
PROJECT_NAME="${FILE_NAME%.csproj}"

if [ ! -d "$WORKSPACE/src/Setup" ]; then
  echo "::error::Directory src/Setup does not exist"
  exit 1
fi

# Folders under src/Setup that are part of the release compilation
setupProjects=("ProjectZomboid")
manifestsArray="[]"
found_manifests=false
for name in "${setupProjects[@]}"; do
  projDir="$WORKSPACE/src/Setup/$name"
  csproj="$projDir/$name.csproj"
  [ -f "$csproj" ] || {
    echo "::error::Project file $csproj does not exist"
    exit 1
  }
  [ -f "$projDir/config/manifest.json" ] || {
    echo "::error::$projDir/config/manifest.json must be present"
    exit 1
  }
  found_manifests=true
    # Use jq to safely append the JSON file contents into our array
  manifestsArray="$(jq --argjson new_item "$(cat "$projDir/config/manifest.json")" '. + [$new_item]' <<< "$manifestsArray")"
  [ -f "$projDir/assets/server_banner.jpg" ] || {
    echo "::error::$projDir/assets/server_banner.jpg must be present"
    exit 1
  }

  [ -f "$projDir/config/game_info.json" ] || {
    echo "::error::$projDir/config/game_info.json must be present"
    exit 1
  }

  [ -f "$projDir/config/dependencies.json" ] || {
    echo "::error::$projDir/config/dependencies.json must be present"
    exit 1
  }
  changelog_file="/$OUT/${name}.$VERSION.md"
  if [ ! -f "$changelog_file" ]; then
    echo "Skipping $name: Changelog not found at $changelog_file"
    continue
  fi
  dotnet publish "$csproj" \
    -c Release \
    -r linux-x64 \
    -o "$BUILD/$name" \
    -p:InformationalVersion="$VERSION" \
    -p:FileVersion="$VERSION_NS" \
    -p:AssemblyVersion="$MAJOR_ZERO_ZERO"

    archive_name="${name}.${VERSION}.tar.gz"
    tar -czf "$OUT/$archive_name" -C "$BUILD/$name" .
done

mkdir -p "$OUT/_"
echo "$manifestsArray" > "$OUT/_/manifests.json"
cp "$WORKSPACE"/dep_debian_*_common.json "$OUT/_/"
