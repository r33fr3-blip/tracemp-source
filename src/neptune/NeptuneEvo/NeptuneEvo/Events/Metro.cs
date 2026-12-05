using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using Redage.SDK;

namespace NeptuneEvo.Events;

internal class Metro : Script
{
	private static int _moneyAttemptSeq;

	private static readonly Vector3[] ExitPositionsByClientId = new Vector3[20]
	{
		new Vector3(-1102.43f, -2730.98f, -7.41f),
		new Vector3(-1062.819f, -2697.82f, -7.41f),
		new Vector3(-878.79f, -2317.05f, -11.73f),
		new Vector3(-885.77f, -2314.26f, -7.41f),
		new Vector3(-541.01f, -1288.4f, 26.9f),
		new Vector3(-544.82f, -1286.46f, 26.9f),
		new Vector3(279f, -1207.1f, 38.89f),
		new Vector3(279.6f, -1201.62f, 38.89f),
		new Vector3(-290.45f, -331.06f, 10.06f),
		new Vector3(-298.05f, -332.06f, 10.06f),
		new Vector3(-816.3f, -134.11f, 19.95f),
		new Vector3(-812.45f, -140.36f, 19.95f),
		new Vector3(-1355.43f, -464.75f, 15.04f),
		new Vector3(-1349.18f, -461.38f, 15.04f),
		new Vector3(-502.46f, -676.59f, 11.8f),
		new Vector3(-502.76f, -669.37f, 11.8f),
		new Vector3(-217.11f, -1038.77f, 30.14f),
		new Vector3(-214.17f, -1040.12f, 30.13f),
		new Vector3(110.09f, -1718.53f, 30.11f),
		new Vector3(118.91f, -1730.56f, 30.11f)
	};

	private (string, Vector3)[] StationsData = new (string, Vector3)[10]
	{
		("LSIA Terminal", new Vector3(-1102.43, -2730.98, -7.41)),
		("LSIA Parking", new Vector3(-878.79, -2317.05, -11.73)),
		("Puerto Del Sol", new Vector3(-541.01, -1288.4, 26.9)),
		("Strawberry", new Vector3(279.0, -1207.1, 38.89)),
		("Burton", new Vector3(-290.45, -331.06, 10.06)),
		("Portola Drive", new Vector3(-816.3, -134.11, 19.95)),
		("Del Perro", new Vector3(-1355.43, -464.75, 15.04)),
		("Little Seoul", new Vector3(-502.46, -676.59, 11.8)),
		("Pillbox South", new Vector3(-217.11, -1038.77, 30.14)),
		("Davis", new Vector3(110.09, -1718.53, 30.11))
	};

	private int PriceTicket = 50;

	private const float MetroBuyMaxDistance = 15f;

	private int FindStationIndexByName(string station)
	{
		if (string.IsNullOrEmpty(station))
		{
			return -1;
		}
		for (int i = 0; i < StationsData.Length; i++)
		{
			if (StationsData[i].Item1 == station)
			{
				return i;
			}
		}
		return -1;
	}

	private int ResolveBoardingStationIndex(ExtPlayer player, int boardingStationId)
	{
		if (boardingStationId >= 0 && boardingStationId < ExitPositionsByClientId.Length)
		{
			return boardingStationId / 2;
		}
		int result = -1;
		float num = float.MaxValue;
		for (int i = 0; i < StationsData.Length; i++)
		{
			float num2 = player.Position.DistanceTo(StationsData[i].Item2);
			if (num2 < num)
			{
				num = num2;
				result = i;
			}
		}
		if (!(num <= 15f))
		{
			return -1;
		}
		return result;
	}

