namespace NeptuneEvo.Identity;

public class IdentitySettings
{
	public bool Enabled = true;

	public string BaseUrl = "https://api.trace-rp.com/id";

	public string ServerSecret = "";

	public int TimeoutMs = 8000;

	public bool FailClosed = true;

	public int AuthTimeoutMs = 8000;

	public int ReadTimeoutMs = 5000;

	public int CacheSnapshotSeconds = 60;

	public int CacheLoginSeconds = 600;

	public int BreakerFailureThreshold = 5;

	public int BreakerOpenSeconds = 15;
}
