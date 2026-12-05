using System;

namespace NeptuneEvo.Fractions.Cctv;

public sealed class CctvSectorData
{
	public uint Id { get; set; }

	public string? Name { get; set; }

	public int FractionId { get; set; }

	public CctvSectorState State { get; set; }

	public CctvSlotPoints? Points { get; set; }

	public bool Enabled { get; set; }

	public DateTime? SetupEndsAt { get; set; }

	public DateTime? InstallStartedAt { get; set; }

	public int? InstalledByUuid { get; set; }

	public string? InstalledByName { get; set; }

	public DateTime? BrokenAt { get; set; }

	public CctvVec3? Dome => Points?.Dome;

	public CctvVec3? Sabotage => Points?.Sabotage;

	public CctvViewPoint? View => Points?.View;

	public string? CamTitle
	{
		get
		{
			if (string.IsNullOrWhiteSpace(View?.Title))
			{
				return Name;
			}
			return View.Title;
		}
	}

	public float CamFov
	{
		get
		{
			if (View == null || !(View.Fov > 0f))
			{
				return 50f;
			}
			return View.Fov;
		}
	}

	public bool HasCamera
	{
		get
		{
			if (State == CctvSectorState.Active)
			{
				return CctvPointsJsonHelper.HasView(View);
			}
			return false;
		}
	}

	public bool IsOperational
	{
		get
		{
			if (State == CctvSectorState.Active)
			{
				return HasCamera;
			}
			return false;
		}
	}
}
