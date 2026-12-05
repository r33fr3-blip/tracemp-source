using NeptuneEvo.Handles;
using NeptuneEvo.Organizations.CrewSystem.Enums;
using Newtonsoft.Json;

namespace NeptuneEvo.Organizations.CrewSystem.Classes;

public class CrewMember
{
	public int UUID { get; set; }

	public CrewAccess Access { get; set; }

	public string Name
	{
		get
		{
			if (Main.PlayerNames.TryGetValue(UUID, out string value))
			{
				return value;
			}
			return "Unknow_Unknow";
		}
	}

	public bool IsOnline => Player != null;

	[JsonIgnore]
	public ExtPlayer? Player => Main.GetPlayerByUUID(UUID);

	public CrewMember(int uuid, CrewAccess access)
	{
		UUID = uuid;
		Access = access;
	}

	public void UpdateVariables(ExtPlayer? player, bool isRemove = false)
	{
		if ((object)player == null)
		{
			player = Player;
		}
		player?.SetSharedData("CREW:MEMBER", isRemove ? null : JsonConvert.SerializeObject(new
		{
			Id = (player.SessionData?.CrewSession.CrewId ?? (-1)),
			Access = (int)Access
		}));
	}
}
