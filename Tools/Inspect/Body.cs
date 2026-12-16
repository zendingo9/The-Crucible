using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

// Decode one named method locally. Never search raw bytes for tokens that can also occur in operands.
static class Body
{
    static readonly Dictionary<short, OpCode> Codes = typeof(OpCodes).GetFields()
        .Where(f => f.FieldType == typeof(OpCode)).Select(f => (OpCode)f.GetValue(null)!).ToDictionary(c => c.Value);

    public static void Print(PEReader pe, MetadataReader md, Names names, MethodDefinition method)
    {
        if (method.RelativeVirtualAddress == 0) throw new InvalidDataException("No IL body");
        var r = pe.GetMethodBody(method.RelativeVirtualAddress).GetILReader();
        while (r.RemainingBytes > 0)
        {
            int offset = r.Offset;
            var first = r.ReadByte();
            short code = first == 0xfe ? unchecked((short)(0xfe00 | r.ReadByte())) : first;
            if (!Codes.TryGetValue(code, out var op)) throw new InvalidDataException($"Invalid opcode at {offset:X4}");
            string operand = op.OperandType switch
            {
                OperandType.InlineNone => "",
                OperandType.InlineMethod or OperandType.InlineField or OperandType.InlineType or OperandType.InlineTok
                    => names.Name(MetadataTokens.EntityHandle(r.ReadInt32())),
                OperandType.InlineString => md.GetUserString(MetadataTokens.UserStringHandle(r.ReadInt32() & 0xffffff))
                    .Replace("\r", "\\r").Replace("\n", "\\n"),
                OperandType.InlineSig => $"signature {r.ReadInt32():X8}",
                OperandType.ShortInlineBrTarget => $"{r.ReadSByte() + r.Offset:X4}",
                OperandType.InlineBrTarget => $"{r.ReadInt32() + r.Offset:X4}",
                OperandType.InlineSwitch => SwitchTargets(ref r),
                OperandType.ShortInlineVar => r.ReadByte().ToString(),
                OperandType.InlineVar => r.ReadUInt16().ToString(),
                OperandType.ShortInlineI => r.ReadSByte().ToString(),
                OperandType.InlineI => r.ReadInt32().ToString(),
                OperandType.InlineI8 => r.ReadInt64().ToString(),
                OperandType.ShortInlineR => r.ReadSingle().ToString(),
                OperandType.InlineR => r.ReadDouble().ToString(),
                _ => throw new InvalidDataException($"Unknown operand for {op}")
            };
            Console.WriteLine($"{offset:X4} {op.Name} {operand}".TrimEnd());
        }
    }

    static string SwitchTargets(ref BlobReader r)
    {
        int n = r.ReadInt32();
        if (n < 0 || n > r.RemainingBytes / 4) throw new InvalidDataException("Invalid switch");
        int end = r.Offset + n * 4;
        var labels = new string[n];
        for (int i = 0; i < n; i++) labels[i] = $"{end + r.ReadInt32():X4}";
        return string.Join(", ", labels);
    }
}
