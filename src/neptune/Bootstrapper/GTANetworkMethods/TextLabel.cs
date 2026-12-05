using System.Runtime.InteropServices;
using System.Threading;
using Bootstrapper;
using GTANetworkAPI;
using RAGE;

namespace GTANetworkMethods;

public class TextLabel : Clean, ITextLabel
{
	public GTANetworkAPI.TextLabel CreateTextLabel(string text, Vector3 pos, float range, float size, int font, Color color, bool entitySeethrough = false, uint dimension = uint.MaxValue)
	{
		if (Thread.CurrentThread.ManagedThreadId != NAPI.MainThreadId)
		{
			API.NotThreadSafeFunc("CreateTextLabel");
			return null;
		}
		ushort id = Rage.CreateTextLabel(text, pos.X, pos.Y, pos.Z, font, color.ToInt32(), range, entitySeethrough, dimension);
		return Entities.TextLabels.GetAt(id);
	}

	public void SetTextLabelText(NetHandle label, string newText)
	{
		Rage.SetTextLabelText(label.Value, newText);
	}

	public string GetTextLabelText(NetHandle label)
	{
		return Marshal.PtrToStringUTF8(Rage.GetTextLabelText(label.Value));
	}

	public void SetTextLabelRange(NetHandle label, float newRange)
	{
		Rage.SetTextLabelRange(label.Value, newRange);
	}

	public float GetTextLabelRange(NetHandle label)
	{
		return Rage.GetTextLabelRange(label.Value);
	}

	public void SetTextLabelColor(NetHandle label, int red, int green, int blue, int alpha)
	{
		Rage.SetTextLabelColor(label.Value, (alpha << 24) + (blue << 16) + (green << 8) + red);
	}

	public Color GetTextLabelColor(NetHandle label)
	{
		return new Color(Rage.GetTextLabelColor(label.Value));
	}

	public void SetTextLabelSeethrough(NetHandle label, bool seethrough)
	{
		Rage.SetTextLabelSeethrough(label.Value, seethrough);
	}

	public bool GetTextLabelSeethrough(NetHandle label)
	{
		return Rage.GetTextLabelSeethrough(label.Value);
	}
}