	[ServerEvent(Event.ResourceStart)]
	public void OnResourceStart()
	{
		if (!ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Events.Metro.OnResourceStart", () =>
		{
			OnResourceStart();
		}))
		{
			(string, Vector3)[] stationsData = StationsData;
			for (int num = 0; num < stationsData.Length; num++)
			{
				(string, Vector3) tuple = stationsData[num];
				Main.CreateBlip(new Main.BlipData(532, tuple.Item1, tuple.Item2, 47, shortRange1: true, 0.75f));
			}
		}
	}

	[CustomEvent("metro.server.buyTicket")]
	public void OnBuyTicket(ExtPlayer player, string station, int Increase, int boardingStationId = -1)
	{
		if (!InboundArgs.metro_server_buyTicketArgs.TryParse(new object[3] { station, Increase, boardingStationId }, out var dto, out var _))
		{
			return;
		}
		station = dto.A0;
		Increase = dto.A1;
		boardingStationId = dto.A2;
		if (!FunctionsAccess.IsWorking("metro"))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null)
		{
			return;
		}
		int num = FindStationIndexByName(station);
		if (num < 0)
		{
			return;
		}
		int num2 = ResolveBoardingStationIndex(player, boardingStationId);
		if (num2 < 0 || num2 >= StationsData.Length || num2 == num || player.Position.DistanceTo(StationsData[num2].Item2) > 15f)
		{
			return;
		}
		int num3 = ((num2 > num) ? (num2 - num) : (num - num2));
		if (num3 < 1)
		{
			return;
		}
		int num4 = PriceTicket * num3;
		if (num4 >= 1 && UpdateData.CanIChange(player, num4, errortext: true) == byte.MaxValue)
		{
			string metroOp = EconomyOperationKeys.ForAttempt("metro", "ticket", characterData.UUID, $"{station}:{num2}:{num}", Interlocked.Increment(ref _moneyAttemptSeq).ToString());
			int metroUuid = characterData.UUID;
			string metroStation = station;
			int metroBoarding = boardingStationId;
			int metroToIndex = num;
			int metroPrice = num4;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer live, CancellationToken ct) =>
			{
				if (await EconomyMoneyDebit.TryDebitCharacterAsync(live, metroOp, "metro", "ticket", metroPrice, "metro(" + metroStation + ")").ConfigureAwait(continueOnCapturedContext: false))
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						GameLog.Money($"player({metroUuid})", "server", metroPrice, "metro(" + metroStation + ")");
						ClientEvents.metro_server_buyTicketSuccess(live, metroStation);
						TeleportDetectMonitor.ChangeDimensionArmed(live, (uint)(live.Value + 10000));
						TeleportDetectMonitor.ResetAfterServerTeleport(live);
						SessionData sessionData = live.GetSessionData();
						if (sessionData != null)
						{
							if (metroBoarding >= 0 && metroBoarding < ExitPositionsByClientId.Length)
							{
								sessionData.MetroBoardingStationId = metroBoarding;
							}
							sessionData.MetroDestinationStationId = metroToIndex * 2;
						}
					}, "OnBuyTicket", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Metro.cs", 148).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "OnBuyTicket", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\Metro.cs", 144) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	[CustomEvent("metro.server.exit")]
	public void OnExit(ExtPlayer player, int exitStationId = -1)
	{
		if (!InboundArgs.metro_server_exitArgs.TryParse(new object[1] { exitStationId }, out var dto, out var _))
		{
			return;
		}
		exitStationId = dto.A0;
		if (!player.IsCharacterData())
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			return;
		}
		uint num = (uint)(player.Value + 10000);
		if (player.Dimension == num || sessionData.MetroBoardingStationId >= 0 || sessionData.MetroDestinationStationId >= 0)
		{
			int metroBoardingStationId = sessionData.MetroBoardingStationId;
			int metroDestinationStationId = sessionData.MetroDestinationStationId;
			bool flag = false;
			if (exitStationId >= 0 && exitStationId < ExitPositionsByClientId.Length)
			{
				int num2 = exitStationId / 2;
				int num3 = ((metroBoardingStationId >= 0) ? (metroBoardingStationId / 2) : (-1));
				int num4 = ((metroDestinationStationId >= 0) ? (metroDestinationStationId / 2) : (-1));
				flag = num2 == num3 || num2 == num4;
			}
			if (flag)
			{
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, ExitPositionsByClientId[exitStationId], 0u, instancedFullVoiceAndRadioReset: false);
			}
			else if (metroDestinationStationId >= 0 && metroDestinationStationId < ExitPositionsByClientId.Length)
			{
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, ExitPositionsByClientId[metroDestinationStationId], 0u, instancedFullVoiceAndRadioReset: false);
			}
			else if (metroBoardingStationId >= 0 && metroBoardingStationId < ExitPositionsByClientId.Length)
			{
				TeleportDetectMonitor.RelocatePlayerWithDimensionAndVoiceReset(player, ExitPositionsByClientId[metroBoardingStationId], 0u, instancedFullVoiceAndRadioReset: false);
			}
			else
			{
				TeleportDetectMonitor.ChangeDimensionArmed(player);
				TeleportDetectMonitor.ResetAfterServerTeleport(player);
			}
			sessionData.MetroBoardingStationId = -1;
			sessionData.MetroDestinationStationId = -1;
		}
	}
}
