using GTANetworkAPI;

namespace NeptuneEvo.Fractions;

public class CustomLabel
{
	public TextLabel Label { get; private set; }

	public CustomLabel(TextLabel label)
	{
		Label = label;
	}

	public void Delete()
	{
		NAPI.Entity.DeleteEntity(Label.Handle);
	}
}
