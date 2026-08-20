using System.Text.Json;
using System.Text.RegularExpressions;
using Iced.Intel;

/*
 * Offline disassembler for the prepared runtime map.
 *
 * Reads gcu-runtime-index.json (methods with HotCodeBase64), selects the
 * methods matching --token / --name filters, and disassembles the native
 * hot code with Iced, annotating:
 *
 *   - EC RAM addresses (immediates 0x0400..0x0FFF)       [EC]
 *   - ACPIDriver IOCTL codes (0x9C40A4xx ..)             [IO]
 *   - direct call targets (from the snapshot DirectCalls)[call]
 *   - windows around calls to EC transports so the value
 *     registers (rdx=address, r8=value for MyEcCtrl.Write,
 *     rcx=address for Read) can be read by hand
 *
 * No live process, no snapshot, no target memory is required.
 */

internal static class Program
{
    private sealed class MethodRecord
    {
        public string? Type { get; init; }
        public string? Name { get; init; }
        public string? Signature { get; init; }
        public string? Token { get; init; }
        public string? NativeCode { get; init; }
        public int? HotSize { get; init; }
        public string? HotCodeBase64 { get; init; }
        public List<string>? NativeEcCandidateConstants { get; init; }
        public List<string>? NativeIoctlCandidateConstants { get; init; }
        public List<JsonElement>? DirectCalls { get; init; }
    }

    private static ulong ParseHex(string value) =>
        Convert.ToUInt64(value.Replace("0x", "", StringComparison.OrdinalIgnoreCase), 16);

    private static string Hex(ulong value, int width = 16) =>
        "0x" + value.ToString("x" + width);

