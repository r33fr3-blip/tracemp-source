using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using Bootstrapper;
using GTANetworkInternals;
using MP.Legacy;

namespace MP.Neptune;

internal static class Program
{
    static int Main(string[] args)
    {
        try {
            NativeBindings.Attach();
            var fields = typeof(Rage).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => typeof(Delegate).IsAssignableFrom(f.FieldType)).ToArray();
            if (fields.Any(field => field.GetValue(null) == null)) throw new InvalidOperationException("An MP native binding is missing.");
            if (args is ["--verify-abi"]) { Console.WriteLine($"MP Neptune: {fields.Length} managed native bindings verified"); return 0; }
            if (args is not ["--engine-config", _]) throw new ArgumentException("Use --engine-config with a private instance configuration.");
            var configuration = JsonSerializer.Deserialize<EngineConfiguration>(File.ReadAllText(args[1]), EngineTransport.Json) ?? throw new InvalidDataException("Missing MP engine configuration.");
            PlatformContext.Configure(configuration.InstanceDirectory);
            using var transport = new EngineTransport(configuration);
            NativeRuntime.Transport = transport;
            transport.Accept();
            var names = fields.Select(field => field.Name).ToArray();
            var capability = transport.Call("EngineCapabilities", [names]);
            if (capability.ValueKind != JsonValueKind.Array || capability.GetArrayLength() != 0)
                throw new NotSupportedException("The MP engine still needs native adapters: " + capability.GetRawText());
            GameServer.InitializeBootstrapper();
            if (!GameServer.RunningResources.Any(resource => resource.DirectoryName == "NeptuneEvo")) throw new InvalidOperationException("Neptune did not start.");
            transport.Send(new { type = "ready", gameplay = "NeptuneEvo" });
            foreach (var message in transport.Events.GetConsumingEnumerable()) Dispatch(message);
            return 0;
        } catch (Exception error) {
            Console.Error.WriteLine($"MP Neptune stopped: {error.GetType().Name}: {error.Message}");
            return 1;
        }
    }

    static void Dispatch(JsonElement message)
    {
        var name = message.GetProperty("name").GetString();
        var args = message.GetProperty("arguments");
        if (name == "tick") { TaskMngr.Pulse(); return; }
        if (name == "remote") {
            var player = RAGE.Entities.Players.GetAt(args[0].GetUInt16());
            if (player == null) return;
            GameServer.RemoteEventHandler.Parse(player, WireNames.Hash(args[1].GetString()!), args[2].EnumerateArray().Select(NativeRuntime.Unpack).ToArray()!);
            return;
        }
        var method = typeof(EventInternalClass).GetMethod(name ?? "", BindingFlags.Public | BindingFlags.Static);
        if (method == null || !method.Name.StartsWith("On", StringComparison.Ordinal)) throw new InvalidDataException("Unknown MP callback.");
        var parameters = method.GetParameters();
        if (args.GetArrayLength() != parameters.Length) throw new InvalidDataException("Invalid MP callback argument count.");
        var values = new object?[parameters.Length];
        var buffers = new List<IntPtr>();
        try {
            for (var i = 0; i < values.Length; i++) {
                if (parameters[i].ParameterType == typeof(IntPtr)) {
                    var pointer = Marshal.StringToCoTaskMemUTF8(args[i].GetString() ?? "");
                    buffers.Add(pointer); values[i] = pointer;
                } else values[i] = args[i].Deserialize(parameters[i].ParameterType, EngineTransport.Json);
            }
            method.Invoke(null, values);
        } finally { foreach (var pointer in buffers) Marshal.FreeCoTaskMem(pointer); }
    }
}
