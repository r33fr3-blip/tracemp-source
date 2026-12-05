using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Redage.SDK;

public sealed class BoundedPayloadAssembler : IDisposable
{
	private sealed class Frame
	{
		public string Key = "";

		public int Owner;

		public int Received;

		public int Chars;

		public long Created;

		public string?[] Parts = Array.Empty<string>();

		public LinkedListNode<Frame>? ExpiryNode;
	}

	private readonly object gate = new object();

	private readonly Dictionary<string, Frame> frames = new Dictionary<string, Frame>(StringComparer.Ordinal);

	private readonly Dictionary<int, HashSet<Frame>> owners = new Dictionary<int, HashSet<Frame>>();

	private readonly Dictionary<int, int> ownerChars = new Dictionary<int, int>();

	private readonly LinkedList<Frame> expiry = new LinkedList<Frame>();

	private readonly Func<long> clock;

	private readonly Timer timer;

	private long chars;

	private bool disposed;

	public const int MaxFrames = 1024;

	public const int MaxOwnerFrames = 8;

	public const int MaxParts = 256;

	public const int MaxPartChars = 4000;

	public const int MaxOwnerChars = 1048576;

	public const int MaxChars = 16777216;

	public const int TtlMs = 30000;

	public int Count
	{
		get
		{
			lock (gate)
			{
				return frames.Count;
			}
		}
	}

	public long PendingChars
	{
		get
		{
			lock (gate)
			{
				return chars;
			}
		}
	}

	public bool IsDisposed
	{
		get
		{
			lock (gate)
			{
				return disposed;
			}
		}
	}

	public BoundedPayloadAssembler(Func<long>? clock = null)
	{
		this.clock = clock ?? ((Func<long>)(() => Environment.TickCount64));
		timer = new Timer((object? _) =>
		{
			Expire();
		}, null, 1000, 1000);
	}

	public bool TryAdd(int owner, string key, int index, int total, string part, out string? complete)
	{
		complete = null;
		if (string.IsNullOrEmpty(key) || total < 1 || total > 256 || index < 0 || index >= total || part == null || part.Length > 4000)
		{
			return false;
		}
		lock (gate)
		{
			if (disposed)
			{
				return false;
			}
			long num = clock();
			frames.TryGetValue(key, out Frame value);
			if (value != null && num - value.Created >= 30000)
			{
				RemoveLocked(value);
				ExpireLocked(num, 64);
				return false;
			}
			ExpireLocked(num, 64);
			if (value == null)
			{
				owners.TryGetValue(owner, out HashSet<Frame> value2);
				if (frames.Count >= 1024 || (value2?.Count ?? 0) >= 8)
				{
					return false;
				}
				value = new Frame
				{
					Key = key,
					Owner = owner,
					Created = num,
					Parts = new string[total]
				};
				frames.Add(key, value);
				value.ExpiryNode = expiry.AddLast(value);
				if (value2 == null)
				{
					value2 = (owners[owner] = new HashSet<Frame>());
				}
				value2.Add(value);
			}
			if (value.Owner != owner || value.Parts.Length != total)
			{
				RemoveLocked(value);
				return false;
			}
			if (value.Parts[index] != null)
			{
				if (string.Equals(value.Parts[index], part, StringComparison.Ordinal))
				{
					return true;
				}
				RemoveLocked(value);
				return false;
			}
			ownerChars.TryGetValue(owner, out var value3);
			if (chars + part.Length > 16777216 || value3 + part.Length > 1048576)
			{
				RemoveLocked(value);
				return false;
			}
			value.Parts[index] = part;
			value.Received++;
			value.Chars += part.Length;
			chars += part.Length;
			ownerChars[owner] = value3 + part.Length;
			if (value.Received == total)
			{
				complete = string.Concat(value.Parts);
				RemoveLocked(value);
			}
			return true;
		}
	}

	public void ClearOwner(int owner)
	{
		lock (gate)
		{
			if (owners.TryGetValue(owner, out HashSet<Frame> value))
			{
				Frame[] array = value.ToArray();
				foreach (Frame frame in array)
				{
					RemoveLocked(frame);
				}
			}
		}
	}

	public void Expire()
	{
		lock (gate)
		{
			if (!disposed)
			{
				ExpireLocked(clock(), 256);
			}
		}
	}

	private void ExpireLocked(long now, int maximum)
	{
		for (int i = 0; i < maximum; i++)
		{
			if (expiry.First == null)
			{
				break;
			}
			Frame value = expiry.First.Value;
			if (now - value.Created >= 30000)
			{
				RemoveLocked(value);
				continue;
			}
			break;
		}
	}

	private void RemoveLocked(Frame frame)
	{
		frames.Remove(frame.Key);
		if (frame.ExpiryNode != null)
		{
			expiry.Remove(frame.ExpiryNode);
		}
		if (owners.TryGetValue(frame.Owner, out HashSet<Frame> value))
		{
			value.Remove(frame);
			if (value.Count == 0)
			{
				owners.Remove(frame.Owner);
			}
		}
		chars -= frame.Chars;
		if (ownerChars.TryGetValue(frame.Owner, out var value2))
		{
			value2 -= frame.Chars;
			if (value2 == 0)
			{
				ownerChars.Remove(frame.Owner);
			}
			else
			{
				ownerChars[frame.Owner] = value2;
			}
		}
	}

	public void Dispose()
	{
		lock (gate)
		{
			if (disposed)
			{
				return;
			}
			disposed = true;
			frames.Clear();
			owners.Clear();
			ownerChars.Clear();
			expiry.Clear();
			chars = 0L;
		}
		timer.Dispose();
	}
}