    private static readonly HashSet<string> EcTransportNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "MyEcCtrl.Write", "MyEcCtrl.Read", "MyEcCtrl.SetCustomModetoEC",
        "MyEcCtrl.WriteOnly", "MyEcCtrl.WriteEx",
        "WMIEC.WMIWriteECRAM", "WMIEC.WMIReadECRAM",
        "AcpiCtrl.Write", "AcpiCtrl.WriteACPI",
        "WriteSmartApcTableByDll",
    };

    private static int Main(string[] args)
    {
        string index = "gcu-runtime-index.json";
        List<string> tokens = new();
        List<string> names = new();
        bool window = false;
        bool verbose = false;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--index": index = args[++i]; break;
                case "--token": tokens.Add(args[++i]); break;
                case "--name": names.Add(args[++i]); break;
                case "--window": window = true; break;
                case "--verbose": verbose = true; break;
                case "--help":
                    Console.WriteLine(
                        "GcuMethodDump [--index gcu-runtime-index.json] [--token 0x060019f7] [--name regex] [--window] [--verbose]");
                    return 0;
                default: throw new ArgumentException($"Unknown option: {args[i]}");
            }
        }

        if (tokens.Count == 0 && names.Count == 0)
            throw new ArgumentException("Provide at least one --token or --name filter.");

        using JsonDocument document = JsonDocument.Parse(
            File.ReadAllText(index), new JsonDocumentOptions { AllowTrailingCommas = true });
        JsonElement root = document.RootElement;
        JsonElement methods = root.GetProperty("methods");

        List<Regex> namePatterns = names.Select(n => new Regex(n, RegexOptions.IgnoreCase | RegexOptions.Compiled)).ToList();
        HashSet<string> wanted = tokens.ToHashSet(StringComparer.OrdinalIgnoreCase);

        int selected = 0;
        foreach (JsonElement element in methods.EnumerateArray())
        {
            string? token = element.TryGetProperty("Token", out JsonElement t) ? t.GetString() : null;
            if (token is null || (!wanted.Contains(token) && !MatchesNames(namePatterns, element)))
                continue;
            selected++;
            DumpMethod(element, window, verbose);
        }
        Console.WriteLine($"\n-- selected {selected} method(s) --");
        return 0;
    }

    private static bool MatchesNames(List<Regex> patterns, JsonElement element)
    {
        if (patterns.Count == 0)
            return false;
        string type = GetString(element, "Type") ?? "";
        string name = GetString(element, "Name") ?? "";
        string signature = GetString(element, "Signature") ?? "";
        string blob = $"{type} {name} {signature}";
        return patterns.Any(p => p.IsMatch(blob));
    }

    private static string? GetString(JsonElement element, string key) =>
        element.TryGetProperty(key, out JsonElement value) ? value.GetString() : null;

    private static void DumpMethod(JsonElement element, bool window, bool verbose)
    {
        string? type = GetString(element, "Type");
        string? name = GetString(element, "Name");
        string? signature = GetString(element, "Signature");
        string? token = GetString(element, "Token");
        string? codeB64 = GetString(element, "HotCodeBase64");
        string? native = GetString(element, "NativeCode");
        int? hotSize = element.TryGetProperty("HotSize", out JsonElement hs) ? hs.GetInt32() : null;

        Console.WriteLine("\n" + new string('=', 100));
        Console.WriteLine($"{type}.{name}");
        Console.WriteLine($"  token={token}  signature={signature}");
        Console.WriteLine($"  native={native}  hotSize={hotSize}  codeBytes={(codeB64 is null ? 0 : codeB64.Length * 3 / 4)}");
        if (element.TryGetProperty("DirectCalls", out JsonElement calls))
        {
            int ecCalls = calls.EnumerateArray()
                .Count(c => IsEcTransport(c));
            if (ecCalls > 0)
                Console.WriteLine($"  direct calls to EC transports: {ecCalls}");
        }
        if (codeB64 is null || native is null)
        {
            Console.WriteLine("  (no native code captured)");
            return;
        }

        byte[] code = Convert.FromBase64String(codeB64);
        ulong start = ParseHex(native);
        Decoder decoder = Decoder.Create(64, new ByteArrayCodeReader(code));
        decoder.IP = start;

        var instructions = new List<Instruction>();
        while (decoder.LastError == DecoderError.None && decoder.IP < start + (ulong)code.Length)
        {
            Instruction instruction = decoder.Decode();
            if (instruction.Code == Code.INVALID || instruction.Length == 0)
                break;
            instructions.Add(instruction);
        }

        // index: instruction -> EC addresses / ioctl codes / transport call target
        var addressOf = new Dictionary<int, List<string>>();
        var ioctlOf = new Dictionary<int, List<string>>();
        var callTarget = new Dictionary<int, string>();
        var callIsTransport = new HashSet<int>();

        var callMap = new Dictionary<ulong, string>();
        if (element.TryGetProperty("DirectCalls", out JsonElement dc))
        {
            foreach (JsonElement call in dc.EnumerateArray())
            {
                string? ip = call.TryGetProperty("Instruction", out JsonElement i) ? i.GetString() : null;
                string? target = call.TryGetProperty("ManagedTarget", out JsonElement m) ? m.GetString() : null;
                if (ip is not null && target is not null)
                {
                    try
                    {
                        callMap[ParseHex(ip)] = target;
                    }
                    catch (Exception)
                    {
                        // ignore unresolvable instruction addresses
                    }
                }
            }
        }

        for (int i = 0; i < instructions.Count; i++)
        {
            Instruction instruction = instructions[i];
            for (int operand = 0; operand < instruction.OpCount; operand++)
            {
                if (!TryGetImmediate(instruction, operand, out ulong value))
                    continue;
                if (value is >= 0x400 and <= 0xfff)
                    (addressOf.TryGetValue(i, out var list) ? list : addressOf[i] = new List<string>())
                        .Add($"0x{value:x}");
                if (value is >= 0x9c400000 and <= 0x9c40ffff)
                    (ioctlOf.TryGetValue(i, out var list) ? list : ioctlOf[i] = new List<string>())
                        .Add($"0x{value:x8}");
            }
            if (instruction.FlowControl == FlowControl.Call &&
                instruction.Op0Kind is OpKind.NearBranch16 or OpKind.NearBranch32 or OpKind.NearBranch64)
            {
                ulong dest = instruction.NearBranchTarget;
                if (callMap.TryGetValue(instruction.IP, out string? target))
                {
                    callTarget[i] = target;
                    if (IsEcTransportName(target))
                        callIsTransport.Add(i);
                }
                else
                {
                    callTarget[i] = Hex(dest);
                }
            }
        }

        for (int i = 0; i < instructions.Count; i++)
        {
            Instruction instruction = instructions[i];
            string line = $"{Hex(instruction.IP, 8)}: {instruction}";
            var notes = new List<string>();
            if (addressOf.TryGetValue(i, out var addrs))
            {
                notes.Add("[EC " + string.Join(",", addrs) + "]");
                if (!window && !verbose)
                {
                    // only print the addresses line and continue; keep output focused
                }
            }
            if (ioctlOf.TryGetValue(i, out var ios))
                notes.Add("[IO " + string.Join(",", ios) + "]");
            if (callTarget.TryGetValue(i, out string? target))
                notes.Add($"[call {target}]");

            bool isTransportCall = callIsTransport.Contains(i);
            bool hasEc = addressOf.ContainsKey(i);
            bool touched = isTransportCall || hasEc || ioctlOf.ContainsKey(i) || verbose;

            if (window && isTransportCall)
            {
                // print the previous 8 instructions once
                int from = Math.Max(0, i - 8);
                for (int w = from; w < i; w++)
                    Console.WriteLine($"{Hex(instructions[w].IP, 8)}: {instructions[w]}");
            }
            if (touched)
                Console.WriteLine(line + (notes.Count > 0 ? "    " + string.Join(" ", notes) : ""));
        }
        Console.WriteLine($"-- end {type}.{name} ({instructions.Count} instructions) --");
    }

    private static bool IsEcTransport(JsonElement call)
    {
        string? target = call.TryGetProperty("ManagedTarget", out JsonElement m) ? m.GetString() : null;
        return target is not null && IsEcTransportName(target);
    }

    private static bool IsEcTransportName(string target) =>
        EcTransportNames.Any(name => target.Contains(name, StringComparison.OrdinalIgnoreCase));

    private static bool TryGetImmediate(Instruction instruction, int operand, out ulong value)
    {
        value = 0;
        switch (instruction.GetOpKind(operand))
        {
            case OpKind.Immediate8: value = instruction.GetImmediate(operand) & 0xff; break;
            case OpKind.Immediate8_2nd: value = instruction.GetImmediate(operand) & 0xff; break;
            case OpKind.Immediate16: value = (ushort)instruction.GetImmediate(operand); break;
            case OpKind.Immediate32: value = (uint)instruction.GetImmediate(operand); break;
            case OpKind.Immediate32to64: value = (uint)instruction.GetImmediate(operand); break;
            case OpKind.Immediate64: value = (ulong)instruction.GetImmediate(operand); break;
            case OpKind.NearBranch16: value = instruction.NearBranchTarget; break;
            case OpKind.NearBranch32: value = instruction.NearBranchTarget; break;
            case OpKind.NearBranch64: value = instruction.NearBranchTarget; break;
            default: return false;
        }
        return true;
    }
}