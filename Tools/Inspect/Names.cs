using System.Collections.Immutable;
using System.Reflection.Metadata;

// Keep namespaces, nested names, overloads and by-ref parameters visible for Harmony and UnsafeAccessor.
sealed class Names(MetadataReader md) : ISignatureTypeProvider<string, object?>
{
    string Qualify(StringHandle ns, StringHandle name) =>
        ns.IsNil ? md.GetString(name) : md.GetString(ns) + "." + md.GetString(name);

    public string Name(EntityHandle h)
    {
        if (h.IsNil) return "-";
        switch (h.Kind)
        {
            case HandleKind.TypeDefinition:
                var t = md.GetTypeDefinition((TypeDefinitionHandle)h);
                return t.IsNested ? Name(t.GetDeclaringType()) + "+" + md.GetString(t.Name) : Qualify(t.Namespace, t.Name);
            case HandleKind.TypeReference:
                var r = md.GetTypeReference((TypeReferenceHandle)h);
                return r.ResolutionScope.Kind == HandleKind.TypeReference
                    ? Name(r.ResolutionScope) + "+" + md.GetString(r.Name) : Qualify(r.Namespace, r.Name);
            case HandleKind.TypeSpecification:
                return md.GetTypeSpecification((TypeSpecificationHandle)h).DecodeSignature(this, null);
            case HandleKind.FieldDefinition:
                var f = md.GetFieldDefinition((FieldDefinitionHandle)h);
                return Name(f.GetDeclaringType()) + "." + md.GetString(f.Name);
            case HandleKind.MemberReference:
                var m = md.GetMemberReference((MemberReferenceHandle)h);
                var label = Name(m.Parent) + "." + md.GetString(m.Name);
                return m.GetKind() == MemberReferenceKind.Field ? label : Signature(label, m.DecodeMethodSignature(this, null));
            case HandleKind.MethodDefinition:
                return Method((MethodDefinitionHandle)h);
            case HandleKind.MethodSpecification:
                var s = md.GetMethodSpecification((MethodSpecificationHandle)h);
                return GetGenericInstantiation(Name(s.Method), s.DecodeSignature(this, null));
            default: return h.Kind.ToString();
        }
    }

    static string Signature(string name, MethodSignature<string> signature) =>
        $"{signature.ReturnType} {name}({string.Join(", ", signature.ParameterTypes)})";

    public string Method(MethodDefinitionHandle h)
    {
        var method = md.GetMethodDefinition(h);
        return Signature(Name(method.GetDeclaringType()) + "." + md.GetString(method.Name), method.DecodeSignature(this, null));
    }

    public string GetTypeFromDefinition(MetadataReader m, TypeDefinitionHandle h, byte k) => Name(h);
    public string GetTypeFromReference(MetadataReader m, TypeReferenceHandle h, byte k) => Name(h);
    public string GetTypeFromSpecification(MetadataReader m, object? c, TypeSpecificationHandle h, byte k) => Name(h);
    public string GetPrimitiveType(PrimitiveTypeCode code) => code.ToString();
    public string GetArrayType(string t, ArrayShape shape) => t + "[" + new string(',', shape.Rank - 1) + "]";
    public string GetSZArrayType(string t) => t + "[]";
    public string GetByReferenceType(string t) => t + "&";
    public string GetPointerType(string t) => t + "*";
    public string GetGenericInstantiation(string t, ImmutableArray<string> args) => $"{t}<{string.Join(", ", args)}>";
    public string GetGenericTypeParameter(object? c, int index) => "!" + index;
    public string GetGenericMethodParameter(object? c, int index) => "!!" + index;
    public string GetPinnedType(string t) => "pinned " + t;
    public string GetModifiedType(string modifier, string t, bool required) => $"{t} mod{(required ? "req" : "opt")}({modifier})";
    public string GetFunctionPointerType(MethodSignature<string> s) => Signature("*", s);
}
