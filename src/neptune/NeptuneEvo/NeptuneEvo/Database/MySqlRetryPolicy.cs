using System;
using LinqToDB.Data.RetryPolicy;
using Redage.SDK;

namespace NeptuneEvo.Database;

internal sealed class MySqlRetryPolicy : RetryPolicyBase
{
	private const int DefaultMaxRetryCount = 3;

	private static readonly TimeSpan DefaultMaxRetryDelay = TimeSpan.FromSeconds(2.0);

	private const double DefaultRandomFactor = 1.1;

	private const double DefaultExponentialBase = 2.0;

	private static readonly TimeSpan DefaultCoefficient = TimeSpan.FromMilliseconds(200.0);

	public MySqlRetryPolicy()
		: base(3, DefaultMaxRetryDelay, 1.1, 2.0, DefaultCoefficient)
	{
	}

	protected override bool ShouldRetryOn(Exception exception)
	{
		return MySqlTransient.ShouldRetry(exception);
	}
}
