#!/usr/bin/env bash
set -euo pipefail

package=$(realpath -- "${1:?Supply the freshly packed tool path}")
version=${2:?Supply the expected package version}
work=$(mktemp -d)
trap 'rm -rf -- "$work"' EXIT
mkdir "$work/feed" "$work/before" "$work/after"

cp -- "$package" "$work/feed/"
cat > "$work/NuGet.Config" <<'CONFIG'
<configuration>
  <packageSources>
    <clear />
    <add key="release-artifact" value="feed" />
  </packageSources>
</configuration>
CONFIG

export NUGET_PACKAGES="$work/packages"
export NUGET_HTTP_CACHE_PATH="$work/http-cache"
dotnet tool install Codemetr.CSharp.Tool --version "$version" --tool-path "$work/tool" \
    --configfile "$work/NuGet.Config" --no-cache
tool="$work/tool/codemetr-csharp"
cd "$work"
test "$("$tool" --version)" = "$version"
"$tool" --help > help.txt

for tree in before after; do
    printf '%s\n' 'namespace Alpha;' 'class A { Beta.B Next() => new(); }' > "$tree/A.cs"
    printf '%s\n' 'namespace Spare;' 'class C { }' > "$tree/C.cs"
done
printf '%s\n' 'namespace Beta;' 'class B { }' > before/B.cs
printf '%s\n' 'namespace Beta;' 'class B { Alpha.A Back() => new(); }' > after/B.cs

"$tool" compare --before before --after after --format json > comparison.json
jq -e --arg version "$version" '
    .version == $version and (.layerEdges | length) == 1
    and (.layerEdges[0] | .fromType == "Beta.B" and .toType == "Alpha.A"
        and .location == {file: "B.cs", line: 2} and .origin.kind == "newInCode")
    and (.typeCycles | map(.witnessOrigin)) == ["newInCode"]
    and (.namespaceCycles | map(.witnessOrigin)) == ["newInCode"]
' comparison.json > /dev/null
printf 'Verified packed Codemetr.CSharp.Tool %s.\n' "$version"
