using System.Globalization;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;

internal static class Program
{
    private sealed record Options(string AssemblyPath, string OutputPath, bool IncludeAllIl);

    private sealed class MethodRecord
    {
        public required string Type { get; init; }
        public required string Name { get; init; }
        public required string Signature { get; init; }
        public required string Token { get; init; }
        public required string BodyKind { get; init; }
        public required int IlLength { get; init; }
        public List<int> IntegerConstants { get; } = [];
        public List<string> StringConstants { get; } = [];
        public List<string> Calls { get; } = [];
        public List<string> EcCandidateConstants { get; } = [];
        public List<string> Il { get; } = [];
    }

    public static int Main(string[] args)
    {
        try
        {
            Options options = ParseOptions(args);
            return Run(options);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"Error: {error.Message}");
            return 1;
        }
    }

    private static Options ParseOptions(string[] args)
    {
        string? assembly = null;
        string output = $"gcu-static-write-map-{DateTime.Now:yyyyMMdd-HHmmss}.json";
        bool includeAll = false;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--assembly": assembly = args[++i]; break;
                case "--output": output = args[++i]; break;
                case "--all-il": includeAll = true; break;
                case "--help":
                case "-h":
                    Console.WriteLine("GcuStaticMap [--assembly GCUService.exe] [--output map.json] [--all-il]");
                    Environment.Exit(0);
                    break;
                default: throw new ArgumentException($"Unknown option: {args[i]}");
            }
        }

        assembly ??= Directory.EnumerateFiles(
                @"C:\Program Files\OEM",
                "GCUService.exe",
                SearchOption.AllDirectories)
            .FirstOrDefault() ?? throw new FileNotFoundException("GCUService.exe not found");
        return new Options(Path.GetFullPath(assembly), Path.GetFullPath(output), includeAll);
    }

    private static int Run(Options options)
    {
        ReaderParameters reader = new() { ReadSymbols = false, InMemory = true };
        using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(options.AssemblyPath, reader);
        List<MethodRecord> records = [];
        int methods = 0;
        int withBodies = 0;
        int candidateMethods = 0;
        int stubMethods = 0;

        foreach (TypeDefinition type in AllTypes(assembly.MainModule.Types))
        {
            foreach (MethodDefinition method in type.Methods)
            {
                methods++;
                MethodRecord record = ReadMethod(type, method, options.IncludeAllIl);
                if (record.BodyKind == "no-body")
                    continue;
                withBodies++;
                if (record.BodyKind == "throw-stub")
                    stubMethods++;

                bool candidate = IsCandidate(record);
                if (candidate)
                    candidateMethods++;
                if (candidate || options.IncludeAllIl)
                    records.Add(record);
            }
        }

        var document = new
        {
            source = options.AssemblyPath,
            assembly = assembly.Name.FullName,
            extractedAt = DateTimeOffset.Now,
            safety = "Static metadata and CIL only; no assembly code loaded or invoked.",
            summary = new { methods, withBodies, stubMethods, candidateMethods, emittedMethods = records.Count },
            methods = records
        };
        JsonSerializerOptions json = new() { WriteIndented = true };
        Directory.CreateDirectory(Path.GetDirectoryName(options.OutputPath)!);
        File.WriteAllText(options.OutputPath, JsonSerializer.Serialize(document, json));
        Console.WriteLine($"Wrote {options.OutputPath}");
        Console.WriteLine($"methods={methods} bodies={withBodies} stubs={stubMethods} candidates={candidateMethods} emitted={records.Count}");
        return 0;
    }

    private static IEnumerable<TypeDefinition> AllTypes(IEnumerable<TypeDefinition> roots)
    {
        foreach (TypeDefinition type in roots)
        {
            yield return type;
            foreach (TypeDefinition nested in AllTypes(type.NestedTypes))
                yield return nested;
        }
    }

    private static MethodRecord ReadMethod(TypeDefinition type, MethodDefinition method, bool includeAllIl)
    {
        MethodRecord record = new()
        {
            Type = type.FullName,
            Name = method.Name,
            Signature = method.FullName,
            Token = $"0x{method.MetadataToken.ToInt32():x8}",
            BodyKind = Classify(method),
            IlLength = method.HasBody ? method.Body.CodeSize : 0
        };
        if (!method.HasBody)
            return record;

        foreach (Instruction instruction in method.Body.Instructions)
        {
            if (instruction.OpCode.Code is Code.Ldc_I4_M1 or >= Code.Ldc_I4_0 and <= Code.Ldc_I4_8)
            {
                int value = instruction.OpCode.Code == Code.Ldc_I4_M1
                    ? -1
                    : (int)instruction.OpCode.Code - (int)Code.Ldc_I4_0;
                AddInteger(record, value);
            }
            else if (instruction.OpCode.Code == Code.Ldc_I4)
                AddInteger(record, (int)instruction.Operand);
            else if (instruction.OpCode.Code == Code.Ldc_I4_S)
                AddInteger(record, (sbyte)instruction.Operand);
            else if (instruction.OpCode.Code == Code.Ldc_I8)
                AddInteger(record, unchecked((int)(long)instruction.Operand));
            else if (instruction.OpCode.Code == Code.Ldstr && instruction.Operand is string text)
                record.StringConstants.Add(text);
            else if (instruction.Operand is MethodReference called)
                record.Calls.Add(called.FullName);

            if (includeAllIl || IsInterestingInstruction(instruction, record))
                record.Il.Add(FormatInstruction(instruction));
        }
        return record;
    }

    private static void AddInteger(MethodRecord record, int value)
    {
        record.IntegerConstants.Add(value);
        if (value is >= 0x400 and <= 0x0fff)
            record.EcCandidateConstants.Add($"0x{value:x}");
        if (value is >= unchecked((int)0x9c400000) and <= unchecked((int)0x9c40ffff))
            record.EcCandidateConstants.Add($"0x{value:x8}");
    }

    private static bool IsInterestingInstruction(Instruction instruction, MethodRecord record)
    {
        if (instruction.Operand is MethodReference called)
            return IsHardwareName(called.FullName);
        return record.EcCandidateConstants.Count > 0 ||
               record.StringConstants.Any(value => IsHardwareName(value));
    }

    private static bool IsCandidate(MethodRecord record)
    {
        return record.EcCandidateConstants.Count > 0 ||
               record.Calls.Any(IsHardwareName) ||
               record.StringConstants.Any(IsHardwareName) ||
               IsHardwareName(record.Type) ||
               IsHardwareName(record.Name);
    }

    private static bool IsHardwareName(string value)
    {
        return value.Contains("EC", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("ECR", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("Write", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("Read", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("Power", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("Battery", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("Charge", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("Fan", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("RGB", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("ACPI", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("UEFI", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("SMAPC", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("WMI", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("USB", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("Sleep", StringComparison.OrdinalIgnoreCase);
    }

    private static string Classify(MethodDefinition method)
    {
        if (!method.HasBody)
            return "no-body";
        if (method.Body.Instructions.Any(instruction => instruction.OpCode.Code == Code.Throw) &&
            method.Body.Instructions.Count <= 8)
            return "throw-stub";
        return "cil";
    }

    private static string FormatInstruction(Instruction instruction)
    {
        string operand = instruction.Operand switch
        {
            null => "",
            string text => $"\"{text.Replace("\"", "\\\"")}\"",
            MethodReference called => called.FullName,
            FieldReference field => field.FullName,
            TypeReference type => type.FullName,
            Instruction target => $"IL_{target.Offset:x4}",
            Instruction[] targets => string.Join(", ", targets.Select(target => $"IL_{target.Offset:x4}")),
            _ => Convert.ToString(instruction.Operand, CultureInfo.InvariantCulture) ?? ""
        };
        return $"IL_{instruction.Offset:x4}: {instruction.OpCode.Name}{(operand.Length == 0 ? "" : " " + operand)}";
    }
}
