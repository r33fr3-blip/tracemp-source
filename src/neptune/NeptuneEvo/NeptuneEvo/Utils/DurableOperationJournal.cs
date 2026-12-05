using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace NeptuneEvo.Utils;

public sealed class DurableOperationJournal
{
	private readonly string _directory;

	private readonly int _capacity;

	private readonly SemaphoreSlim _writer = new SemaphoreSlim(1, 1);

	private int _pending;

	private int _quarantined;

	private bool _initialized;

	private int _pendingOffset;

	public int PendingCount => Volatile.Read(in _pending);

	public int QuarantinedCount => Volatile.Read(in _quarantined);

	public bool IsInitialized => Volatile.Read(in _initialized);

	public DurableOperationJournal(string directory, int capacity = 8192)
	{
		if (capacity < 1)
		{
			throw new ArgumentOutOfRangeException("capacity");
		}
		_directory = Path.GetFullPath(directory);
		_capacity = capacity;
	}

	public async Task<JournalOperation?> ReadAsync(string operationId, CancellationToken cancellationToken = default(CancellationToken))
	{
		string path = PathFor(operationId);
		await _writer.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			Initialize();
			if (!File.Exists(path))
			{
				return null;
			}
			JournalOperation journalOperation = JsonConvert.DeserializeObject<JournalOperation>(await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(continueOnCapturedContext: false));
			if (journalOperation == null || journalOperation.OperationId != operationId || journalOperation.PayloadJson == null)
			{
				throw new InvalidOperationException("Invalid journal record");
			}
			return journalOperation;
		}
		finally
		{
			_writer.Release();
		}
	}

	private string PathFor(string id)
	{
		if (!Guid.TryParseExact(id, "N", out var _))
		{
			throw new ArgumentException("Journal operation ID must be a GUID", "id");
		}
		return Path.Combine(_directory, id + ".json");
	}

	private void Initialize()
	{
		if (!_initialized)
		{
			Directory.CreateDirectory(_directory);
			_pending = Directory.EnumerateFiles(_directory, "*.json").Count();
			string path = Path.Combine(_directory, "quarantine");
			_quarantined = (Directory.Exists(path) ? Directory.EnumerateFiles(path).Count() : 0);
			_initialized = true;
		}
	}

	public async Task PutAsync(string operationId, string payloadJson, CancellationToken cancellationToken = default(CancellationToken))
	{
		string path = PathFor(operationId);
		if (payloadJson == null)
		{
			throw new ArgumentNullException("payloadJson");
		}
		if (Encoding.UTF8.GetByteCount(payloadJson) > 524288)
		{
			throw new ArgumentException("Journal payload exceeds 512KiB", "payloadJson");
		}
		await _writer.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		string temporary = null;
		try
		{
			Initialize();
			if (File.Exists(path))
			{
				JournalOperation journalOperation = JsonConvert.DeserializeObject<JournalOperation>(await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(continueOnCapturedContext: false));
				if (journalOperation == null || journalOperation.OperationId != operationId || journalOperation.PayloadJson != payloadJson)
				{
					throw new InvalidOperationException("Journal operation ID was reused for different data");
				}
				return;
			}
			if (_pending >= _capacity)
			{
				throw new InvalidOperationException("Durable journal is full");
			}
			JournalOperation value = new JournalOperation
			{
				OperationId = operationId,
				PayloadJson = payloadJson,
				SavedAtUtc = DateTime.UtcNow
			};
			byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(value));
			temporary = path + ".tmp-" + Guid.NewGuid().ToString("N");
			using (FileStream file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough | FileOptions.Asynchronous))
			{
				await file.WriteAsync(bytes, 0, bytes.Length, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				await file.FlushAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				file.Flush(flushToDisk: true);
			}
			cancellationToken.ThrowIfCancellationRequested();
			File.Move(temporary, path);
			temporary = null;
			Interlocked.Increment(ref _pending);
		}
		finally
		{
			try
			{
				if (temporary != null)
				{
					File.Delete(temporary);
				}
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
			{
			}
			finally
			{
				_writer.Release();
			}
		}
	}

	public async Task<List<JournalOperation>> ReadPendingAsync(int max = 256, CancellationToken cancellationToken = default(CancellationToken), bool rotate = false)
	{
		if (max < 1)
		{
			throw new ArgumentOutOfRangeException("max");
		}
		await _writer.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			Initialize();
			List<JournalOperation> result = new List<JournalOperation>();
			string[] files = Directory.EnumerateFiles(_directory, "*.json").OrderBy(File.GetCreationTimeUtc).ThenBy((string result3) => result3, StringComparer.Ordinal)
				.ToArray();
			int start = ((rotate && files.Length != 0) ? (_pendingOffset % files.Length) : 0);
			for (int index = 0; index < files.Length && (!rotate || index < max); index++)
			{
				cancellationToken.ThrowIfCancellationRequested();
				string path = files[(start + index) % files.Length];
				if (rotate && index == 0)
				{
					_pendingOffset = (start + 1) % files.Length;
				}
				JournalOperation journalOperation;
				Guid result2;
				try
				{
					journalOperation = JsonConvert.DeserializeObject<JournalOperation>(await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(continueOnCapturedContext: false));
					if (journalOperation == null || !Guid.TryParseExact(journalOperation.OperationId, "N", out result2) || Path.GetFileName(path) != journalOperation.OperationId + ".json" || journalOperation.PayloadJson == null)
					{
						throw new InvalidDataException("Invalid journal record");
					}
				}
				catch (Exception ex) when (ex is JsonException || ex is InvalidDataException)
				{
					string text = Path.Combine(_directory, "quarantine");
					Directory.CreateDirectory(text);
					string? fileName = Path.GetFileName(path);
					result2 = Guid.NewGuid();
					File.Move(path, Path.Combine(text, fileName + "." + result2.ToString("N")));
					Interlocked.Decrement(ref _pending);
					Interlocked.Increment(ref _quarantined);
					continue;
				}
				result.Add(journalOperation);
				if (result.Count >= max)
				{
					break;
				}
			}
			return result;
		}
		finally
		{
			_writer.Release();
		}
	}

	public async Task AcknowledgeAsync(string operationId, CancellationToken cancellationToken = default(CancellationToken))
	{
		string path = PathFor(operationId);
		await _writer.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			Initialize();
			if (File.Exists(path))
			{
				File.Delete(path);
				Interlocked.Decrement(ref _pending);
			}
		}
		finally
		{
			_writer.Release();
		}
	}

	public async Task QuarantineAsync(string operationId, CancellationToken cancellationToken = default(CancellationToken))
	{
		string path = PathFor(operationId);
		await _writer.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			Initialize();
			if (File.Exists(path))
			{
				string text = Path.Combine(_directory, "quarantine");
				Directory.CreateDirectory(text);
				File.Move(path, Path.Combine(text, operationId + ".json." + Guid.NewGuid().ToString("N")));
				Interlocked.Decrement(ref _pending);
				Interlocked.Increment(ref _quarantined);
			}
		}
		finally
		{
			_writer.Release();
		}
	}

	public async Task<List<JournalOperation>> ReadQuarantinedAsync(CancellationToken ct = default(CancellationToken))
	{
		await _writer.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			Initialize();
			List<JournalOperation> result = new List<JournalOperation>();
			string path = Path.Combine(_directory, "quarantine");
			if (!Directory.Exists(path))
			{
				return result;
			}
			foreach (string item in Directory.EnumerateFiles(path, "*.json.*"))
			{
				ct.ThrowIfCancellationRequested();
				try
				{
					JournalOperation journalOperation = JsonConvert.DeserializeObject<JournalOperation>(await File.ReadAllTextAsync(item, ct).ConfigureAwait(continueOnCapturedContext: false));
					if (journalOperation != null && Guid.TryParseExact(journalOperation.OperationId, "N", out var _))
					{
						result.Add(journalOperation);
					}
				}
				catch (JsonException)
				{
				}
			}
			return result;
		}
		finally
		{
			_writer.Release();
		}
	}

	public async Task ArchiveReviewedAsync(string operationId, CancellationToken ct = default(CancellationToken))
	{
		string pendingPath = PathFor(operationId);
		await _writer.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			Initialize();
			string text = Path.Combine(_directory, "reviewed");
			Directory.CreateDirectory(text);
			if (File.Exists(pendingPath))
			{
				File.Move(pendingPath, Path.Combine(text, operationId + ".json." + Guid.NewGuid().ToString("N")));
				Interlocked.Decrement(ref _pending);
			}
			string path = Path.Combine(_directory, "quarantine");
			if (!Directory.Exists(path))
			{
				return;
			}
			foreach (string item in Directory.EnumerateFiles(path, operationId + ".json.*"))
			{
				File.Move(item, Path.Combine(text, Path.GetFileName(item)));
				Interlocked.Decrement(ref _quarantined);
			}
		}
		finally
		{
			_writer.Release();
		}
	}
}
