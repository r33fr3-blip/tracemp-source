namespace GTANetworkAPI;

public class TextLabel : Entity
{
	public string Text
	{
		get
		{
			return NAPI.TextLabel.GetTextLabelText(this);
		}
		set
		{
			NAPI.TextLabel.SetTextLabelText(this, value);
		}
	}

	public Color Color
	{
		get
		{
			return NAPI.TextLabel.GetTextLabelColor(this);
		}
		set
		{
			NAPI.TextLabel.SetTextLabelColor(this, value.Red, value.Green, value.Blue, value.Alpha);
		}
	}

	public bool Seethrough
	{
		get
		{
			return NAPI.TextLabel.GetTextLabelSeethrough(this);
		}
		set
		{
			NAPI.TextLabel.SetTextLabelSeethrough(this, value);
		}
	}

	public float Range
	{
		get
		{
			return NAPI.TextLabel.GetTextLabelRange(this);
		}
		set
		{
			NAPI.TextLabel.SetTextLabelRange(this, value);
		}
	}

	public TextLabel(NetHandle handle)
		: base(handle)
	{
	}
}
