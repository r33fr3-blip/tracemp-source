using GTANetworkAPI;

namespace GTANetworkMethods;

public interface ITextLabel
{
	GTANetworkAPI.TextLabel CreateTextLabel(string text, Vector3 pos, float range, float size, int font, Color color, bool entitySeethrough = false, uint dimension = uint.MaxValue);

	Color GetTextLabelColor(NetHandle label);

	float GetTextLabelRange(NetHandle label);

	bool GetTextLabelSeethrough(NetHandle label);

	string GetTextLabelText(NetHandle label);

	void SetTextLabelColor(NetHandle label, int red, int green, int blue, int alpha);

	void SetTextLabelRange(NetHandle label, float newRange);

	void SetTextLabelSeethrough(NetHandle label, bool seethrough);

	void SetTextLabelText(NetHandle label, string newText);
}
