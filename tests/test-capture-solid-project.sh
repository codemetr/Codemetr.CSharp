#!/usr/bin/env bash
# Run after the repository's Release build.
set -euo pipefail

repo=$(cd -- "$(dirname -- "$0")/.." && pwd)
scratch=$(mktemp -d)
trap 'rm -rf -- "$scratch"' EXIT
cd "$scratch"
cp "$repo/global.json" .
mkdir -p 'Target Project' Dependency
cat > Directory.Build.props <<'XML'
<Project><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>
XML
cat > Directory.Build.targets <<'XML'
<Project>
  <Target Name="RejectUnexpectedCapture" BeforeTargets="CoreCompile"
      Condition="'$(EmitCompilerGeneratedFiles)' == 'true' and ('$(MSBuildProjectName)' == 'Dependency' or Exists('$(MSBuildProjectDirectory)/reject-capture'))">
    <Error Text="Deliberate capture failure for $(MSBuildProjectName)" />
  </Target>
</Project>
XML
cat > 'Target Project/Target.csproj' <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup><ProjectReference Include="../Dependency/Dependency.csproj" /></ItemGroup>
</Project>
XML
echo '<Project Sdk="Microsoft.NET.Sdk" />' > Dependency/Dependency.csproj
cat > Dependency/Code.cs <<'CS'
using System.Text.RegularExpressions;
public static partial class Dependency {
    [GeneratedRegex("dependency")] public static partial Regex Pattern();
}
CS
cat > 'Target Project/Code.cs' <<'CS'
using System.Text.RegularExpressions;
public static partial class Target {
    [GeneratedRegex("target")] public static partial Regex Pattern();
    public static Regex Other() => Dependency.Pattern();
}
CS

capture() {
    dotnet msbuild "$repo/scripts/capture-solid-project.proj" \
        "-p:CaptureProject=$scratch/Target Project/Target.csproj" "-p:CaptureOutput=$scratch/context.json" \
        -p:CaptureFramework=net10.0 -p:Configuration=Release
}
analyze() {
    dotnet run --project "$repo/src/Codemetr.CSharp.Tool" -c Release --no-build -- analyze \
        --root "$scratch/Target Project" --solid-principle S --project-context "$scratch/$1"
}

capture
cp context.json original.json
python3 - <<'PY'
import json
from pathlib import Path

data = json.loads(Path("original.json").read_bytes())
args = data["Items"]["CscCommandLineArgs"]
generated, = [arg for arg in args if arg["Identity"].endswith(".g.cs")]
source = Path(generated["Identity"])
assert "partial class Target" in source.read_text(encoding="utf-8-sig")
(source.parent / "stale.cs").write_text("deliberately invalid C#")
args.remove(generated)
Path("control.json").write_text(json.dumps(data))
PY
analyze control.json > control-report.json
capture
analyze original.json > first-report.json
analyze context.json > second-report.json
cp context.json published.json
touch 'Target Project/reject-capture'
if capture > failure.log 2>&1; then
    echo "Expected the forced compiler pass to fail" >&2
    exit 1
fi
grep -Fq 'Deliberate capture failure for Target' failure.log
cmp published.json context.json

python3 - <<'PY'
import json
from pathlib import Path

def data(name):
    return json.loads(Path(name).read_bytes())

def generated_path(name):
    args = data(name)["Items"]["CscCommandLineArgs"]
    source, = [Path(arg["Identity"]) for arg in args if arg["Identity"].endswith(".g.cs")]
    assert source.is_file()
    assert Path("Target Project/obj").resolve() in source.resolve().parents
    assert all(not arg["Identity"].endswith("stale.cs") for arg in args)
    return source

assert generated_path("original.json") != generated_path("context.json")
assert data("control-report.json")["solidCoverage"]["s"]["compilationErrors"] > 0
for report in ("first-report.json", "second-report.json"):
    assert data(report)["solidCoverage"]["s"]["compilationErrors"] == 0
PY
