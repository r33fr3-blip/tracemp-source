using NeptuneEvo.Character.Save;

namespace NeptuneEvo.Core;

public sealed class PayDayProgressSnapshot
{
	public CharacterSaveSnapshot? Character;

	public string Key = "";

	public int Uuid;

	public long Hour;
}
