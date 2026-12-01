"""Integration test for the capture CLI. Run after the Release build."""

import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest


REPO = Path(__file__).resolve().parents[1]
HELPER = REPO / "scripts" / "capture-solid-project.py"
TOOL = REPO / "src" / "Codemetr.CSharp.Tool"
PROJECT = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
  {extra}
</Project>
"""
SOURCE = """using System.Text.RegularExpressions;
public static partial class {name} {{
    [GeneratedRegex("{name}")] public static partial Regex Pattern();
    {extra}
}}
"""


FAIL_CAPTURE = """<Target Name="FailCapture" BeforeTargets="CoreCompile"
                    Condition="'$(EmitCompilerGeneratedFiles)' == 'true'">
                    <Error Text="Deliberate capture failure" /></Target>"""


class CaptureTests(unittest.TestCase):
    def compilation_errors(self, project, capture):
        result = subprocess.run(
            ["dotnet", "run", "--project", TOOL, "-c", "Release", "--no-build", "--", "analyze",
             "--root", project.parent, "--solid-principle", "S", "--project-context", capture],
            cwd=REPO, check=True, stdout=subprocess.PIPE,
        )
        return json.loads(result.stdout)["solidCoverage"]["s"]["compilationErrors"]

    def test_isolated_repeatable_capture_with_generator(self):
        with tempfile.TemporaryDirectory() as temporary:
            root = Path(temporary)
            shutil.copyfile(REPO / "global.json", root / "global.json")
            library = root / "Dependency"
            library.mkdir()
            # Compiling this reference in the capture pass would mix generator outputs.
            (library / "Dependency.csproj").write_text(PROJECT.format(extra=FAIL_CAPTURE))
            (library / "Code.cs").write_text(SOURCE.format(name="Dependency", extra=""))
            app = root / "Target Project"
            app.mkdir()
            project = app / "Target.csproj"
            reference = '<ItemGroup><ProjectReference Include="../Dependency/Dependency.csproj" /></ItemGroup>'
            project.write_text(PROJECT.format(extra=reference))
            (app / "Code.cs").write_text(SOURCE.format(
                name="Target", extra="public static Regex Other() => Dependency.Pattern();",
            ))

            output = root / "context.json"
            command = [sys.executable, HELPER, project, "--framework", "net10.0", "--output", output]
            previous = set()
            for attempt in range(2):
                subprocess.run(command, cwd=root, check=True)
                self.assertEqual(self.compilation_errors(project, output), 0)
                data = json.loads(output.read_bytes())
                arguments = data["Items"]["CscCommandLineArgs"]
                generated = [arg for arg in arguments if arg["Identity"].endswith(".cs")
                             and "codemetr" in Path(arg["Identity"]).parts]
                self.assertEqual(len(generated), 1)
                source = Path(generated[0]["Identity"])
                self.assertIn("partial class Target", source.read_text(encoding="utf-8-sig"))
                self.assertNotIn(source, previous)
                previous.add(source)
                self.assertTrue(all(path.is_file() for path in previous))
                if attempt == 0:
                    # Replaying the same arguments without the generated implementation must fail binding.
                    arguments.remove(generated[0])
                    control = root / "control.json"
                    control.write_text(json.dumps(data))
                    self.assertGreater(self.compilation_errors(project, control), 0)
                    (source.parent / "stale.cs").write_text("deliberately invalid C#")

            before = output.read_bytes()
            # Fail only the forced compile. The ordinary build with project references still succeeds.
            project.write_text(PROJECT.format(extra=reference + FAIL_CAPTURE))
            result = subprocess.run(command, cwd=root, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
            self.assertNotEqual(result.returncode, 0)
            self.assertIn(b"Deliberate capture failure", result.stdout)
            self.assertEqual(output.read_bytes(), before)
            self.assertTrue(all(path.is_file() for path in previous))


if __name__ == "__main__":
    unittest.main()
