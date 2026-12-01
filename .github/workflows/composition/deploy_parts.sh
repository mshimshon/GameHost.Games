#!/bin/bash
set -euo pipefail

WORKSPACE="${GITHUB_WORKSPACE}"
VERSION="${VERSION_NEXT:-}"
BRANCH="${BRANCH:-}"
echo "Releasing version: $VERSION"
OUT="/tmp/artifacts/output";
tarball_files="$(find "$OUT" -name '*.tar.gz' | sort)"
for tarball in $tarball_files; do
  filename="$(basename "$tarball")"
  base_no_ext="${filename%.tar.gz}"
  name="${base_no_ext%.$VERSION}"
  tag_name="${name}-v${VERSION}"
  echo "Creating release $tag_name with file $filename..."
  gh release create "$tag_name" "$tarball" --title "${name} v$VERSION" --notes-file "$OUT/${name}.$VERSION.md" \
  $([[ "$VERSION" == *-* ]] && echo "--prerelease")
done

gh release create "v$VERSION" "$OUT/_"/* --title "Registry v$VERSION" --notes-file "$OUT/${name}.$VERSION.md" \
  $([[ "$VERSION" == *-* ]] && echo "--prerelease")

git fetch --tags --quiet

mkdir -p /tmp/artifacts/cdn
git tag -l "*-v*" "v*" --sort=-v:refname | awk -F'-v' '{
  if (NF > 1) {
    key = $1
    ver = substr($0, length($1) + 3)
  } else {
    key = "_"
    ver = substr($0, 2)
  }
  if (!seen[key]++) {
    out = out (out ? "," : "") key ":" ver
  }
} END { print out }' > /tmp/artifacts/cdn/registry.txt
