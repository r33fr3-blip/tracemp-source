using System;
using System.Linq;
using System.Threading;
using Database;
using GTANetworkAPI;
using LinqToDB;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Rating;

public class Repository : Script
{
	private static readonly nLog Log = new nLog("Rating.Repository");

	[CustomEvent("server.rating.getTop")]
	public void GetTop(ExtPlayer player)
	{
		if (!(player == null) && player.IsCharacterData())
		{
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				string jsonTopBP = "[]";
				try
				{
					await using ServerBD db = ServerDb.OpenMain();
					sbyte seasonId = NeptuneEvo.BattlePass.Repository.GetCurrentSeasonId();
					jsonTopBP = JsonConvert.SerializeObject(await LinqToDBAsyncCompatibility.ToListAsync((from bp in db.Battlepass
						join c in db.Characters on bp.UserId equals c.Uuid
						where bp.SeasonId == seasonId
						orderby bp.Lvl descending, bp.Exp descending
						select new { c.Firstname, c.Lastname, bp.Lvl, bp.TasksCompleted }).Take(100)));
				}
				catch (Exception arg)
				{
					Log.Write($"GetTop Exception: {arg}");
				}
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
					{
						ClientEvents.client_rating_receiveTop(player2, "[]", jsonTopBP);
					}
				}, "GetTop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Rating\\Repository.cs", 48);
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "GetTop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Rating\\Repository.cs", 28) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}
}
