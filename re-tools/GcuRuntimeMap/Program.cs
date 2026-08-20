using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Iced.Intel;
using Microsoft.Diagnostics.Runtime;

internal static partial class Program
{
    private sealed record Options(int Pid, string Module, string? Capture, string Output, bool IncludeCode);

    private sealed class MethodRecord
    {
        public required string Type { get; init; }
        public required string Name { get; init; }
        public required string Signature { get; init; }
        public required string Token { get; init; }
        public required string MethodDesc { get; init; }
        public required string NativeCode { get; init; }
        public required uint HotSize { get; init; }
        public required string ColdCode { get; init; }
        public required uint ColdSize { get; init; }
        public required string CompilationType { get; init; }
        public required string IlAddress { get; init; }
        public required int IlLength { get; init; }
        public required string IlKind { get; init; }
        public string? IlBase64 { get; init; }
        public string? HotCodeBase64 { get; init; }
        public List<CallRecord> DirectCalls { get; } = [];
        public List<string> NativeEcCandidateConstants { get; } = [];
        public List<string> NativeIoctlCandidateConstants { get; } = [];
    }

    private sealed record CallRecord(string Instruction, string Target, string? ManagedTarget, string[] Context);
    private sealed record StackResolution(string Marker, string Kind, string Address, string? Method);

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
        int? pid = null;
        string module = "GCUService.exe";
        string? capture = null;
        string output = $"gcu-runtime-map-{DateTime.Now:yyyyMMdd-HHmmss}.json";
        bool includeCode = true;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--pid": pid = int.Parse(args[++i], CultureInfo.InvariantCulture); break;
                case "--module": module = args[++i]; break;
                case "--capture": capture = args[++i]; break;
                case "--output": output = args[++i]; break;
                case "--no-code": includeCode = false; break;
                case "--help":
                case "-h":
                    Console.WriteLine("GcuRuntimeMap [--pid PID] [--module GCUService.exe] [--capture log.jsonl] [--output map.json] [--no-code]");
                    Environment.Exit(0);
                    break;
                default: throw new ArgumentException($"Unknown option: {args[i]}");
            }
        }

        if (pid is null)
        {
            Process[] processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(module));
            if (processes.Length != 1)
                throw new InvalidOperationException($"Expected one {module} process, found {processes.Length}; pass --pid.");
            pid = processes[0].Id;
        }

        return new Options(pid.Value, module, capture, output, includeCode);
    }

    private static int Run(Options options)
    {
        Console.WriteLine($"Creating read-only process snapshot: PID {options.Pid}");
        DataTargetOptions targetOptions = new() { ForceCompleteRuntimeEnumeration = true };
        using DataTarget target = DataTarget.CreateSnapshotAndAttach(options.Pid, targetOptions);
        if (target.ClrVersions.Length == 0)
            throw new InvalidOperationException("Target contains no CLR runtime.");

        List<MethodRecord> methods = [];
        List<StackResolution> resolutions = [];
        List<object> runtimes = [];
        HashSet<ulong> seenMethodDescs = [];

        foreach (ClrInfo clrInfo in target.ClrVersions)
        {
            ClrRuntime runtime = clrInfo.CreateRuntime();
            ClrModule? module = runtime.EnumerateModules().FirstOrDefault(candidate =>
                string.Equals(Path.GetFileName(candidate.Name), options.Module, StringComparison.OrdinalIgnoreCase));
            if (module is null)
                continue;

            int before = methods.Count;
            foreach ((ulong methodTable, int _) in module.EnumerateTypeDefToMethodTableMap())
            {
                ClrType? type = runtime.GetTypeByMethodTable(methodTable);
                if (type is null)
                    continue;
                foreach (ClrMethod method in type.Methods)
                {
                    if (method.MethodDesc != 0 && !seenMethodDescs.Add(method.MethodDesc))
                        continue;
                    methods.Add(ReadMethod(target, method, options.IncludeCode));
                }
            }

            ResolveDirectCalls(target, runtime, methods.Skip(before));
            if (options.Capture is not null)
                resolutions.AddRange(ResolveCapture(runtime, options.Capture, options.Pid));

            runtimes.Add(new
            {
                version = clrInfo.Version.ToString(),
                debuggingLibraries = clrInfo.DebuggingLibraries.Select(library => library.FileName).ToArray(),
                module = module.Name,
                imageBase = Hex(module.ImageBase),
                size = module.Size,
                methods = methods.Count - before
            });
        }

        if (methods.Count == 0)
            throw new InvalidOperationException($"Managed module not found or contained no methods: {options.Module}");

        int nativeMethods = methods.Count(method => method.NativeCode != "0x0");
        int protectedIl = methods.Count(method => method.IlKind == "ldnull.throw");
        var document = new
        {
            sourcePid = options.Pid,
            capturedAt = DateTimeOffset.Now,
            safety = "Read-only PSS process snapshot; no target method invoked and no target memory written.",
            moduleFilter = options.Module,
            capture = options.Capture,
            pointerSize = target.DataReader.PointerSize,
            runtimes,
            summary = new
            {
                methods = methods.Count,
                nativeMethods,
                ldnullThrowBodies = protectedIl,
                resolvedCaptureFrames = resolutions.Count(resolution => resolution.Method is not null)
            },
            methods,
            captureStackResolutions = resolutions
        };

        JsonSerializerOptions jsonOptions = new() { WriteIndented = true };
        string fullOutput = Path.GetFullPath(options.Output);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutput)!);
        File.WriteAllText(fullOutput, JsonSerializer.Serialize(document, jsonOptions));
        Console.WriteLine($"Wrote {fullOutput}");
        Console.WriteLine($"Methods={methods.Count} native={nativeMethods} ldnull.throw={protectedIl} resolvedFrames={document.summary.resolvedCaptureFrames}");
        return 0;
    }

    private static MethodRecord ReadMethod(DataTarget target, ClrMethod method, bool includeCode)
    {
        HotColdRegions regions = method.HotColdInfo;
        ILInfo? il = method.GetILInfo();
        byte[] ilBytes = il is null ? [] : ReadBytes(target, il.Address, il.Length, 1024 * 1024);
        byte[] hotBytes = ReadBytes(target, regions.HotStart, checked((int)regions.HotSize), 1024 * 1024);
        string ilKind = ilBytes.Length == 2 && ilBytes[0] == 0x14 && ilBytes[1] == 0x7a
            ? "ldnull.throw"
            : ilBytes.Length == 0 ? "unavailable" : "cil";

        return new MethodRecord
        {
            Type = method.Type?.Name ?? "<unknown>",
            Name = method.Name ?? "<unknown>",
            Signature = method.Signature ?? "<unknown>",
            Token = $"0x{method.MetadataToken:x8}",
            MethodDesc = Hex(method.MethodDesc),
            NativeCode = Hex(method.NativeCode),
            HotSize = regions.HotSize,
            ColdCode = Hex(regions.ColdStart),
            ColdSize = regions.ColdSize,
            CompilationType = method.CompilationType.ToString(),
            IlAddress = Hex(il?.Address ?? 0),
            IlLength = il?.Length ?? 0,
            IlKind = ilKind,
            IlBase64 = includeCode && ilBytes.Length != 0 ? Convert.ToBase64String(ilBytes) : null,
            HotCodeBase64 = includeCode && hotBytes.Length != 0 ? Convert.ToBase64String(hotBytes) : null
        };
    }

    private static byte[] ReadBytes(DataTarget target, ulong address, int requested, int cap)
    {
        if (address == 0 || requested <= 0 || requested > cap)
            return [];
        byte[] bytes = new byte[requested];
        int read = target.DataReader.Read(address, bytes);
        if (read <= 0)
            return [];
        return read == bytes.Length ? bytes : bytes[..read];
    }

    private static void ResolveDirectCalls(DataTarget target, ClrRuntime runtime, IEnumerable<MethodRecord> records)
    {
        int bitness = target.DataReader.PointerSize == 8 ? 64 : 32;
        foreach (MethodRecord record in records)
        {
            if (record.HotCodeBase64 is null || record.NativeCode == "0x0")
                continue;
            byte[] code = Convert.FromBase64String(record.HotCodeBase64);
            ulong start = ParseHex(record.NativeCode);
            Decoder decoder = Decoder.Create(bitness, new ByteArrayCodeReader(code));
            decoder.IP = start;
            Queue<string> context = new();
            while (decoder.LastError == DecoderError.None && decoder.IP < start + (ulong)code.Length)
            {
                Instruction instruction = decoder.Decode();
                if (instruction.Code == Code.INVALID || instruction.Length == 0)
                    break;

                for (int operand = 0; operand < instruction.OpCount; operand++)
                {
                    if (!TryGetImmediate(instruction, operand, out ulong value))
                        continue;
                    if (value is >= 0x400 and <= 0xfff)
                        AddUnique(record.NativeEcCandidateConstants, $"0x{value:x}");
                    if (value is >= 0x9c400000 and <= 0x9c40ffff)
                        AddUnique(record.NativeIoctlCandidateConstants, $"0x{value:x8}");
                }

                string rendered = $"{Hex(instruction.IP)}: {instruction}";
                if (instruction.FlowControl == FlowControl.Call &&
                    instruction.Op0Kind is OpKind.NearBranch16 or OpKind.NearBranch32 or OpKind.NearBranch64)
                {
                    ulong destination = instruction.NearBranchTarget;
                    ClrMethod? targetMethod = runtime.GetMethodByInstructionPointer(destination);
                    record.DirectCalls.Add(new CallRecord(
                        Hex(instruction.IP),
                        Hex(destination),
                        targetMethod?.Signature,
                        context.Append(rendered).ToArray()));
                }

                context.Enqueue(rendered);
                while (context.Count > 12)
                    context.Dequeue();
            }
        }
    }

    private static void AddUnique(List<string> values, string value)
    {
        if (!values.Contains(value, StringComparer.OrdinalIgnoreCase))
            values.Add(value);
    }

    private static bool TryGetImmediate(Instruction instruction, int operand, out ulong value)
    {
        value = instruction.GetOpKind(operand) switch
        {
            OpKind.Immediate8 => instruction.Immediate8,
            OpKind.Immediate8_2nd => instruction.Immediate8_2nd,
            OpKind.Immediate16 => instruction.Immediate16,
            OpKind.Immediate32 => instruction.Immediate32,
            OpKind.Immediate64 => instruction.Immediate64,
            OpKind.Immediate8to16 => unchecked((ulong)(long)instruction.Immediate8to16),
            OpKind.Immediate8to32 => unchecked((ulong)(long)instruction.Immediate8to32),
            OpKind.Immediate8to64 => unchecked((ulong)instruction.Immediate8to64),
            OpKind.Immediate32to64 => unchecked((ulong)instruction.Immediate32to64),
            _ => ulong.MaxValue
        };
        return value != ulong.MaxValue;
    }

    private static IEnumerable<StackResolution> ResolveCapture(ClrRuntime runtime, string path, int pid)
    {
        string marker = "<before-marker>";
        foreach (string line in File.ReadLines(path))
        {
            JsonNode? node;
            try { node = JsonNode.Parse(line); }
            catch (JsonException) { continue; }
            if (node is null)
                continue;
            string? kind = node["kind"]?.GetValue<string>();
            if (kind == "host-marker")
            {
                marker = node["label"]?.GetValue<string>() ?? marker;
                continue;
            }
            if (node["pid"]?.GetValue<int>() is int eventPid && eventPid != pid)
                continue;

            if (kind == "managed-ec-caller")
            {
                string? callerAddress = node["caller"]?["address"]?.GetValue<string>();
                if (callerAddress is null)
                    continue;
                ulong address = ParseCaptureAddress(callerAddress);
                ClrMethod? method = runtime.GetMethodByInstructionPointer(address);
                yield return new StackResolution(marker, kind, Hex(address), method?.Signature);
                continue;
            }

            if (kind is not ("ec-write" or "ec-read" or "export-call"))
                continue;
            JsonNode? stack = node["stack"];
            if (stack is null)
                continue;
            foreach (Match match in AddressRegex().Matches(stack.ToJsonString()))
            {
                ulong address = ParseCaptureAddress(match.Value);
                ClrMethod? method = runtime.GetMethodByInstructionPointer(address);
                yield return new StackResolution(marker, kind, Hex(address), method?.Signature);
            }
        }
    }

    private static ulong ParseCaptureAddress(string value)
    {
        int prefix = value.IndexOf("0x", StringComparison.OrdinalIgnoreCase);
        if (prefix < 0)
            throw new FormatException($"Capture address is not hexadecimal: {value}");
        int end = prefix + 2;
        while (end < value.Length && Uri.IsHexDigit(value[end]))
            end++;
        return ulong.Parse(value.AsSpan(prefix + 2, end - prefix - 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }

    private static string Hex(ulong value) => $"0x{value:x}";
    private static ulong ParseHex(string value) => ulong.Parse(value.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    [GeneratedRegex("0x[0-9a-fA-F]+")]
    private static partial Regex AddressRegex();
}
