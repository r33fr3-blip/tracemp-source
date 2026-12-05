using System;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using NeoSmart.Hashing;
using NeoSmart.Hashing.XXHash;

[assembly: InternalsVisibleTo("MP.Neptune.Host")]

namespace MP.Legacy;

public static class PlatformContext
{
    private static string root;
    public static string ServerRoot => root ?? throw new InvalidOperationException("The MP engine has not configured Neptune's isolated server directory.");
    public static void Configure(string directory)
    {
        var resolved = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        if (root != null && !string.Equals(root, resolved, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Neptune is already attached to another instance.");
        root = resolved + Path.DirectorySeparatorChar;
    }
}

public static class WireNames
{
    private static readonly ConcurrentDictionary<ulong, string> names = new();
    public static byte[] Utf8(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        var hash = HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0UL, bytes);
        if (!names.TryAdd(hash, value) && names[hash] != value) throw new InvalidOperationException("Neptune wire name collision.");
        return bytes;
    }
    public static string Resolve(ulong hash) => names.TryGetValue(hash, out var name) ? name : throw new InvalidOperationException("Unregistered Neptune wire name.");
    public static ulong Hash(string value)
    {
        var bytes = Utf8(value);
        return HashCore<XXHash64Core, XXHash64StreamingCore, ulong>.Hash(0UL, bytes);
    }
}
