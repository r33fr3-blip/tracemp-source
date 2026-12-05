using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Threading;

namespace Redage.SDK;

public sealed class BufferedConsoleWriter : TextWriter
{
	private readonly struct Entry(TextWriter writer, string text, bool newLine)
	{
		public readonly TextWriter Writer = writer;

		public readonly string Text = text;

		public readonly bool NewLine = newLine;
	}

	private readonly TextWriter _inner;

	private static readonly BlockingCollection<Entry> Pending;

	private static long _dropped;

	public override Encoding Encoding => _inner.Encoding;

	static BufferedConsoleWriter()
	{
		Pending = new BlockingCollection<Entry>(1024);
		Thread thread = new Thread(Drain);
		thread.IsBackground = true;
		thread.Name = "ConsoleWriter";
		thread.Start();
	}

	public BufferedConsoleWriter(TextWriter inner)
	{
		_inner = inner ?? throw new ArgumentNullException("inner");
	}

	public override void Write(string? value)
	{
		if (value != null)
		{
			Enqueue(value, newLine: false);
		}
	}

	public override void Write(char value)
	{
		Enqueue(value.ToString(), newLine: false);
	}

	public override void Write(char[] buffer, int index, int count)
	{
		Enqueue(new string(buffer, index, count), newLine: false);
	}

	public override void WriteLine(string? value)
	{
		Enqueue(value ?? string.Empty, newLine: true);
	}

	public override void WriteLine()
	{
		Enqueue(string.Empty, newLine: true);
	}

	private void Enqueue(string value, bool newLine)
	{
		if (!Pending.TryAdd(new Entry(_inner, value, newLine)))
		{
			Interlocked.Increment(ref _dropped);
		}
	}

	private static void Drain()
	{
		foreach (Entry item in Pending.GetConsumingEnumerable())
		{
			try
			{
				if (item.NewLine)
				{
					item.Writer.WriteLine(item.Text);
				}
				else
				{
					item.Writer.Write(item.Text);
				}
				long num = Interlocked.Exchange(ref _dropped, 0L);
				if (num > 0)
				{
					item.Writer.WriteLine($"{DateTime.UtcNow:O} | Warn | ConsoleWriter | dropped={num} console queue overflow");
				}
			}
			catch (IOException)
			{
			}
			catch (ObjectDisposedException)
			{
			}
			catch (InvalidOperationException)
			{
			}
			catch (Exception)
			{
			}
		}
	}
}
