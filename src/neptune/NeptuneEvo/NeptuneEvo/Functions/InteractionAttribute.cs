using System;

namespace NeptuneEvo.Functions;

[AttributeUsage(AttributeTargets.Method)]
public class InteractionAttribute : Attribute
{
	private readonly string name;

	public string Name => name;

	public InteractionAttribute(ColShapeEnums name, bool In = false, bool Out = false)
	{
		if (In)
		{
			this.name = "In_" + name;
		}
		else if (Out)
		{
			this.name = "Out_" + name;
		}
		else
		{
			this.name = name.ToString();
		}
	}
}
