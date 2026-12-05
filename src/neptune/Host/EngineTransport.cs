using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MP.Neptune;

internal sealed record EngineConfiguration(int Port, string Secret, string InstanceDirectory);

internal sealed class EngineTransport : IDisposable
{
    internal const int MaximumFrameBytes = 1024 * 1024;
    readonly TcpListener listener;
    readonly CancellationTokenSource cancellation = new();
    readonly ConcurrentDictionary<long, TaskCompletionSource<JsonElement>> pending = new();
    readonly object writeLock = new();
    readonly EngineConfiguration configuration;
    TcpClient? client;
    NetworkStream? stream;
    long sequence;
    public BlockingCollection<JsonElement> Events { get; } = new(4096);
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) {
        NumberHandling = JsonNumberHandling.AllowReadingFromString, IncludeFields = true,
        Converters = { new UlongConverter(), new LongConverter() }
    };

    public EngineTransport(EngineConfiguration config)
    {
        if (config.Port < 1024 || config.Port > 65535 || !System.Text.RegularExpressions.Regex.IsMatch(config.Secret, "^[a-fA-F0-9]{64}$"))
            throw new InvalidDataException("Invalid private engine configuration.");
        configuration = config;
        listener = new TcpListener(IPAddress.Loopback, config.Port);
        listener.Start(1);
    }

    public void Accept()
    {
        client = listener.AcceptTcpClient();
        client.NoDelay = true;
        stream = client.GetStream();
        stream.ReadTimeout = 10000;
        var hello = ReadFrame(stream, cancellation.Token).GetAwaiter().GetResult();
        if (!hello.TryGetProperty("type", out var kind) || kind.GetString() != "hello" ||
            !hello.TryGetProperty("secret", out var secret) || secret.ValueKind != JsonValueKind.String ||
            !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(secret.GetString()!), Encoding.ASCII.GetBytes(configuration.Secret)))
            throw new UnauthorizedAccessException("The MP engine handshake was rejected.");
        Send(new { type = "hello", version = 1 });
        _ = Task.Run(ReadLoop);
    }

    async Task ReadLoop()
    {
        try {
            while (!cancellation.IsCancellationRequested) {
                var message = await ReadFrame(stream!, cancellation.Token);
                var type = message.GetProperty("type").GetString();
                if (type == "result" && message.TryGetProperty("id", out var id) && pending.TryRemove(id.ValueKind == JsonValueKind.Number ? id.GetInt64() : long.Parse(id.GetString()!, System.Globalization.CultureInfo.InvariantCulture), out var completion)) {
                    if (message.TryGetProperty("error", out var error)) completion.TrySetException(new InvalidOperationException("MP engine operation failed: " + error.GetString()));
                    else completion.TrySetResult(message.GetProperty("result").Clone());
                } else if (type == "event") {
                    if (!Events.TryAdd(message.Clone())) throw new IOException("MP callback queue overflow.");
                } else if (type != "result") throw new InvalidDataException("Unexpected MP engine frame.");
            }
        } catch (Exception error) {
            foreach (var pair in pending) if (pending.TryRemove(pair.Key, out var completion)) completion.TrySetException(error);
            Events.CompleteAdding();
        }
    }

    public JsonElement Call(string operation, object?[] arguments)
    {
        if (stream == null) throw new IOException("The MP engine is disconnected.");
        var id = Interlocked.Increment(ref sequence);
        var completion = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!pending.TryAdd(id, completion)) throw new IOException("Duplicate MP request identifier.");
        try {
            Send(new { type = "call", id, operation, arguments });
            return completion.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellation.Token).GetAwaiter().GetResult();
        } finally { pending.TryRemove(id, out _); }
    }

    public void Send(object message)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(message, Json);
        if (bytes.Length > MaximumFrameBytes) throw new InvalidDataException("MP engine frame is too large.");
        lock (writeLock) {
            var output = stream ?? throw new IOException("The MP engine is disconnected.");
            Span<byte> header = stackalloc byte[4];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(header, bytes.Length);
            output.Write(header); output.Write(bytes);
        }
    }

    static async Task<JsonElement> ReadFrame(Stream input, CancellationToken token)
    {
        var header = new byte[4];
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(30));
        await input.ReadExactlyAsync(header, deadline.Token);
        var length = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length < 2 || length > MaximumFrameBytes) throw new InvalidDataException("Invalid MP engine frame length.");
        var bytes = new byte[length];
        await input.ReadExactlyAsync(bytes, deadline.Token);
        using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 48 });
        return document.RootElement.Clone();
    }

    public void Dispose()
    {
        cancellation.Cancel(); client?.Dispose(); listener.Stop();
        foreach (var pair in pending) pair.Value.TrySetCanceled();
        pending.Clear();
    }

    sealed class UlongConverter : JsonConverter<ulong>
    {
        public override ulong Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => reader.TokenType == JsonTokenType.String ? ulong.Parse(reader.GetString()!, System.Globalization.CultureInfo.InvariantCulture) : reader.GetUInt64();
        public override void Write(Utf8JsonWriter writer, ulong value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
    sealed class LongConverter : JsonConverter<long>
    {
        public override long Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => reader.TokenType == JsonTokenType.String ? long.Parse(reader.GetString()!, System.Globalization.CultureInfo.InvariantCulture) : reader.GetInt64();
        public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
