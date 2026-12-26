#!/usr/bin/env bash
# Packs the two packages into artifacts/packages and checks what is inside them. CI and the release
# both pack through here, so what a pull request checked is what gets published.
# Invoked as: pack.sh [version] (default: the one in src/Directory.Build.props)
set -euo pipefail

out=artifacts/packages

rm -rf "$out"
for project in eQuantic.Mapper eQuantic.Mapper.Generator; do
  dotnet pack "src/${project}/${project}.csproj" -c Release \
    ${1:+-p:Version="$1"} \
    -p:ContinuousIntegrationBuild=true \
    -o "$out"
done

# `dotnet pack` can leave a DLL out and still succeed: the generator's is added by a target of its
# csproj, and a pack that skips the build never runs it.
require() {
  local package="$1" entry="$2" entries
  entries="$(unzip -Z1 "$package")"
  if ! grep -qxF "$entry" <<< "$entries"; then
    printf '%s has no %s. It contains:\n%s\n' "$package" "$entry" "$entries" >&2
    exit 1
  fi
}

require "$out"/eQuantic.Mapper.[0-9]*.nupkg lib/netstandard2.0/eQuantic.Mapper.dll
require "$out"/eQuantic.Mapper.Generator.[0-9]*.nupkg analyzers/dotnet/cs/eQuantic.Mapper.Generator.dll

echo "Both packages have their DLLs."
