using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace Redage.SDK;

public sealed class ClientPublicationReceipt : IDisposable
{
	private static readonly ConcurrentDictionary<string, ClientPublicationReceipt> Pending = new ConcurrentDictionary<string, ClientPublicationReceipt>();

	private static readonly object Admission = new object();

	private readonly TaskCompletionSource<bool> completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

	private readonly int playerId;

	private readonly long generation;

	public string Token { get; } = Guid.NewGuid().ToString("N");

	public Task<bool> Completion => completion.Task;

	private ClientPublicationReceipt(int playerId, long generation)
	{
		this.playerId = playerId;
		this.generation = generation;
	}

	public static ClientPublicationReceipt? TryCreate(int playerId, long generation)
	{
		lock (Admission)
		{
			if (Pending.Count >= 2048)
			{
				return null;
			}
			ClientPublicationReceipt clientPublicationReceipt = new ClientPublicationReceipt(playerId, generation);
			return Pending.TryAdd(clientPublicationReceipt.Token, clientPublicationReceipt) ? clientPublicationReceipt : null;
		}
	}

	public static bool Acknowledge(string token, int playerId, long generation)
	{
		if (token == null || token.Length != 32 || !Pending.TryGetValue(token, out ClientPublicationReceipt value) || value.playerId != playerId || value.generation != generation)
		{
			return false;
		}
		return value.completion.TrySetResult(result: true);
	}

	public void Dispose()
	{
		Pending.TryRemove(Token, out ClientPublicationReceipt _);
		completion.TrySetResult(result: false);
	}
}
