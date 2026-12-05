using System;
using System.Diagnostics.CodeAnalysis;
using Database;
using Newtonsoft.Json;

namespace NeptuneEvo.Fractions.Cctv;

public static class CctvPointsJsonHelper
{
	public static CctvSlotPoints Parse(string? json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return new CctvSlotPoints();
		}
		try
		{
			return JsonConvert.DeserializeObject<CctvSlotPoints>(json) ?? new CctvSlotPoints();
		}
		catch
		{
			return new CctvSlotPoints();
		}
	}

	public static string Serialize(CctvSlotPoints points)
	{
		return JsonConvert.SerializeObject(points ?? new CctvSlotPoints());
	}

	public static CctvSlotPoints FromRow(CctvSectors row)
	{
		return Parse(row?.PointsJson);
	}

	public static CctvSlotPoints FromFlatRow(CctvSectors row)
	{
		return FromRow(row);
	}

	public static void ApplyToRow(CctvSectors row, CctvSlotPoints points)
	{
		if (row != null)
		{
			row.PointsJson = Serialize(points);
		}
	}

	public static void ApplyToFlatColumns(CctvSectors row, CctvSlotPoints points)
	{
		ApplyToRow(row, points);
	}

	public static bool IsSlotComplete(CctvSlotPoints points)
	{
		if (points == null)
		{
			return false;
		}
		if (HasVec3(points.Dome) && HasVec3(points.Sabotage))
		{
			return HasView(points.View);
		}
		return false;
	}

	public static bool HasVec3([NotNullWhen(true)] CctvVec3? v)
	{
		if (v != null)
		{
			if (!(Math.Abs(v.X) > 0.01f) && !(Math.Abs(v.Y) > 0.01f))
			{
				return Math.Abs(v.Z) > 0.01f;
			}
			return true;
		}
		return false;
	}

	public static bool HasView([NotNullWhen(true)] CctvViewPoint? v)
	{
		if (v != null && v.Fov > 0f)
		{
			if (!(Math.Abs(v.X) > 0.01f) && !(Math.Abs(v.Y) > 0.01f))
			{
				return Math.Abs(v.Z) > 0.01f;
			}
			return true;
		}
		return false;
	}

	public static CctvSlotPoints Merge(CctvSlotPoints existing, string part, float px, float py, float pz, float rx, float ry, float rz, float fov, string title)
	{
		if (existing == null)
		{
			existing = new CctvSlotPoints();
		}
		string text = (part ?? "").Trim().ToLowerInvariant();
		if (text == null || text.Length != 0)
		{
			switch (text)
			{
			case "dome":
				break;
			case "sabotage":
				existing.Sabotage = new CctvVec3
				{
					X = px,
					Y = py,
					Z = pz
				};
				goto IL_0122;
			case "view":
			case "cam":
				existing.View = new CctvViewPoint
				{
					X = px,
					Y = py,
					Z = pz,
					Rx = rx,
					Ry = ry,
					Rz = rz,
					Fov = ((fov > 0f) ? fov : 50f),
					Title = ((!string.IsNullOrWhiteSpace(title)) ? title : existing.View?.Title)
				};
				goto IL_0122;
			default:
				goto IL_0122;
			}
		}
		existing.Dome = new CctvVec3
		{
			X = px,
			Y = py,
			Z = pz
		};
		goto IL_0122;
		IL_0122:
		return existing;
	}
}
