#!/usr/bin/env python3
"""Capture one evaluated C# compilation, including sources emitted by its generators."""

import argparse
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile


def evaluate(project, scratch, *args):
    result = scratch / "msbuild.json"
    subprocess.run(
        ["dotnet", "msbuild", project.name, "-nologo", *args, f"-getResultOutputFile:{result}"],
        cwd=project.parent, check=True,
    )
    with result.open(encoding="utf-8-sig") as reader:
        return json.load(reader)


def publish(capture, output):
    output.parent.mkdir(parents=True, exist_ok=True)
    fd, filename = tempfile.mkstemp(dir=output.parent)
    try:
        with os.fdopen(fd, "w", encoding="utf-8") as writer:
            json.dump(capture, writer, indent=2)
            writer.write("\n")
        os.replace(filename, output)
    finally:
        Path(filename).unlink(missing_ok=True)


def capture_project(project, configuration, framework, output, scratch):
    config = f"-p:Configuration={configuration}"
    properties = evaluate(
        project, scratch, config, "-getProperty:TargetFramework,TargetFrameworks",
    )["Properties"]
    frameworks = (properties["TargetFrameworks"] or properties["TargetFramework"]).split(";")
    if framework is None and len(frameworks) == 1:
        framework = frameworks[0]
    if not framework or framework not in frameworks:
        raise ValueError(f"select a declared --framework from {', '.join(frameworks)}")

    subprocess.run(
        ["dotnet", "build", project.name, "-c", configuration, "-f", framework, "--nologo"],
        cwd=project.parent, check=True,
    )
    tfm = f"-p:TargetFramework={framework}"
    properties = evaluate(
        project, scratch, config, tfm, "-getProperty:MSBuildProjectDirectory,IntermediateOutputPath",
    )["Properties"]
    intermediate = properties["IntermediateOutputPath"]
    if not intermediate:
        raise ValueError("the project has no IntermediateOutputPath")
    store = project.parent / intermediate / "codemetr"
    store.mkdir(parents=True, exist_ok=True)
    generated = Path(tempfile.mkdtemp(dir=store))
    keep_generated = False
    try:
        # NonExistentFile is an MSBuild CoreCompile output. A missing output forces csc
        # to run even when the ordinary build above has just compiled the same sources.
        capture = evaluate(
            project, scratch, config, tfm, "-t:Compile", "-p:BuildProjectReferences=false",
            "-p:ProvideCommandLineArgs=true", "-p:SkipCompilerExecution=false",
            "-p:EmitCompilerGeneratedFiles=true", f"-p:CompilerGeneratedFilesOutputPath={generated}",
            f"-p:NonExistentFile={generated / 'missing'}",
            "-getProperty:MSBuildProjectDirectory,AssemblyName,TargetFramework,Configuration",
            "-getItem:CscCommandLineArgs",
        )
        arguments = capture["Items"]["CscCommandLineArgs"]
        if not arguments:
            raise ValueError("MSBuild returned no CscCommandLineArgs for the target project")
        sources = sorted(generated.rglob("*.cs"))
        # MSBuild's other item metadata is computed even for compiler flags. Codemetr
        # reads Identity, the actual compiler argument, for every entry.
        capture["Items"]["CscCommandLineArgs"] = [
            {"Identity": arg["Identity"]} for arg in arguments
        ] + [{"Identity": str(path)} for path in sources]
        publish(capture, output)
        keep_generated = bool(sources)
        print(f"{output} ({framework}, {configuration}, {len(sources)} generated sources)")
    finally:
        if not keep_generated:
            shutil.rmtree(generated)


def main():
    parser = argparse.ArgumentParser(
        description="Build a trusted C# project and capture its compiler inputs for Codemetr --project-context.",
        epilog=("Uses Python 3.8+ and the project's .NET SDK with MSBuild -getResultOutputFile support. "
                "Keep the checkout, build outputs, references and captured generated sources available "
                "until analysis finishes. Each successful capture keeps its own generated sources "
                "under IntermediateOutputPath/codemetr."),
    )
    parser.add_argument("project", type=Path, help="path to a C# .csproj")
    parser.add_argument("--output", required=True, type=Path, help="destination .json file")
    parser.add_argument("--configuration", default="Release", help="build configuration (default: Release)")
    parser.add_argument("--framework", help="target framework (required for multi-target projects)")
    args = parser.parse_args()
    project = args.project.resolve()
    output = args.output.resolve()
    if project.suffix.lower() != ".csproj" or not project.is_file():
        parser.error(f"expected an existing .csproj: {project}")
    if output.suffix.lower() != ".json":
        parser.error("--output must be a .json file")
    try:
        with tempfile.TemporaryDirectory() as scratch:
            capture_project(project, args.configuration, args.framework, output, Path(scratch))
        return 0
    except (OSError, ValueError, KeyError, subprocess.CalledProcessError) as error:
        print(f"capture failed: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
