// Read trusted local assemblies as metadata. Never load a mod or its dependencies.
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Xml.Linq;

if (args is not (["path", _, _] or ["api", _, _] or ["api" or "il", _, _, _]))
{
    Console.Error.WriteLine("""
        Inspect path MOD_ROOT DLL_NAME
        Inspect api DLL TYPE [MEMBER_FRAGMENT]
        Inspect il  DLL TYPE METHOD
        Use a qualified name or an unambiguous short type name. Names are case-sensitive.
        """);
    return 2;
}

try
{
    bool path = args[0] == "path";
    if (path && (args[2] != Path.GetFileName(args[2]) || !args[2].EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
        throw new ArgumentException("Supply just the DLL filename in MOD_ROOT/Assemblies.");
    using var stream = File.OpenRead(path ? Path.Combine(args[1], "Assemblies", args[2]) : args[1]);
    string hash = Convert.ToHexStringLower(SHA256.HashData(stream));
    stream.Position = 0;
    using var pe = new PEReader(stream);
    var md = pe.GetMetadataReader();
    var assembly = md.GetAssemblyDefinition();
    var version = System.Diagnostics.FileVersionInfo.GetVersionInfo(stream.Name);
    Console.WriteLine($"{md.GetString(assembly.Name)} assembly={assembly.Version} file={version.FileVersion} product={version.ProductVersion} sha256={hash}");
    var names = new Names(md);
    if (path) Bind(args[1], md, names);
    else Inspect(pe, md, names, args[2], args.ElementAtOrDefault(3), args[0] == "il");
    return 0;
}
catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or BadImageFormatException
    or ArgumentException or InvalidOperationException or System.Xml.XmlException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static void Bind(string root, MetadataReader md, Names names)
{
    // Read only explicit links in a self-contained path. RimWorld resolves inherited fields and patches.
    var defs = Directory.EnumerateFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories)
        .Order(StringComparer.Ordinal).SelectMany(f => XElement.Load(f).Elements()).ToArray();
    static string Need(XElement e, string key) => e.Element(key)?.Value.Trim() is { Length: > 0 } value
        ? value : throw new InvalidDataException($"Missing {key} on {e.Element("defName")?.Value ?? e.Name.LocalName}");
    var paths = defs.Where(e => e.Name == "VanillaPsycastsExpanded.PsycasterPathDef")
        .ToDictionary(e => Need(e, "defName"), _ => 0);
    if (paths.Count == 0) throw new InvalidDataException("No local PsycasterPathDef");
    var types = md.TypeDefinitions.Where(h => !md.GetTypeDefinition(h).IsNested)
        .ToDictionary(h => names.Name(h));
    var spells = new Dictionary<string, XElement>();
    foreach (var def in defs.Where(e => e.Name == "VEF.Abilities.AbilityDef"))
    {
        var id = Need(def, "defName");
        var ext = def.Element("modExtensions")?.Elements("li").SingleOrDefault(e =>
            (string?)e.Attribute("Class") == "VanillaPsycastsExpanded.AbilityExtension_Psycast")
            ?? throw new InvalidDataException($"{id}: missing explicit VPE extension");
        spells.Add(id, ext);
        var path = Need(ext, "path");
        if (!paths.ContainsKey(path)) throw new InvalidDataException($"{id}: unknown path {path}");
        paths[path]++;
        var cls = Need(def, "abilityClass");
        if (!types.TryGetValue(cls, out var handle))
            throw new InvalidDataException($"{id}: missing TypeDef {cls}");
        var type = md.GetTypeDefinition(handle);
        if ((type.Attributes & (TypeAttributes.VisibilityMask | TypeAttributes.Abstract)) != TypeAttributes.Public
            || type.GetGenericParameters().Count != 0)
            throw new InvalidDataException($"{id}: expected a public concrete non-generic type");
        // Resolve only local intermediate classes. An identically named type from another DLL is insufficient.
        var seen = new HashSet<TypeDefinitionHandle>();
        while (type.BaseType.Kind == HandleKind.TypeDefinition && !type.BaseType.IsNil)
        {
            var parent = (TypeDefinitionHandle)type.BaseType;
            if (!seen.Add(parent)) throw new InvalidDataException($"{id}: cyclic base chain");
            type = md.GetTypeDefinition(parent);
        }
        if (type.BaseType.Kind != HandleKind.TypeReference || names.Name(type.BaseType) != "VEF.Abilities.Ability"
            || md.GetTypeReference((TypeReferenceHandle)type.BaseType).ResolutionScope is not { Kind: HandleKind.AssemblyReference } scope
            || md.GetString(md.GetAssemblyReference((AssemblyReferenceHandle)scope).Name) != "VEF")
            throw new InvalidDataException($"{id}: cannot trace local base chain to VEF.Abilities.Ability in VEF");
        Console.WriteLine($"{path} / {id} -> {cls}");
    }
    foreach (var (id, ext) in spells)
        foreach (var parent in ext.Element("prerequisites")?.Elements("li") ?? [])
            if (!spells.ContainsKey(parent.Value.Trim()))
                throw new InvalidDataException($"{id}: unknown local prerequisite {parent.Value}");
    foreach (var (id, count) in paths)
        if (count == 0) throw new InvalidDataException($"{id}: empty path");
    Console.WriteLine($"Bound abilities={spells.Count} paths={paths.Count}. Static metadata only.");
}

static void Inspect(PEReader pe, MetadataReader md, Names names, string query, string? member, bool il)
{
    var matches = md.TypeDefinitions.Where(h => names.Name(h) == query ||
        md.GetString(md.GetTypeDefinition(h).Name) == query).ToArray();
    if (matches.Length != 1)
        throw new InvalidDataException($"Expected one type {query}, got {matches.Length} {string.Join(", ", matches.Select(h => names.Name(h)))}");
    var type = md.GetTypeDefinition(matches[0]);
    Console.WriteLine($"{names.Name(matches[0])} : {names.Name(type.BaseType)}");
    int hits = 0;
    if (!il)
        foreach (var nested in type.GetNestedTypes())
        {
            var nestedName = names.Name(nested);
            if (!nestedName.Contains(member ?? "", StringComparison.Ordinal)) continue;
            Console.WriteLine($"nested {nestedName}");
            hits++;
        }
    if (!il)
        foreach (var h in type.GetFields())
        {
            var f = md.GetFieldDefinition(h);
            var name = md.GetString(f.Name);
            if (!name.Contains(member ?? "", StringComparison.Ordinal)) continue;
            Console.WriteLine($"{f.Attributes} {f.DecodeSignature(names, null)} {name}");
            hits++;
        }
    foreach (var h in type.GetMethods())
    {
        var method = md.GetMethodDefinition(h);
        var name = md.GetString(method.Name);
        if (il ? name != member : !name.Contains(member ?? "", StringComparison.Ordinal)) continue;
        Console.WriteLine($"{method.Attributes} {names.Method(h)}");
        if (il) Body.Print(pe, md, names, method);
        hits++;
    }
    if (hits == 0 && member != null) throw new InvalidDataException($"No declared member {member}");
}
