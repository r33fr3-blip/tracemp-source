using GTANetworkAPI;

namespace NeptuneEvo.Houses;

internal static class PersonalGarageLayouts
{
	internal static bool IsRetiredInteriorPosition(int type, Vector3 position)
	{
		if (type >= 1 && type <= 2 && position.X > 165f && position.X < 215f && position.Y > -1070f && position.Y < -1035f && position.Z > -108f && position.Z < -90f)
		{
			return true;
		}
		if (type >= 3 && type <= 4 && position.X > 228f && position.X < 270f && position.Y > -1065f && position.Y < -1025f && position.Z > -110f && position.Z < -95f)
		{
			return true;
		}
		if (type == 5 && position.X > 460f && position.X < 510f && position.Y > 735f && position.Y < 800f && position.Z > 175f && position.Z < 195f)
		{
			return true;
		}
		if (type == 7 && position.X > -1090f && position.X < -1030f && position.Y > -145f && position.Y < -85f && position.Z > -65f && position.Z < -48f)
		{
			return true;
		}
		if (type == 9 && position.X > -110f && position.X < -50f && position.Y > -850f && position.Y < -800f && position.Z > 210f)
		{
			return position.Z < 245f;
		}
		return false;
	}
}
