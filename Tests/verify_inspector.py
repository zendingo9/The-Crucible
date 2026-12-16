"""Run with python -B Tests/verify_inspector.py and .NET 10. No game files required."""
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory


tool = Path(__file__).resolve().parents[1] / "Tools/Inspect"
project = """<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><TargetFramework>net10.0</TargetFramework>
<RestoreSources>$(MSBuildProjectDirectory)</RestoreSources></PropertyGroup>
{reference}</Project>"""
path = "<VanillaPsycastsExpanded.PsycasterPathDef><defName>P</defName></VanillaPsycastsExpanded.PsycasterPathDef>"
xml = f"""<Defs>
{path}
<VEF.Abilities.AbilityDef><defName>Spell</defName><abilityClass>Example.Cast</abilityClass>
<modExtensions><li Class="VanillaPsycastsExpanded.AbilityExtension_Psycast">
<path>P</path></li></modExtensions></VEF.Abilities.AbilityDef>
</Defs>"""


def run(*args, code=0, contains):
    result = subprocess.run(["dotnet", *args], text=True, capture_output=True)
    output = result.stdout + result.stderr
    if result.returncode != code or contains not in output:
        raise AssertionError(output)


def verify(root):
    # Minimal synthetic metadata, never referenced by the real project or loaded by the inspector.
    for name, source, reference in [
        ("VEF", "namespace VEF.Abilities; public class Ability {}", ""),
        ("Example", """namespace Example;
public abstract class Base : VEF.Abilities.Ability {}
public class Cast : Base {
    private static int Twice(ref int value) => value + value;
    public int Total(int x) => Twice(ref x);
}
public class Other {}
""", '<ItemGroup><ProjectReference Include="../VEF/VEF.csproj"/></ItemGroup>')]:
        folder = root / name
        folder.mkdir()
        (folder / f"{name}.csproj").write_text(project.format(reference=reference))
        (folder / "Types.cs").write_text(source)
    mod = root / "Mod"
    defs = mod / "Defs/One.xml"
    defs.parent.mkdir(parents=True)
    defs.write_text(xml)
    output = mod / "Assemblies"
    subprocess.run(["dotnet", "build", root / "Example", "-o", output, "-v:q"], check=True)
    subprocess.run(["dotnet", "build", tool, "-o", root / "Inspect", "-v:q"], check=True)
    inspector = root / "Inspect/Inspect.dll"
    dll = output / "Example.dll"
    bind = (inspector, "path", mod, dll.name)
    run(*bind, contains="Bound abilities=1 paths=1")
    run(inspector, "api", dll, "Cast", "Twice", contains="Twice(Int32&)")
    run(inspector, "il", dll, "Example.Cast", "Total", contains="call Int32 Example.Cast.Twice")
    run(inspector, "api", dll, "Cast", "Absent", code=1, contains="No declared member")
    for old, new, error in [
        ("Example.Cast", "Example.cast", "missing TypeDef"),
        ("Example.Cast", "Example.Other", "base chain"),
        ("Example.Cast", "Example.Base", "public concrete"),
        ("<path>P", "<path>Absent", "unknown path"),
        ("</li>", "<prerequisites><li>Absent</li></prerequisites></li>", "unknown local prerequisite"),
        ("</Defs>", path.replace(">P<", ">Empty<") + "</Defs>", "empty path"),
    ]:
        defs.write_text(xml.replace(old, new))
        run(*bind, code=1, contains=error)
    print("One-spell binding, API signatures, method bodies and negative controls passed.")


if __name__ == "__main__":
    with TemporaryDirectory() as folder:
        verify(Path(folder))
