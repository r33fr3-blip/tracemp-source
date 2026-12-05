using System;
using System.Globalization;
using System.Text;
using GTANetworkAPI;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;

namespace NeptuneEvo.Anticheat;

public static class TacContext
{
	public static string Truncate(string value, int max)
	{
		if (string.IsNullOrEmpty(value))
		{
			return "";
		}
		if (value.Length <= max)
		{
			return value;
		}
		return value.Substring(0, max);
	}

	public static string RuleTag(string actionRule)
	{
		if (string.IsNullOrEmpty(actionRule))
		{
			return "base";
		}
		if (actionRule.StartsWith("escalate", StringComparison.OrdinalIgnoreCase))
		{
			return "escalate";
		}
		if (string.Equals(actionRule, "crossSource", StringComparison.OrdinalIgnoreCase))
		{
			return "crossSource";
		}
		if (actionRule.StartsWith("pending", StringComparison.OrdinalIgnoreCase))
		{
			return "pending";
		}
		if (actionRule.StartsWith("base", StringComparison.OrdinalIgnoreCase))
		{
			return "base";
		}
		return Truncate(actionRule, 24);
	}

	public static string BuildServerCtx(ExtPlayer player, TacRuleDecision decision)
	{
		int value = 0;
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		string value2 = "-";
		int value3 = 0;
		int value4 = 0;
		string value5 = "";
		try
		{
			if (player != null && player.Exists)
			{
				try
				{
					value = (int)player.Dimension;
				}
				catch
				{
					value = 0;
				}
				try
				{
					Vector3 position = player.Position;
					num = position.X;
					num2 = position.Y;
					num3 = position.Z;
				}
				catch
				{
				}
				try
				{
					value3 = player.Health;
				}
				catch
				{
					value3 = 0;
				}
				try
				{
					value4 = player.Armor;
				}
				catch
				{
					value4 = 0;
				}
				try
				{
					if (player.IsInVehicle && player.Vehicle != null)
					{
						value2 = player.Vehicle.Model.ToString(CultureInfo.InvariantCulture);
					}
				}
				catch
				{
					value2 = "?";
				}
				try
				{
					string text = player.GetSessionData()?.RealSocialClub;
					if (!string.IsNullOrEmpty(text) && !string.Equals(text, "NONE", StringComparison.OrdinalIgnoreCase))
					{
						value5 = Truncate(text, 24);
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		int value6 = decision?.StrikeCount ?? 0;
		string value7 = RuleTag(decision?.ActionRule ?? "");
		StringBuilder stringBuilder = new StringBuilder(160);
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		stringBuilder.Append("dim=").Append(value);
		stringBuilder.Append(" pos=").Append(num.ToString("0.0", invariantCulture)).Append(',')
			.Append(num2.ToString("0.0", invariantCulture))
			.Append(',')
			.Append(num3.ToString("0.0", invariantCulture));
		stringBuilder.Append(" veh=").Append(value2);
		stringBuilder.Append(" hp=").Append(value3);
		stringBuilder.Append(" arm=").Append(value4);
		stringBuilder.Append(" strike=").Append(value6);
		stringBuilder.Append(" rule=").Append(value7);
		if (!string.IsNullOrEmpty(value5))
		{
			stringBuilder.Append(" sc=").Append(value5);
		}
		return stringBuilder.ToString();
	}
}
