#!/usr/bin/env bash
# semantic-release prepare step: stamp the computed version and pack both packages.
# Invoked as: release-prepare.sh <version>
set -euo pipefail

version="$1"

# Keep the repo's default version in sync with the release
# (committed back to the branch by @semantic-release/git).
props=src/Directory.Build.props
sed "s|<Version>[^<]*</Version>|<Version>${version}</Version>|" "$props" > "${props}.tmp"
mv "${props}.tmp" "$props"

bash .github/scripts/pack.sh "$version"
