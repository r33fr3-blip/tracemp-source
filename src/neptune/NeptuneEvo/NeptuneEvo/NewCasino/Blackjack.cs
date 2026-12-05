using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.NewCasino;

internal class Blackjack : Script
{
	public class BJTableData
	{
		public string? Timer { get; set; }

		public byte State { get; set; }

		public byte setState { get; set; }

		public byte AdditionalState { get; set; }

		public int Value { get; set; }

		public int SlotIDReceive { get; set; }

		public ExtPlayer? DealerFocus { get; set; }

		public List<ExtPlayer> DealerFocused { get; set; } = new List<ExtPlayer>();

		public List<ExtPlayer> CardsGiven { get; set; } = new List<ExtPlayer>();

		public bool StateInWork { get; set; }

		public string CardInHand { get; set; } = "";

		public string CardSplitInHand { get; set; } = "";

		public int Count { get; set; }

		public int CountSplit { get; set; }

		public byte Time { get; set; } = 15;
	}

	private static long _roundSeq;

	private static readonly byte Tables = 8;

	private static readonly nLog Log = new nLog("NewCasino.Blackjack");

	private static readonly RandomNumberGenerator _secureRandom = RandomNumberGenerator.Create();

	public static List<BJTableData> BlackjackData = new List<BJTableData>();

	public static bool BlackJackWorking = true;

	public static List<string> DefaultDeck = new List<string>();

	public static Dictionary<int, List<string>> PlayerHand = new Dictionary<int, List<string>>();

	public static Dictionary<int, BlackjackDealerInfo> DealerData = new Dictionary<int, BlackjackDealerInfo>();

	public static Dictionary<int, BlackjackPlayerInfo> PlayerData = new Dictionary<int, BlackjackPlayerInfo>();

	private static Dictionary<int, DateTime> LastBetTime = new Dictionary<int, DateTime>();

	private static long MinBet = 500000L;

	private static long MaxBet = 500000000000L;

	private static long MaxWin = 1000000000000L;

	private static int GetPlayerUuid(ExtPlayer player)
	{
		return (player?.GetCharacterData()?.UUID).GetValueOrDefault();
	}

	public static void ClearForPlayer(ExtPlayer player)
	{
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			ClearForUuid(playerUuid);
		}
	}

	public static void ClearForUuid(int uuid)
	{
		if (uuid > 0)
		{
			DictionaryExtensions.TryRemove(PlayerData, uuid, out var _);
			DictionaryExtensions.TryRemove(LastBetTime, uuid, out var _);
		}
	}

	private static bool TryGetBlackjackPlayerData(ExtPlayer player, out BlackjackPlayerInfo data)
	{
		data = null;
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			return PlayerData.TryGetValue(playerUuid, out data);
		}
		return false;
	}

	private static bool HasBlackjackPlayerData(ExtPlayer player)
	{
		int playerUuid = GetPlayerUuid(player);
		if (playerUuid > 0)
		{
			return PlayerData.ContainsKey(playerUuid);
		}
		return false;
	}

	private static DurableWorkOptions CasinoOwnerOpts(int uuid)
	{
		return new DurableWorkOptions
		{
			OwnerUuid = uuid,
			MaxLoginAttempts = ((uuid > 0) ? 10 : 0)
		};
	}

	private static void ReleaseHoldFireAndForget(Guid holdId, ExtPlayer? player = null)
	{
		if (!(holdId == Guid.Empty))
		{
			int uuid = ((player != null) ? GetPlayerUuid(player) : 0);
			DurableWorkRegistry.Enqueue($"blackjack:release:{holdId:N}", (CancellationToken ct) => BetEscrow.ReleaseAsync(holdId), CasinoOwnerOpts(uuid));
		}
	}

	private static void BurnHoldsFireAndForget(int ownerUuid, params Guid[] holds)
	{
		if (holds == null)
		{
			return;
		}
		DurableWorkOptions options = CasinoOwnerOpts(ownerUuid);
		foreach (Guid holdId in holds.Where((Guid h) => h != Guid.Empty))
		{
			DurableWorkRegistry.Enqueue($"blackjack:burn:{holdId:N}", (CancellationToken ct) => BetEscrow.BurnAsync(holdId), options);
		}
	}

	private static void FinishBjSettle(int index, Vector3 position, ExtPlayer? player, int uuid, long roundId, long rate, long wincount, int slotId, bool burned)
	{
		lock (SharedSyncLocks.GetBlackjackTableLock(index))
		{
			if (BlackjackData.Count <= index)
			{
				return;
			}
			BJTableData bJTableData = BlackjackData[index];
			try
			{
				if (wincount > 0)
				{
					if (burned)
					{
						CreditBjPayout(uuid, index, roundId, rate, wincount, "payout");
					}
					else
					{
						Log.Write($"BJ payout skipped burn failed table={index} round={roundId} uuid={uuid} win={wincount}", nLog.Type.Warn);
					}
				}
				if (((wincount > 0) & burned) && Main.SafeEntityExists(player))
				{
					ClientEvents.client_blackjack_betWin(player, wincount);
					if (wincount >= 100000000)
					{
						NeptuneEvo.BattlePass.Repository.UpdateReward(player, 189);
					}
				}
				bJTableData.SlotIDReceive = slotId;
				PlayDealerAnim(index, position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"retrieve_cards_player_0{bJTableData.SlotIDReceive}");
				bJTableData.AdditionalState = 1;
			}
			finally
			{
				bJTableData.StateInWork = false;
			}
		}
	}

	private static void CreditBjPayout(int uuid, long tableIndex, long roundId, long rate, long amount, string opType)
	{
		if (amount > 0 && uuid > 0)
		{
			string opKey = $"bj:{opType}:{tableIndex}:{roundId}:{uuid}:r{rate}:a{amount}";
			DurableWorkRegistry.Enqueue(opKey, (CancellationToken ct) => EconomyGrants.CreditCharacterAsync(opKey, "blackjack", opType, uuid, amount, "bj_" + opType), CasinoOwnerOpts(uuid));
		}
	}

	private static void BeginExtraHold(ExtPlayer player, BlackjackPlayerInfo bInfo, long amount, string resumeMove)
	{
		if (!bInfo.ExtraHoldPending && amount > 0)
		{
			bInfo.ExtraHoldPending = true;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer playerRef, CancellationToken ct) =>
			{
				Guid holdId = Guid.Empty;
				try
				{
					(bool, Guid) tuple = await BetEscrow.TryHoldAsync(playerRef, amount).ConfigureAwait(continueOnCapturedContext: false);
					bool ok = tuple.Item1;
					Guid item = tuple.Item2;
					holdId = item;
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (!TryGetBlackjackPlayerData(playerRef, out BlackjackPlayerInfo data))
						{
							if (ok && holdId != Guid.Empty)
							{
								ReleaseHoldFireAndForget(holdId, playerRef);
							}
						}
						else
						{
							data.ExtraHoldPending = false;
							if (ok && !(holdId == Guid.Empty))
							{
								data.ExtraHoldId = holdId;
								data.Move = resumeMove;
							}
						}
					}, "BeginExtraHold", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 187).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"BJ ExtraHold: {arg}");
					if (holdId != Guid.Empty)
					{
						ReleaseHoldFireAndForget(holdId, playerRef);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						if (TryGetBlackjackPlayerData(playerRef, out BlackjackPlayerInfo data))
						{
							data.ExtraHoldPending = false;
						}
					}, "BeginExtraHold", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 207).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BeginExtraHold", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 180) != TaskQueueAdmitResult.Accepted)
			{
				bInfo.ExtraHoldPending = false;
			}
		}
	}

	public static void Init()
	{
		try
		{
			for (byte b = 0; b != Tables; b++)
			{
				BlackjackData.Add(new BJTableData());
				DealerData[b] = new BlackjackDealerInfo();
			}
			string[] array = new string[13]
			{
				"02", "03", "04", "05", "06", "07", "08", "09", "10", "jack",
				"queen", "king", "ace"
			};
			string[] array2 = new string[4] { "spd", "hrt", "dia", "club" };
			List<string> list = new List<string>();
			string[] array3 = array;
			foreach (string text in array3)
			{
				string[] array4 = array2;
				foreach (string text2 in array4)
				{
					list.Add(text2 + "_" + text);
				}
			}
			DefaultDeck = list;
		}
		catch (Exception ex)
		{
			Log.Write("StartWork Exception: " + ex.ToString());
		}
	}

	public static void GetDeck(int index)
	{
		lock (SharedSyncLocks.GetBlackjackTableLock(index))
		{
			try
			{
				if (!DealerData.ContainsKey(index))
				{
					return;
				}
				if (DefaultDeck.Count == 0)
				{
					string[] array = new string[13]
					{
						"02", "03", "04", "05", "06", "07", "08", "09", "10", "jack",
						"queen", "king", "ace"
					};
					string[] array2 = new string[4] { "spd", "hrt", "dia", "club" };
					List<string> list = new List<string>();
					string[] array3 = array;
					foreach (string text in array3)
					{
						string[] array4 = array2;
						foreach (string text2 in array4)
						{
							list.Add(text2 + "_" + text);
						}
					}
					DefaultDeck = list;
				}
				DealerData[index].Cards = Shuffle(new List<string>(DefaultDeck));
			}
			catch (Exception ex)
			{
				Log.Write("GetDeck Exception: " + ex.ToString());
			}
		}
	}

	private static int GetSecureRandomInt(int minValue, int maxValue)
	{
		if (minValue >= maxValue)
		{
			throw new ArgumentOutOfRangeException("maxValue", "maxValue must be greater than minValue.");
		}
		long num = (long)maxValue - (long)minValue;
		byte[] array = new byte[4];
		uint num2;
		long num3;
		long num4;
		do
		{
			_secureRandom.GetBytes(array);
			num2 = BitConverter.ToUInt32(array, 0);
			num3 = 4294967296L;
			num4 = num3 % num;
		}
		while (num2 >= num3 - num4);
		return (int)(minValue + num2 % num);
	}

	public static List<T> Shuffle<T>(List<T> list)
	{
		try
		{
			int num = list.Count;
			while (num > 1)
			{
				num--;
				int secureRandomInt = GetSecureRandomInt(0, num + 1);
				T value = list[secureRandomInt];
				list[secureRandomInt] = list[num];
				list[num] = value;
			}
			return list;
		}
		catch (Exception ex)
		{
			Log.Write("Shuffle Exception: " + ex.ToString());
			return list;
		}
	}

	private static bool ShouldRigResult(long totalBets)
	{
		double num = 0.12;
		if (totalBets > 100000000000L)
		{
			num = 0.35;
		}
		else if (totalBets > 10000000000L)
		{
			num = 0.28;
		}
		else if (totalBets > 1000000000)
		{
			num = 0.22;
		}
		byte[] array = new byte[8];
		_secureRandom.GetBytes(array);
		return (double)BitConverter.ToUInt64(array, 0) / 1.8446744073709552E+19 < num;
	}

	private static bool ShouldRigPlayerHand(long playerBet)
	{
		if (playerBet <= 250000000000L)
		{
			return false;
		}
		byte[] array = new byte[8];
		_secureRandom.GetBytes(array);
		return (double)BitConverter.ToUInt64(array, 0) / 1.8446744073709552E+19 < 0.38;
	}

	private static void RigPlayerHand(int index, List<string> deck, int cardsNeeded = 1)
	{
		try
		{
			if (!DealerData.ContainsKey(index))
			{
				return;
			}
			List<string> list = new List<string>();
			List<string> list2 = new List<string>();
			foreach (string item3 in deck)
			{
				int num = CardValue(item3);
				if (num >= 2 && num <= 6)
				{
					list.Add(item3);
				}
				else if (num >= 7 && num <= 9)
				{
					list2.Add(item3);
				}
			}
			if (list.Count == 0)
			{
				return;
			}
			List<string> list3 = new List<string>();
			for (int i = 0; i < cardsNeeded && i < 2; i++)
			{
				if (list.Count > 0)
				{
					int secureRandomInt = GetSecureRandomInt(0, list.Count);
					string item = list[secureRandomInt];
					list.RemoveAt(secureRandomInt);
					list3.Add(item);
					deck.Remove(item);
				}
				else if (list2.Count > 0)
				{
					int secureRandomInt2 = GetSecureRandomInt(0, list2.Count);
					string item2 = list2[secureRandomInt2];
					list2.RemoveAt(secureRandomInt2);
					list3.Add(item2);
					deck.Remove(item2);
				}
			}
			for (int num2 = list3.Count - 1; num2 >= 0; num2--)
			{
				deck.Insert(0, list3[num2]);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RigPlayerHand Exception: " + ex.ToString());
		}
	}

	private static void RigDealerHand(int index, List<string> deck)
	{
		try
		{
			if (!DealerData.ContainsKey(index))
			{
				return;
			}
			List<string> list = new List<string>();
			List<string> list2 = new List<string>();
			foreach (string item3 in deck)
			{
				if (item3.Contains("ace"))
				{
					list.Add(item3);
				}
				else if (item3.Contains("10") || item3.Contains("jack") || item3.Contains("queen") || item3.Contains("king"))
				{
					list2.Add(item3);
				}
			}
			if (list.Count != 0 && list2.Count != 0)
			{
				int secureRandomInt = GetSecureRandomInt(0, list.Count);
				int secureRandomInt2 = GetSecureRandomInt(0, list2.Count);
				string item = list[secureRandomInt];
				string item2 = list2[secureRandomInt2];
				deck.Remove(item);
				deck.Remove(item2);
				deck.Insert(0, item2);
				deck.Insert(0, item);
			}
		}
		catch (Exception ex)
		{
			Log.Write("RigDealerHand Exception: " + ex.ToString());
		}
	}

	private static string? takeCard(int index)
	{
		try
		{
			if (!DealerData.ContainsKey(index))
			{
				return null;
			}
			List<string> cards = DealerData[index].Cards;
			string result = cards[0];
			cards.RemoveAt(0);
			DealerData[index].Cards = cards;
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("takeCard Exception: " + ex.ToString());
			return null;
		}
	}

	private static int CardValue(string card)
	{
		try
		{
			int result = 10;
			for (int i = 2; i <= 11; i++)
			{
				if (card.IndexOf($"{i}") != -1)
				{
					result = i;
					break;
				}
			}
			if (card.IndexOf("ace") != -1)
			{
				result = 11;
			}
			return result;
		}
		catch (Exception ex)
		{
			Log.Write("CardValue Exception: " + ex.ToString());
			return 10;
		}
	}

	private static bool CanSplit(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData() || !HasBlackjackPlayerData(player))
			{
				return false;
			}
			if (!TryGetBlackjackPlayerData(player, out BlackjackPlayerInfo data))
			{
				return false;
			}
			if (data.Hand.Count != 2)
			{
				return false;
			}
			if (data.SplitHand.Count > 0)
			{
				return false;
			}
			int num = CardValue(data.Hand[0]);
			int num2 = CardValue(data.Hand[1]);
			if (num == 11 && num2 == 11)
			{
				return true;
			}
			if (num == num2)
			{
				return true;
			}
			return false;
		}
		catch (Exception ex)
		{
			Log.Write("CanSplit Exception: " + ex.ToString());
			return false;
		}
	}

	private static int handValue(List<string> List)
	{
		try
		{
			int num = 0;
			int num2 = 0;
			foreach (string item in List)
			{
				num += CardValue(item);
			}
			foreach (string item2 in List)
			{
				if (item2.IndexOf("ace") != -1)
				{
					num2++;
				}
			}
			if (num > 21)
			{
				for (int i = 0; i < num2; i++)
				{
					num -= 10;
				}
			}
			return num;
		}
		catch (Exception ex)
		{
			Log.Write("handValue Exception: " + ex.ToString());
			return 0;
		}
	}

	private static int AddDealerHand(int index, string card)
	{
		try
		{
			if (!DealerData.ContainsKey(index))
			{
				return 0;
			}
			DealerData[index].Hand.Add(card);
			return DealerData[index].Hand.Count;
		}
		catch (Exception ex)
		{
			Log.Write("AddDealerHand Exception: " + ex.ToString());
			return 0;
		}
	}

	private static int DealerHandValue(int index)
	{
		try
		{
			if (!DealerData.ContainsKey(index))
			{
				return 0;
			}
			return handValue(DealerData[index].Hand);
		}
		catch (Exception ex)
		{
			Log.Write("DealerHandValue Exception: " + ex.ToString());
			return 0;
		}
	}

	private static int AddPlayerHand(ExtPlayer player, string card)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return 0;
			}
			if (!HasBlackjackPlayerData(player))
			{
				return 0;
			}
			if (TryGetBlackjackPlayerData(player, out BlackjackPlayerInfo data))
			{
				data.Hand.Add(card);
			}
			BlackjackPlayerInfo data2;
			return TryGetBlackjackPlayerData(player, out data2) ? data2.Hand.Count : 0;
		}
		catch (Exception ex)
		{
			Log.Write("AddPlayerHand Exception: " + ex.ToString());
			return 0;
		}
	}

	private static int AddPlayerSplitHand(ExtPlayer player, string card)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return 0;
			}
			if (!HasBlackjackPlayerData(player))
			{
				return 0;
			}
			if (TryGetBlackjackPlayerData(player, out BlackjackPlayerInfo data))
			{
				data.SplitHand.Add(card);
			}
			BlackjackPlayerInfo data2;
			return TryGetBlackjackPlayerData(player, out data2) ? data2.SplitHand.Count : 0;
		}
		catch (Exception ex)
		{
			Log.Write("AddPlayerSplitHand Exception: " + ex.ToString());
			return 0;
		}
	}

	private static int PlayerHandValue(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return 0;
			}
			if (!HasBlackjackPlayerData(player))
			{
				return 0;
			}
			BlackjackPlayerInfo data;
			return TryGetBlackjackPlayerData(player, out data) ? handValue(data.Hand) : 0;
		}
		catch (Exception ex)
		{
			Log.Write("PlayerHandValue Exception: " + ex.ToString());
			return 0;
		}
	}

	private static int PlayerSplitHandValue(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return 0;
			}
			if (!HasBlackjackPlayerData(player))
			{
				return 0;
			}
			BlackjackPlayerInfo data;
			return TryGetBlackjackPlayerData(player, out data) ? handValue(data.SplitHand) : 0;
		}
		catch (Exception ex)
		{
			Log.Write("PlayerSplitHandValue Exception: " + ex.ToString());
			return 0;
		}
	}

	private static void ClearStaleBlackjackSeat(ExtPlayer player)
	{
		if (HasBlackjackPlayerData(player))
		{
			return;
		}
		for (int i = 0; i < Tables; i++)
		{
			if (!DealerData.TryGetValue(i, out BlackjackDealerInfo value))
			{
				continue;
			}
			lock (SharedSyncLocks.GetBlackjackTableLock(i))
			{
				if (!value.Players.Contains(player))
				{
					continue;
				}
				value.Players.Remove(player);
				List<int> list = new List<int>();
				foreach (ExtPlayer player2 in value.Players)
				{
					if (TryGetBlackjackPlayerData(player2, out BlackjackPlayerInfo data) && data.Index == i && !list.Contains(data.SlotId))
					{
						list.Add(data.SlotId);
					}
				}
				value.Chairs = list;
			}
		}
	}

	[CustomEvent("server.blackjack.character_occupy_place")]
	public static void BlackjackOpen(ExtPlayer player, int Index, int SlotId, float PosX, float PosY, float PosZ, float Rotation)
	{
		if (!InboundArgs.server_blackjack_character_occupy_placeArgs.TryParse(new object[6] { Index, SlotId, PosX, PosY, PosZ, Rotation }, out var dto, out var _))
		{
			return;
		}
		Index = dto.A0;
		SlotId = dto.A1;
		PosX = dto.A2;
		PosY = dto.A3;
		PosZ = dto.A4;
		Rotation = dto.A5;
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			if (!FunctionsAccess.IsWorking("blackjack"))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
			}
			else
			{
				if (!characterData.IsAlive || sessionData.CuffedData.Cuffed)
				{
					return;
				}
				ClearStaleBlackjackSeat(player);
				if (sessionData.IsCasinoGame == "BlackJack" && !HasBlackjackPlayerData(player))
				{
					sessionData.IsCasinoGame = null;
				}
				Vector3 vector = new Vector3(PosX, PosY, PosZ);
				if (player.Position.DistanceTo(vector) > 4.5f)
				{
					return;
				}
				if (!characterData.InCasino)
				{
					characterData.InCasino = true;
				}
				int value;
				lock (SharedSyncLocks.GetBlackjackTableLock(Index))
				{
					if (!EconomyInputValidation.IsValidIndex(Index, Tables) || SlotId < 1 || SlotId > 4 || !DealerData.ContainsKey(Index) || DealerData[Index].Players.Contains(player) || HasBlackjackPlayerData(player))
					{
						return;
					}
					if (characterData.Money < 500)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.Table500Bucks), 3000);
						return;
					}
					if (DealerData[Index].Chairs.Contains(SlotId))
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PlaceOwned), 3000);
						return;
					}
					DealerData[Index].Chairs.Add(SlotId);
					DealerData[Index].Players.Add(player);
					value = ((!DealerData[Index].GameRunning) ? 1 : 0);
					if (HasBlackjackPlayerData(player))
					{
						DictionaryExtensions.TryRemove(PlayerData, GetPlayerUuid(player), out var _);
					}
					DictionaryExtensions.TryRemove(LastBetTime, GetPlayerUuid(player), out var _);
					PlayerData.TryAdd(GetPlayerUuid(player), new BlackjackPlayerInfo(Index, SlotId));
				}
				sessionData.IsCasinoGame = "BlackJack";
				TeleportDetectMonitor.SetEntityPositionWithReset(player, vector);
				player.Rotation = new Vector3(0f, 0f, Rotation);
				ClientEvents.setClientRotationInRange(vector, 250f, player.Value, Rotation);
				Trigger.PlayAnimation(player, "anim_casino_b@amb@casino@games@shared@player@", "sit_enter_left", 3);
				ClientEvents.client_blackjack_character_occupy_place(player, Index, SlotId, value, 0);
				int timerPlayerId = player.Value;
				int timerGeneration = sessionData.SessionGeneration;
				Timers.StartOnce(4000, () =>
				{
					if (Trigger.TryGetPlayerGeneration(timerPlayerId, timerGeneration, out ExtPlayer player2) && player2.IsCharacterData() && TryGetBlackjackPlayerData(player2, out BlackjackPlayerInfo data) && data.Index == Index && data.SlotId == SlotId)
					{
						Trigger.PlayAnimation(player2, "anim_casino_b@amb@casino@games@shared@player@", "idle_a", 3);
						ClientEvents.client_blackjack_PlayDealerSpeech(player2, Index, "MINIGAME_DEALER_GREET");
					}
				}, isnapitask: true, "BlackjackOpen", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 731);
			}
		}
		catch (Exception ex)
		{
			Log.Write("BlackjackOpen Exception: " + ex.ToString());
		}
	}

	private static void PlayDealerAnim(int Index, Vector3 Position, string animDict, string anim)
	{
		try
		{
			BroadcastCasinoInRange(Position, 250f, (ExtPlayer player) =>
			{
				Trigger.ClientEvent(player, "client.blackjack.PlayDealerAnim", Index, animDict, anim);
			});
		}
		catch (Exception ex)
		{
			Log.Write("PlayDealerAnim Exception: " + ex.ToString());
		}
	}

	private static void PlayDealerSpeech(int Index, Vector3 Position, string speech)
	{
		try
		{
			BroadcastCasinoInRange(Position, 250f, (ExtPlayer player) =>
			{
				ClientEvents.client_blackjack_PlayDealerSpeech(player, Index, speech);
			});
		}
		catch (Exception ex)
		{
			Log.Write("PlayDealerSpeech Exception: " + ex.ToString());
		}
	}

	private static void BroadcastCasinoInRange(Vector3 position, float range, Action<ExtPlayer> send)
	{
		Trigger.SetMainTask(() =>
		{
			try
			{
				foreach (Player allPlayer in NAPI.Pools.GetAllPlayers())
				{
					if (!(allPlayer == null) && allPlayer.Exists && !(allPlayer.Position.DistanceTo(position) > range))
					{
						ExtPlayer extPlayer = ExtPlayer.FromPlayer(allPlayer);
						if (!(extPlayer == null))
						{
							CharacterData characterData = extPlayer.GetCharacterData();
							if (characterData != null && characterData.InCasino)
							{
								send(extPlayer);
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("BroadcastCasinoInRange Exception: " + ex.ToString());
			}
		}, "BroadcastCasinoInRange", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 774);
	}

	[CustomEvent("server.blackjack.setBet")]
	public static void SetBet(ExtPlayer player, long money)
	{
		if (!InboundArgs.server_blackjack_setBetArgs.TryParse(new object[1] { money }, out var dto, out var _))
		{
			CasinoUi.UnlockBlackjackBet(player);
			return;
		}
		money = dto.A0;
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				CasinoUi.UnlockBlackjackBet(player);
				return;
			}
			if (NeptuneEvo.AdminDuty.Repository.TryNotifyRestricted(player))
			{
				CasinoUi.UnlockBlackjackBet(player);
				return;
			}
			if (!TryGetBlackjackPlayerData(player, out BlackjackPlayerInfo data))
			{
				CasinoUi.UnlockBlackjackBet(player);
				return;
			}
			if (money < MinBet || money > MaxBet)
			{
				CasinoUi.UnlockBlackjackBet(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoneyForIt, Wallet.Format(MaxBet)), 3000);
				return;
			}
			if (UpdateData.CanIChange(player, money, errortext: true) != byte.MaxValue)
			{
				CasinoUi.UnlockBlackjackBet(player);
				return;
			}
			if (!BlackJackWorking)
			{
				CasinoUi.UnlockBlackjackBet(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.FunctionOffByAdmins), 3000);
				return;
			}
			lock (SharedSyncLocks.GetBlackjackTableLock(data.Index))
			{
				if (!HasBlackjackPlayerData(player))
				{
					CasinoUi.UnlockBlackjackBet(player);
					return;
				}
				if (!TryGetBlackjackPlayerData(player, out BlackjackPlayerInfo data2))
				{
					return;
				}
				if (LastBetTime.TryGetValue(GetPlayerUuid(player), out var value) && DateTime.Now - value < TimeSpan.FromSeconds(2.0))
				{
					CasinoUi.UnlockBlackjackBet(player);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Подождите 2 секунды перед следующей ставкой", 2000);
					return;
				}
				if (DealerData[data2.Index].GameRunning && data2.Join)
				{
					CasinoUi.UnlockBlackjackBet(player);
					Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantBetByGame), 5000);
					return;
				}
			}
			LastBetTime[GetPlayerUuid(player)] = DateTime.Now;
			long actualBet = (long)((double)money * 0.93);
			int uuidRef = characterData.UUID;
			int tableIndex = data.Index;
			if (Trigger.SetPlayerDefaultTask(player, async (ExtPlayer playerRef, CancellationToken ct) =>
			{
				Guid holdId = Guid.Empty;
				try
				{
					(bool, Guid) tuple = await BetEscrow.TryHoldAsync(playerRef, actualBet).ConfigureAwait(continueOnCapturedContext: false);
					bool item = tuple.Item1;
					Guid item2 = tuple.Item2;
					holdId = item2;
					if (!item)
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							CasinoUi.UnlockBlackjackBet(playerRef);
							Notify.Send(playerRef, NotifyType.Error, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.NoMoney), 3000);
						}, "SetBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 878).ConfigureAwait(continueOnCapturedContext: false);
						return;
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						try
						{
							lock (SharedSyncLocks.GetBlackjackTableLock(tableIndex))
							{
								if (!TryGetBlackjackPlayerData(playerRef, out BlackjackPlayerInfo bInfo))
								{
									Guid holdId2 = holdId;
									holdId = Guid.Empty;
									ReleaseHoldFireAndForget(holdId2, playerRef);
									CasinoUi.UnlockBlackjackBet(playerRef);
								}
								else if (DealerData[bInfo.Index].GameRunning)
								{
									Guid holdId3 = holdId;
									holdId = Guid.Empty;
									ReleaseHoldFireAndForget(holdId3, playerRef);
									CasinoUi.UnlockBlackjackBet(playerRef);
									Notify.Send(playerRef, NotifyType.Warning, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CantBetByGame), 5000);
								}
								else
								{
									if (bInfo.Join && !DealerData[bInfo.Index].GameRunning)
									{
										if (bInfo.HoldId != Guid.Empty)
										{
											ReleaseHoldFireAndForget(bInfo.HoldId, playerRef);
										}
										if (bInfo.ExtraHoldId != Guid.Empty)
										{
											ReleaseHoldFireAndForget(bInfo.ExtraHoldId, playerRef);
										}
										bInfo.Join = false;
										bInfo.Rate = 0L;
										bInfo.InitialRate = 0L;
										bInfo.Doubled = false;
										bInfo.HoldId = Guid.Empty;
										bInfo.ExtraHoldId = Guid.Empty;
										bInfo.ExtraHoldPending = false;
									}
									Notify.Send(playerRef, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.BetSuc), 1000);
									GameLog.CasinoBJLog(-actualBet);
									GameLog.Money($"player({uuidRef})", "system", actualBet, "BJBet");
									NeptuneEvo.BattlePass.Repository.UpdateReward(playerRef, 55);
									if (actualBet >= 150000000)
									{
										NeptuneEvo.BattlePass.Repository.UpdateReward(playerRef, 148);
									}
									bInfo.Join = true;
									bInfo.Rate = actualBet;
									bInfo.InitialRate = actualBet;
									bInfo.Settled = false;
									bInfo.HoldId = holdId;
									holdId = Guid.Empty;
									ClientEvents.client_blackjack_PlaceBetChipInRange(playerRef.Position, 250f, bInfo.Index, bInfo.SlotId, actualBet, false, false);
									Trigger.PlayAnimation(playerRef, "anim_casino_b@amb@casino@games@blackjack@player", "place_bet_small", 3);
									int betAnimPlayerId = playerRef.Value;
									int betAnimGeneration = playerRef.GetSessionData()?.SessionGeneration ?? 0;
									Timers.StartOnce(1000, () =>
									{
										if (Trigger.TryGetPlayerGeneration(betAnimPlayerId, betAnimGeneration, out ExtPlayer player2) && player2.IsCharacterData())
										{
											Trigger.PlayAnimation(player2, "anim_casino_b@amb@casino@games@shared@player@", "idle_var_01", 3);
										}
									}, isnapitask: true, "SetBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 941);
									if (BlackjackData[bInfo.Index].Timer == null)
									{
										BlackjackData[bInfo.Index] = new BJTableData();
										Vector3 mypos = playerRef.Position;
										BlackjackData[bInfo.Index].Timer = Timers.Start(1000, () =>
										{
											BlackJackGame(bInfo.Index, mypos);
										}, isnapitask: true, "SetBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 951);
									}
								}
							}
						}
						finally
						{
							CasinoUi.UnlockBlackjackBet(playerRef);
						}
					}, "SetBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 886).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception arg)
				{
					Log.Write($"SetBet hold: {arg}");
					if (holdId != Guid.Empty)
					{
						ReleaseHoldFireAndForget(holdId, playerRef);
					}
					await Trigger.RunOnMainThreadAsync(() =>
					{
						CasinoUi.UnlockBlackjackBet(playerRef);
					}, "SetBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 968).ConfigureAwait(continueOnCapturedContext: false);
				}
			}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "SetBet", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 869) != TaskQueueAdmitResult.Accepted)
			{
				DictionaryExtensions.TryRemove(LastBetTime, uuidRef, out var _);
				CasinoUi.UnlockBlackjackBet(player);
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
		catch (Exception ex)
		{
			CasinoUi.UnlockBlackjackBet(player);
			Log.Write("SetBet Exception: " + ex.ToString());
		}
	}

	[ServerEvent(Event.PlayerDeath)]
	public void OnPlayerDeath(ExtPlayer player, ExtPlayer killer, uint reason)
	{
		try
		{
			if (player.IsCharacterData())
			{
				BlackjackLeave(player, type: false);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnPlayerDeath Exception: " + ex.ToString());
		}
	}

	public static void Disconnect(ExtPlayer player, DisconnectionType type)
	{
		try
		{
			if (player.IsCharacterData())
			{
				BlackjackLeave(player, type: true);
			}
		}
		catch (Exception ex)
		{
			Log.Write("Disconnect Exception: " + ex.ToString());
		}
	}

	private static void BlackJackGame(int Index, Vector3 Position)
	{
		lock (SharedSyncLocks.GetBlackjackTableLock(Index))
		{
			try
			{
				if (BlackjackData.Count <= Index)
				{
					return;
				}
				BJTableData bJTableData = BlackjackData[Index];
				if (bJTableData.StateInWork)
				{
					return;
				}
				switch (bJTableData.State)
				{
				case 0:
					bJTableData.StateInWork = true;
					if (--bJTableData.Time > 0)
					{
						foreach (ExtPlayer player in DealerData[Index].Players)
						{
							if (player.IsCharacterData() && TryGetBlackjackPlayerData(player, out BlackjackPlayerInfo data16) && data16.Join)
							{
								ClientEvents.client_blackjack_SyncTimer(player, bJTableData.Time);
								if (bJTableData.Time == 1)
								{
									ClientEvents.client_blackjack_ExitBtn(player, 0);
									ClientEvents.client_blackjack_RetrieveCards(player, Index, 0);
								}
							}
						}
					}
					else if (bJTableData.Time == 0)
					{
						DealerData[Index].GamePlayers = new List<ExtPlayer>();
						foreach (ExtPlayer player2 in DealerData[Index].Players)
						{
							if (player2.IsCharacterData() && HasBlackjackPlayerData(player2))
							{
								ClientEvents.client_blackjack_betWin(player2, 0.0);
								ClientEvents.client_blackjack_SyncTimer(player2, 0);
								if (TryGetBlackjackPlayerData(player2, out BlackjackPlayerInfo data17) && data17.Join && !DealerData[Index].GamePlayers.Contains(player2))
								{
									DealerData[Index].GamePlayers.Add(player2);
								}
							}
						}
						if (DealerData[Index].GamePlayers.Count == 0)
						{
							DealerData[Index].Hand = new List<string>();
							DealerData[Index].Cards = new List<string>();
							DealerData[Index].GameRunning = false;
							BlackjackData[Index].DealerFocus = null;
							string timer2 = BlackjackData[Index].Timer;
							if (timer2 != null)
							{
								Timers.Stop(timer2);
								BlackjackData[Index].Timer = null;
							}
							bJTableData.StateInWork = false;
							break;
						}
						bJTableData.AdditionalState = 0;
						bJTableData.State = 1;
						bJTableData.Time = 0;
						DealerData[Index].GameRunning = true;
						long roundId = Interlocked.Increment(ref _roundSeq);
						foreach (ExtPlayer gamePlayer in DealerData[Index].GamePlayers)
						{
							if (TryGetBlackjackPlayerData(gamePlayer, out BlackjackPlayerInfo data18))
							{
								data18.RoundId = roundId;
							}
						}
					}
					bJTableData.StateInWork = false;
					break;
				case 1:
					bJTableData.StateInWork = true;
					if (bJTableData.Time > 0)
					{
						bJTableData.Time--;
					}
					else if (bJTableData.Time == 0)
					{
						if (bJTableData.AdditionalState == 0)
						{
							GetDeck(Index);
							bJTableData.CardInHand = takeCard(Index) ?? "";
							bJTableData.Count = AddDealerHand(Index, bJTableData.CardInHand);
							ClientEvents.client_blackjack_GiveCardInRange(Position, 250f, Index, 0, bJTableData.Count - 1, bJTableData.CardInHand, bJTableData.Count == 1);
							PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", "deal_card_self");
							bJTableData.Time = 1;
							bJTableData.AdditionalState = 1;
						}
						else
						{
							bool flag = false;
							foreach (ExtPlayer gamePlayer2 in DealerData[Index].GamePlayers)
							{
								if (!gamePlayer2.IsCharacterData() || !HasBlackjackPlayerData(gamePlayer2) || bJTableData.CardsGiven.Contains(gamePlayer2))
								{
									continue;
								}
								flag = true;
								bJTableData.CardsGiven.Add(gamePlayer2);
								if (!TryGetBlackjackPlayerData(gamePlayer2, out BlackjackPlayerInfo data3))
								{
									return;
								}
								if (ShouldRigPlayerHand(data3.Rate))
								{
									RigPlayerHand(Index, DealerData[Index].Cards);
								}
								bJTableData.CardInHand = takeCard(Index) ?? "";
								bJTableData.Count = AddPlayerHand(gamePlayer2, bJTableData.CardInHand);
								ClientEvents.client_blackjack_GiveCardInRange(Position, 250f, Index, data3.SlotId, bJTableData.Count - 1, bJTableData.CardInHand);
								PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"deal_card_player_0{data3.SlotId}");
								PlayDealerSpeech(Index, Position, $"MINIGAME_BJACK_DEALER_{PlayerHandValue(gamePlayer2)}");
								bJTableData.Time = 1;
								break;
							}
							if (!flag)
							{
								bJTableData.CardsGiven = new List<ExtPlayer>();
								bJTableData.State = 2;
								bJTableData.Time = 0;
								bJTableData.AdditionalState = 0;
							}
						}
					}
					bJTableData.StateInWork = false;
					break;
				case 2:
					bJTableData.StateInWork = true;
					if (bJTableData.Time > 0)
					{
						bJTableData.Time--;
					}
					else if (bJTableData.Time == 0)
					{
						if (bJTableData.AdditionalState == 0)
						{
							bJTableData.CardInHand = takeCard(Index) ?? "";
							bJTableData.Count = AddDealerHand(Index, bJTableData.CardInHand);
							ClientEvents.client_blackjack_GiveCardInRange(Position, 250f, Index, 0, bJTableData.Count - 1, bJTableData.CardInHand, bJTableData.Count == 1);
							PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", "deal_card_self_second_card");
							if (bJTableData.Count > 1)
							{
								PlayDealerSpeech(Index, Position, $"MINIGAME_BJACK_DEALER_{CardValue(bJTableData.CardInHand)}");
							}
							bJTableData.Time = 1;
							bJTableData.AdditionalState = 1;
						}
						else
						{
							bool flag2 = false;
							foreach (ExtPlayer gamePlayer3 in DealerData[Index].GamePlayers)
							{
								if (!gamePlayer3.IsCharacterData() || !HasBlackjackPlayerData(gamePlayer3) || bJTableData.CardsGiven.Contains(gamePlayer3))
								{
									continue;
								}
								flag2 = true;
								bJTableData.CardsGiven.Add(gamePlayer3);
								if (!TryGetBlackjackPlayerData(gamePlayer3, out BlackjackPlayerInfo data5))
								{
									return;
								}
								if (ShouldRigPlayerHand(data5.Rate))
								{
									RigPlayerHand(Index, DealerData[Index].Cards);
								}
								bJTableData.CardInHand = takeCard(Index) ?? "";
								bJTableData.Count = AddPlayerHand(gamePlayer3, bJTableData.CardInHand);
								ClientEvents.client_blackjack_GiveCardInRange(Position, 250f, Index, data5.SlotId, bJTableData.Count - 1, bJTableData.CardInHand);
								PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"deal_card_player_0{data5.SlotId}");
								PlayDealerSpeech(Index, Position, $"MINIGAME_BJACK_DEALER_{PlayerHandValue(gamePlayer3)}");
								bJTableData.Time = 1;
								break;
							}
							if (!flag2)
							{
								bJTableData.CardsGiven = new List<ExtPlayer>();
								bJTableData.State = 3;
								bJTableData.AdditionalState = 0;
							}
						}
					}
					bJTableData.StateInWork = false;
					break;
				case 3:
					bJTableData.StateInWork = true;
					PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", "check_card");
					ClientEvents.client_blackjack_DealerTurnOverCardInRange(Position, 250f, Index, false);
					bJTableData.Time = 1;
					bJTableData.State = 4;
					bJTableData.StateInWork = false;
					break;
				case 4:
					bJTableData.StateInWork = true;
					if (bJTableData.Time > 0)
					{
						bJTableData.Time--;
					}
					else if (bJTableData.Time == 0)
					{
						bJTableData.DealerFocus = null;
						ExtPlayer extPlayer = null;
						foreach (ExtPlayer gamePlayer4 in DealerData[Index].GamePlayers)
						{
							if (gamePlayer4.IsCharacterData() && HasBlackjackPlayerData(gamePlayer4) && !bJTableData.DealerFocused.Contains(gamePlayer4))
							{
								if (PlayerHandValue(gamePlayer4) < 21)
								{
									extPlayer = gamePlayer4;
									break;
								}
								if (!bJTableData.DealerFocused.Contains(gamePlayer4))
								{
									bJTableData.DealerFocused.Add(gamePlayer4);
								}
							}
						}
						if (extPlayer == null)
						{
							bJTableData.DealerFocus = null;
							bJTableData.State = 6;
							bJTableData.StateInWork = false;
							break;
						}
						bJTableData.DealerFocus = extPlayer;
						bJTableData.DealerFocused.Add(extPlayer);
						PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"dealer_focus_player_0{(TryGetBlackjackPlayerData(extPlayer, out BlackjackPlayerInfo data8) ? data8.SlotId : 0)}_idle_intro");
						bJTableData.Time = 1;
						bJTableData.State = 5;
					}
					bJTableData.StateInWork = false;
					break;
				case 5:
					bJTableData.StateInWork = true;
					switch (bJTableData.AdditionalState)
					{
					case 0:
						if (bJTableData.DealerFocus == null || !bJTableData.DealerFocus.IsCharacterData() || !HasBlackjackPlayerData(bJTableData.DealerFocus))
						{
							bJTableData.State = 4;
							bJTableData.Time = 0;
							bJTableData.StateInWork = false;
							return;
						}
						PlayDealerSpeech(Index, Position, "MINIGAME_BJACK_DEALER_ANOTHER_CARD");
						ClientEvents.client_blackjack_isBtn(bJTableData.DealerFocus, 0, 1);
						bJTableData.AdditionalState = 1;
						bJTableData.Time = 15;
						break;
					case 1:
						if (bJTableData.DealerFocus != null)
						{
							CharacterData characterData2 = bJTableData.DealerFocus.GetCharacterData();
							if (characterData2 != null && HasBlackjackPlayerData(bJTableData.DealerFocus) && bJTableData.DealerFocused.Contains(bJTableData.DealerFocus))
							{
								if (!TryGetBlackjackPlayerData(bJTableData.DealerFocus, out BlackjackPlayerInfo data13))
								{
									return;
								}
								if (data13.Join && data13.Hand.Count < 5)
								{
									if (data13.Move == null)
									{
										if (data13.ExtraHoldPending)
										{
											ClientEvents.client_blackjack_SyncTimer(bJTableData.DealerFocus, bJTableData.Time);
										}
										else if (bJTableData.Time > 0)
										{
											bJTableData.Time--;
										}
										else if (bJTableData.Time == 0)
										{
											bJTableData.State = 4;
											bJTableData.AdditionalState = 0;
											bJTableData.Time = 0;
											ClientEvents.client_blackjack_isBtn(bJTableData.DealerFocus, 0, 0);
										}
										else if (bJTableData.Time == 5)
										{
											PlayDealerSpeech(Index, Position, "MINIGAME_DEALER_COMMENT_SLOW");
										}
										if (!data13.ExtraHoldPending)
										{
											ClientEvents.client_blackjack_SyncTimer(bJTableData.DealerFocus, bJTableData.Time);
										}
									}
									else if (data13.Move == "stand")
									{
										bJTableData.State = 4;
										bJTableData.AdditionalState = 0;
										bJTableData.Time = 0;
									}
									else if (data13.Move == "hit")
									{
										data13.Move = null;
										bJTableData.CardInHand = takeCard(Index) ?? "";
										bJTableData.Count = AddPlayerHand(bJTableData.DealerFocus, bJTableData.CardInHand);
										ClientEvents.client_blackjack_GiveCardInRange(Position, 250f, Index, data13.SlotId, bJTableData.Count - 1, bJTableData.CardInHand);
										PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"hit_card_player_0{data13.SlotId}");
										PlayDealerSpeech(Index, Position, $"MINIGAME_BJACK_DEALER_{PlayerHandValue(bJTableData.DealerFocus)}");
										bJTableData.Time = 1;
										if (data13.Hand.Count < 5 && PlayerHandValue(bJTableData.DealerFocus) < 21 && !data13.Doubled)
										{
											bJTableData.AdditionalState = 2;
											break;
										}
										bJTableData.State = 4;
										bJTableData.AdditionalState = 0;
									}
									else if (data13.Move == "double")
									{
										if (bJTableData.State != 5 || bJTableData.AdditionalState != 1)
										{
											data13.Move = null;
											bJTableData.State = 4;
											bJTableData.AdditionalState = 0;
											bJTableData.Time = 0;
											return;
										}
										if (data13.Doubled)
										{
											data13.Move = null;
											bJTableData.State = 4;
											bJTableData.AdditionalState = 0;
											bJTableData.Time = 0;
											return;
										}
										if (data13.Hand.Count != 2)
										{
											data13.Move = null;
											bJTableData.State = 4;
											bJTableData.AdditionalState = 0;
											bJTableData.Time = 0;
											return;
										}
										if (data13.ExtraHoldId == Guid.Empty)
										{
											data13.Move = null;
											BeginExtraHold(bJTableData.DealerFocus, data13, data13.Rate, "double");
											break;
										}
										data13.Move = null;
										GameLog.CasinoBJLog(-data13.Rate);
										GameLog.Money($"player({characterData2.UUID})", "system", data13.Rate, "BJDouble");
										data13.Rate *= 2L;
										ClientEvents.client_blackjack_PlaceBetChipInRange(Position, 250f, data13.Index, data13.SlotId, data13.Rate, true, false);
										data13.Doubled = true;
										bJTableData.CardInHand = takeCard(Index) ?? "";
										bJTableData.Count = AddPlayerHand(bJTableData.DealerFocus, bJTableData.CardInHand);
										ClientEvents.client_blackjack_GiveCardInRange(Position, 250f, Index, data13.SlotId, bJTableData.Count - 1, bJTableData.CardInHand);
										PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"hit_card_player_0{data13.SlotId}");
										PlayDealerSpeech(Index, Position, $"MINIGAME_BJACK_DEALER_{PlayerHandValue(bJTableData.DealerFocus)}");
										bJTableData.Time = 1;
										bJTableData.State = 4;
										bJTableData.AdditionalState = 0;
									}
									else if (data13.Move == "split")
									{
										if (bJTableData.State != 5 || bJTableData.AdditionalState != 1)
										{
											data13.Move = null;
											bJTableData.State = 4;
											bJTableData.AdditionalState = 0;
											bJTableData.Time = 0;
											return;
										}
										if (data13.SplitHand.Count > 0 || !CanSplit(bJTableData.DealerFocus))
										{
											data13.Move = null;
											bJTableData.State = 4;
											bJTableData.AdditionalState = 0;
											bJTableData.Time = 0;
											return;
										}
										if (data13.ExtraHoldId == Guid.Empty)
										{
											data13.Move = null;
											BeginExtraHold(bJTableData.DealerFocus, data13, data13.Rate, "split");
											break;
										}
										data13.Move = null;
										GameLog.CasinoBJLog(-data13.Rate);
										GameLog.Money($"player({characterData2.UUID})", "system", data13.Rate, "BJSplit");
										data13.Rate *= 2L;
										ClientEvents.client_blackjack_PlaceBetChipInRange(Position, 250f, data13.Index, data13.SlotId, data13.Rate, false, true);
										PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"split_card_player_0{data13.SlotId}");
										data13.SplitHand.Add(data13.Hand[data13.Hand.Count - 1]);
										data13.Hand.RemoveAt(data13.Hand.Count - 1);
										bJTableData.Time = 0;
										bJTableData.AdditionalState = 3;
									}
									else
									{
										data13.Move = null;
										bJTableData.AdditionalState = 0;
										bJTableData.State = 4;
										bJTableData.Time = 0;
										ClientEvents.client_blackjack_isBtn(bJTableData.DealerFocus, 0, 0);
									}
									break;
								}
								bJTableData.State = 4;
								bJTableData.Time = 0;
								bJTableData.StateInWork = false;
								return;
							}
							bJTableData.State = 4;
							bJTableData.Time = 0;
							bJTableData.StateInWork = false;
							return;
						}
						bJTableData.State = 4;
						bJTableData.Time = 0;
						bJTableData.StateInWork = false;
						return;
					case 2:
						if (bJTableData.Time > 0)
						{
							bJTableData.Time--;
						}
						else if (bJTableData.Time == 0)
						{
							bJTableData.AdditionalState = 0;
						}
						break;
					case 3:
						if (bJTableData.DealerFocus != null)
						{
							if (bJTableData.DealerFocus.IsCharacterData() && HasBlackjackPlayerData(bJTableData.DealerFocus) && bJTableData.DealerFocused.Contains(bJTableData.DealerFocus))
							{
								if (!TryGetBlackjackPlayerData(bJTableData.DealerFocus, out BlackjackPlayerInfo data11))
								{
									return;
								}
								ClientEvents.client_blackjack_SplitHandInRange(Position, 250f, Index, data11.SlotId, data11.SplitHand.Count - 1);
								bJTableData.Time = 0;
								bJTableData.AdditionalState = 9;
								break;
							}
							bJTableData.State = 4;
							bJTableData.Time = 0;
							bJTableData.StateInWork = false;
							return;
						}
						bJTableData.State = 4;
						bJTableData.Time = 0;
						bJTableData.StateInWork = false;
						return;
					case 4:
						if (bJTableData.DealerFocus != null)
						{
							if (bJTableData.DealerFocus.IsCharacterData() && HasBlackjackPlayerData(bJTableData.DealerFocus) && bJTableData.DealerFocused.Contains(bJTableData.DealerFocus))
							{
								if (!TryGetBlackjackPlayerData(bJTableData.DealerFocus, out BlackjackPlayerInfo data15))
								{
									return;
								}
								bJTableData.CardInHand = takeCard(Index) ?? "";
								bJTableData.Count = AddPlayerHand(bJTableData.DealerFocus, bJTableData.CardInHand);
								ClientEvents.client_blackjack_GiveCardInRange(Position, 250f, Index, data15.SlotId, bJTableData.Count - 1, bJTableData.CardInHand);
								PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"hit_card_player_0{data15.SlotId}");
								PlayDealerSpeech(Index, Position, $"MINIGAME_BJACK_DEALER_{PlayerHandValue(bJTableData.DealerFocus)}");
								bJTableData.Time = 1;
								bJTableData.AdditionalState = 5;
								break;
							}
							bJTableData.State = 4;
							bJTableData.Time = 0;
							bJTableData.StateInWork = false;
							return;
						}
						bJTableData.State = 4;
						bJTableData.Time = 0;
						bJTableData.StateInWork = false;
						return;
					case 5:
						if (bJTableData.Time > 0)
						{
							bJTableData.Time--;
						}
						else if (bJTableData.Time == 0)
						{
							bJTableData.AdditionalState = 6;
						}
						break;
					case 6:
						if (bJTableData.DealerFocus != null)
						{
							if (bJTableData.DealerFocus.IsCharacterData() && HasBlackjackPlayerData(bJTableData.DealerFocus) && bJTableData.DealerFocused.Contains(bJTableData.DealerFocus))
							{
								if (!TryGetBlackjackPlayerData(bJTableData.DealerFocus, out BlackjackPlayerInfo data12))
								{
									return;
								}
								bJTableData.CardSplitInHand = takeCard(Index) ?? "";
								bJTableData.CountSplit = AddPlayerSplitHand(bJTableData.DealerFocus, bJTableData.CardSplitInHand);
								ClientEvents.client_blackjack_GiveCardInRange(Position, 250f, Index, data12.SlotId, bJTableData.CountSplit - 1, bJTableData.CardSplitInHand, false, true);
								PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"hit_second_card_player_0{data12.SlotId}");
								PlayDealerSpeech(Index, Position, $"MINIGAME_BJACK_DEALER_{PlayerSplitHandValue(bJTableData.DealerFocus)}");
								bJTableData.AdditionalState = 8;
								bJTableData.Time = 1;
								break;
							}
							bJTableData.State = 4;
							bJTableData.Time = 0;
							bJTableData.StateInWork = false;
							return;
						}
						bJTableData.State = 4;
						bJTableData.Time = 0;
						bJTableData.StateInWork = false;
						return;
					case 7:
						if (bJTableData.DealerFocus != null)
						{
							if (bJTableData.DealerFocus.IsCharacterData() && HasBlackjackPlayerData(bJTableData.DealerFocus) && bJTableData.DealerFocused.Contains(bJTableData.DealerFocus))
							{
								if (!TryGetBlackjackPlayerData(bJTableData.DealerFocus, out BlackjackPlayerInfo data14))
								{
									return;
								}
								bJTableData.AdditionalState = 0;
								if (data14.Hand.Count < 5 && PlayerHandValue(bJTableData.DealerFocus) < 21)
								{
									PlayDealerSpeech(Index, Position, "MINIGAME_BJACK_DEALER_ANOTHER_CARD");
									bJTableData.State = 9;
									PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"dealer_focus_player_0{data14.SlotId}_idle");
								}
								else if (data14.SplitHand.Count < 5 && PlayerSplitHandValue(bJTableData.DealerFocus) < 21)
								{
									PlayDealerSpeech(Index, Position, "MINIGAME_BJACK_DEALER_ANOTHER_CARD");
									bJTableData.State = 10;
									PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"dealer_focus_player_0{data14.SlotId}_idle_split");
								}
								else
								{
									bJTableData.State = 4;
								}
								break;
							}
							bJTableData.State = 4;
							bJTableData.Time = 0;
							bJTableData.StateInWork = false;
							return;
						}
						bJTableData.State = 4;
						bJTableData.Time = 0;
						bJTableData.StateInWork = false;
						return;
					case 8:
						if (bJTableData.Time > 0)
						{
							bJTableData.Time--;
						}
						else if (bJTableData.Time == 0)
						{
							bJTableData.AdditionalState = 7;
						}
						break;
					case 9:
						if (bJTableData.Time > 0)
						{
							bJTableData.Time--;
						}
						else if (bJTableData.Time == 0)
						{
							bJTableData.AdditionalState = 4;
						}
						break;
					}
					bJTableData.StateInWork = false;
					break;
				case 6:
					bJTableData.StateInWork = true;
					switch (bJTableData.AdditionalState)
					{
					case 0:
						PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", "turn_card");
						ClientEvents.client_blackjack_DealerTurnOverCardInRange(Position, 250f, Index);
						bJTableData.Time = 1;
						bJTableData.AdditionalState = 1;
						break;
					case 1:
						if (bJTableData.Time > 0)
						{
							bJTableData.Time--;
						}
						else if (bJTableData.Time == 0)
						{
							bJTableData.Value = DealerHandValue(Index);
							PlayDealerSpeech(Index, Position, $"MINIGAME_BJACK_DEALER_{bJTableData.Value}");
							if (bJTableData.Value < 17)
							{
								bJTableData.CardInHand = takeCard(Index) ?? "";
								bJTableData.Count = AddDealerHand(Index, bJTableData.CardInHand);
								ClientEvents.client_blackjack_GiveCardInRange(Position, 250f, Index, 0, bJTableData.Count - 1, bJTableData.CardInHand, bJTableData.Count == 1);
								PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", "deal_card_self_second_card");
								bJTableData.Time = 1;
							}
							else
							{
								bJTableData.AdditionalState = 0;
								bJTableData.State = 7;
							}
						}
						break;
					}
					bJTableData.StateInWork = false;
					break;
				case 7:
				{
					bJTableData.StateInWork = true;
					if (bJTableData.AdditionalState == 0 && DealerHandValue(Index) > 21)
					{
						bJTableData.AdditionalState = 1;
						PlayDealerSpeech(Index, Position, "MINIGAME_DEALER_BUSTS");
					}
					bJTableData.DealerFocus = null;
					ExtPlayer extPlayer2 = null;
					foreach (ExtPlayer gamePlayer5 in DealerData[Index].GamePlayers)
					{
						if (gamePlayer5.IsCharacterData() && TryGetBlackjackPlayerData(gamePlayer5, out BlackjackPlayerInfo data9) && data9.Join && bJTableData.DealerFocused.Contains(gamePlayer5))
						{
							extPlayer2 = gamePlayer5;
							break;
						}
					}
					if (extPlayer2 == null)
					{
						foreach (ExtPlayer gamePlayer6 in DealerData[Index].GamePlayers)
						{
							if (gamePlayer6.IsCharacterData() && HasBlackjackPlayerData(gamePlayer6))
							{
								if (!TryGetBlackjackPlayerData(gamePlayer6, out BlackjackPlayerInfo data10))
								{
									return;
								}
								data10.Join = false;
								data10.Rate = 0L;
								data10.InitialRate = 0L;
								data10.Doubled = false;
								data10.Move = null;
								data10.Hand = new List<string>();
								data10.SplitHand = new List<string>();
							}
						}
						ClientEvents.client_blackjack_RetrieveCardsInRange(Position, 250f, Index, 0);
						new List<ExtPlayer>();
						foreach (ExtPlayer player3 in DealerData[Index].Players)
						{
							if (player3.IsCharacterData() && HasBlackjackPlayerData(player3))
							{
								ClientEvents.client_blackjack_isBtn(player3, 1, 0);
								ClientEvents.client_blackjack_ExitBtn(player3, 1);
							}
						}
						PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", "retrieve_own_cards_and_remove");
						DealerData[Index].Hand = new List<string>();
						DealerData[Index].Cards = new List<string>();
						DealerData[Index].GamePlayers = new List<ExtPlayer>();
						DealerData[Index].GameRunning = false;
						BlackjackData[Index].DealerFocus = null;
						string timer = BlackjackData[Index].Timer;
						if (timer != null)
						{
							Timers.Stop(timer);
							BlackjackData[Index].Timer = null;
						}
						bJTableData.StateInWork = false;
					}
					else
					{
						bJTableData.DealerFocus = extPlayer2;
						bJTableData.State = 8;
						bJTableData.AdditionalState = 0;
						bJTableData.StateInWork = false;
					}
					break;
				}
				case 8:
					bJTableData.StateInWork = true;
					switch (bJTableData.AdditionalState)
					{
					case 0:
						if (bJTableData.DealerFocus != null)
						{
							CharacterData characterData = bJTableData.DealerFocus.GetCharacterData();
							if (characterData != null && TryGetBlackjackPlayerData(bJTableData.DealerFocus, out BlackjackPlayerInfo data6) && data6.Join)
							{
								if (!TryGetBlackjackPlayerData(bJTableData.DealerFocus, out BlackjackPlayerInfo data7))
								{
									return;
								}
								if (data7.Settled)
								{
									break;
								}
								data7.Settled = true;
								long num = 0L;
								long num2 = 0L;
								long num3;
								if (data7.SplitHand.Count > 0)
								{
									data7.Rate /= 2L;
									num3 = PlayerSplitHandValue(bJTableData.DealerFocus);
									if (num3 <= 21)
									{
										if (num3 == 21)
										{
											if (data7.SplitHand.Count == 2)
											{
												num2 = (long)Math.Round((double)data7.Rate * 2.5);
												num += num2;
												GameLog.Money("system", $"player({characterData.UUID})", num2, "BJWinSplit");
												GameLog.CasinoBJLog(num2);
											}
											else
											{
												num += data7.Rate * 2;
												GameLog.Money("system", $"player({characterData.UUID})", data7.Rate * 2, "BJWinSplit");
												GameLog.CasinoBJLog(data7.Rate * 2);
											}
										}
										else if (num3 == bJTableData.Value)
										{
											long num4 = Math.Min(data7.Rate, MaxWin);
											num += num4;
											GameLog.Money("system", $"player({characterData.UUID})", num4, "BJPush");
											GameLog.CasinoBJLog(num4);
										}
										else if (num3 > bJTableData.Value || bJTableData.Value > 21)
										{
											num += data7.Rate * 2;
											GameLog.Money("system", $"player({characterData.UUID})", data7.Rate * 2, "BJWinSplit");
											GameLog.CasinoBJLog(data7.Rate * 2);
										}
									}
								}
								num3 = PlayerHandValue(bJTableData.DealerFocus);
								if (num3 <= 21)
								{
									if (num3 == 21)
									{
										if (data7.Hand.Count == 2)
										{
											num2 = Math.Min((long)Math.Round((double)data7.Rate * 2.5), MaxWin);
											num += num2;
											GameLog.Money("system", $"player({characterData.UUID})", num2, "BJWin");
											AnimationGameEnd(bJTableData.DealerFocus, "good");
											GameLog.CasinoBJLog(num2);
										}
										else
										{
											num += data7.Rate * 2;
											GameLog.Money("system", $"player({characterData.UUID})", data7.Rate * 2, "BJWin");
											GameLog.CasinoBJLog(data7.Rate * 2);
											AnimationGameEnd(bJTableData.DealerFocus, "impartial");
										}
									}
									else if (bJTableData.Value == 21 || (bJTableData.Value < 21 && bJTableData.Value > num3))
									{
										AnimationGameEnd(bJTableData.DealerFocus, "bad");
									}
									else if (num3 == bJTableData.Value)
									{
										long num5 = Math.Min(data7.Rate, MaxWin);
										num += num5;
										GameLog.Money("system", $"player({characterData.UUID})", num5, "BJPush");
										GameLog.CasinoBJLog(num5);
										AnimationGameEnd(bJTableData.DealerFocus, "impartial");
									}
									else if (num3 > bJTableData.Value || bJTableData.Value > 21)
									{
										long num6 = Math.Min(data7.Rate * 2, MaxWin);
										num += num6;
										GameLog.Money("system", $"player({characterData.UUID})", num6, "BJWin");
										GameLog.CasinoBJLog(num6);
										AnimationGameEnd(bJTableData.DealerFocus, "good");
									}
								}
								else
								{
									AnimationGameEnd(bJTableData.DealerFocus, "bad");
								}
								Guid holdId = data7.HoldId;
								Guid extraHoldId = data7.ExtraHoldId;
								long settleRate = data7.Rate;
								long settleRound = data7.RoundId;
								int settleUuid = characterData.UUID;
								int settleSlot = data7.SlotId;
								ExtPlayer settlePlayer = bJTableData.DealerFocus;
								data7.HoldId = Guid.Empty;
								data7.ExtraHoldId = Guid.Empty;
								data7.Join = false;
								List<Guid> holdList = new List<Guid>(2);
								if (holdId != Guid.Empty)
								{
									holdList.Add(holdId);
								}
								if (extraHoldId != Guid.Empty)
								{
									holdList.Add(extraHoldId);
								}
								long settleWin = num;
								if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
								{
									bool flag3 = holdList.Count == 0;
									if (!flag3)
									{
										flag3 = await BetEscrow.TryBurnOrReleaseEachAsync(holdList).ConfigureAwait(continueOnCapturedContext: false);
									}
									bool burned = flag3;
									await Trigger.RunOnMainThreadAsync(() =>
									{
										FinishBjSettle(Index, Position, settlePlayer, settleUuid, settleRound, settleRate, settleWin, settleSlot, burned);
									}, "BlackJackGame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 1781).ConfigureAwait(continueOnCapturedContext: false);
								}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BlackJackGame", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 1777) != TaskQueueAdmitResult.Accepted)
								{
									Log.Write($"BJ settle admit rejected table={Index} round={settleRound}", nLog.Type.Warn);
									bJTableData.StateInWork = false;
								}
								return;
							}
							bJTableData.State = 7;
							bJTableData.AdditionalState = 1;
							bJTableData.StateInWork = false;
							return;
						}
						bJTableData.State = 7;
						bJTableData.AdditionalState = 1;
						bJTableData.StateInWork = false;
						return;
					case 1:
						ClientEvents.client_blackjack_RetrieveCardsInRange(Position, 250f, Index, bJTableData.SlotIDReceive);
						bJTableData.State = 7;
						bJTableData.AdditionalState = 1;
						break;
					}
					bJTableData.StateInWork = false;
					break;
				case 9:
					bJTableData.StateInWork = true;
					switch (bJTableData.AdditionalState)
					{
					case 0:
						if (bJTableData.DealerFocus == null || !bJTableData.DealerFocus.IsCharacterData() || !HasBlackjackPlayerData(bJTableData.DealerFocus))
						{
							bJTableData.State = 4;
							bJTableData.Time = 0;
							bJTableData.StateInWork = false;
							return;
						}
						PlayDealerSpeech(Index, Position, "MINIGAME_BJACK_DEALER_ANOTHER_CARD");
						ClientEvents.client_blackjack_isBtn(bJTableData.DealerFocus, 0, 1);
						bJTableData.AdditionalState = 1;
						bJTableData.Time = 15;
						break;
					case 1:
						if (bJTableData.DealerFocus != null)
						{
							if (bJTableData.DealerFocus.IsCharacterData() && HasBlackjackPlayerData(bJTableData.DealerFocus) && bJTableData.DealerFocused.Contains(bJTableData.DealerFocus))
							{
								if (!TryGetBlackjackPlayerData(bJTableData.DealerFocus, out BlackjackPlayerInfo data4))
								{
									return;
								}
								if (!data4.Join || data4.Hand.Count >= 5)
								{
									break;
								}
								if (data4.Move == null)
								{
									if (bJTableData.Time > 0)
									{
										bJTableData.Time--;
									}
									else if (bJTableData.Time == 0)
									{
										bJTableData.AdditionalState = 0;
										if (data4.SplitHand.Count < 5 && PlayerSplitHandValue(bJTableData.DealerFocus) < 21)
										{
											bJTableData.State = 10;
										}
										else
										{
											bJTableData.State = 4;
											bJTableData.Time = 0;
										}
										ClientEvents.client_blackjack_isBtn(bJTableData.DealerFocus, 0, 0);
									}
									else if (bJTableData.Time == 5)
									{
										PlayDealerSpeech(Index, Position, "MINIGAME_DEALER_COMMENT_SLOW");
									}
									ClientEvents.client_blackjack_SyncTimer(bJTableData.DealerFocus, bJTableData.Time);
								}
								else if (data4.Move == "stand")
								{
									data4.Move = null;
									bJTableData.AdditionalState = 0;
									if (data4.SplitHand.Count < 5 && PlayerSplitHandValue(bJTableData.DealerFocus) < 21)
									{
										bJTableData.State = 10;
										break;
									}
									bJTableData.State = 4;
									bJTableData.Time = 0;
								}
								else if (data4.Move == "hit")
								{
									data4.Move = null;
									bJTableData.CardInHand = takeCard(Index) ?? "";
									bJTableData.Count = AddPlayerHand(bJTableData.DealerFocus, bJTableData.CardInHand);
									ClientEvents.client_blackjack_GiveCardInRange(Position, 250f, Index, data4.SlotId, bJTableData.Count - 1, bJTableData.CardInHand);
									PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"hit_card_player_0{data4.SlotId}");
									PlayDealerSpeech(Index, Position, $"MINIGAME_BJACK_DEALER_{PlayerHandValue(bJTableData.DealerFocus)}");
									bJTableData.Time = 1;
									if (data4.Hand.Count < 5 && PlayerHandValue(bJTableData.DealerFocus) < 21)
									{
										bJTableData.AdditionalState = 2;
										break;
									}
									if (data4.SplitHand.Count < 5 && PlayerSplitHandValue(bJTableData.DealerFocus) < 21)
									{
										bJTableData.AdditionalState = 3;
										break;
									}
									bJTableData.AdditionalState = 0;
									bJTableData.State = 4;
								}
								else
								{
									data4.Move = null;
									bJTableData.AdditionalState = 0;
									if (data4.SplitHand.Count < 5 && PlayerSplitHandValue(bJTableData.DealerFocus) < 21)
									{
										bJTableData.State = 10;
									}
									else
									{
										bJTableData.State = 4;
										bJTableData.Time = 0;
									}
									ClientEvents.client_blackjack_isBtn(bJTableData.DealerFocus, 0, 0);
								}
								break;
							}
							bJTableData.State = 4;
							bJTableData.Time = 0;
							bJTableData.StateInWork = false;
							return;
						}
						bJTableData.State = 4;
						bJTableData.Time = 0;
						bJTableData.StateInWork = false;
						return;
					case 2:
						if (bJTableData.Time > 0)
						{
							bJTableData.Time--;
						}
						else if (bJTableData.Time == 0)
						{
							bJTableData.AdditionalState = 0;
						}
						break;
					case 3:
						if (bJTableData.Time > 0)
						{
							bJTableData.Time--;
						}
						else if (bJTableData.Time == 0)
						{
							bJTableData.AdditionalState = 0;
							bJTableData.State = 10;
						}
						break;
					}
					bJTableData.StateInWork = false;
					break;
				case 10:
					bJTableData.StateInWork = true;
					switch (bJTableData.AdditionalState)
					{
					case 0:
					{
						if (bJTableData.DealerFocus == null || !bJTableData.DealerFocus.IsCharacterData() || !HasBlackjackPlayerData(bJTableData.DealerFocus))
						{
							bJTableData.State = 4;
							bJTableData.Time = 0;
							bJTableData.StateInWork = false;
							return;
						}
						ClientEvents.client_blackjack_isBtn(bJTableData.DealerFocus, 0, 1);
						PlayDealerSpeech(Index, Position, "MINIGAME_BJACK_DEALER_ANOTHER_CARD");
						PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"dealer_focus_player_0{(TryGetBlackjackPlayerData(bJTableData.DealerFocus, out BlackjackPlayerInfo data) ? data.SlotId : 0)}_idle_split");
						bJTableData.AdditionalState = 1;
						bJTableData.Time = 15;
						break;
					}
					case 1:
						if (bJTableData.DealerFocus != null)
						{
							if (bJTableData.DealerFocus.IsCharacterData() && HasBlackjackPlayerData(bJTableData.DealerFocus) && bJTableData.DealerFocused.Contains(bJTableData.DealerFocus))
							{
								if (!TryGetBlackjackPlayerData(bJTableData.DealerFocus, out BlackjackPlayerInfo data2))
								{
									return;
								}
								if (!data2.Join || data2.SplitHand.Count >= 5)
								{
									break;
								}
								if (data2.Move == null)
								{
									if (bJTableData.Time > 0)
									{
										bJTableData.Time--;
									}
									else if (bJTableData.Time == 0)
									{
										bJTableData.State = 4;
										bJTableData.AdditionalState = 0;
										bJTableData.Time = 0;
										ClientEvents.client_blackjack_isBtn(bJTableData.DealerFocus, 0, 0);
									}
									else if (bJTableData.Time == 5)
									{
										PlayDealerSpeech(Index, Position, "MINIGAME_DEALER_COMMENT_SLOW");
									}
									ClientEvents.client_blackjack_SyncTimer(bJTableData.DealerFocus, bJTableData.Time);
								}
								else if (data2.Move == "stand")
								{
									data2.Move = null;
									bJTableData.State = 4;
									bJTableData.AdditionalState = 0;
									bJTableData.Time = 0;
								}
								else if (data2.Move == "hit")
								{
									data2.Move = null;
									bJTableData.CardSplitInHand = takeCard(Index) ?? "";
									bJTableData.CountSplit = AddPlayerSplitHand(bJTableData.DealerFocus, bJTableData.CardSplitInHand);
									ClientEvents.client_blackjack_GiveCardInRange(Position, 250f, Index, data2.SlotId, bJTableData.CountSplit - 1, bJTableData.CardSplitInHand, false, true);
									PlayDealerAnim(Index, Position, "anim_casino_b@amb@casino@games@blackjack@dealer", $"hit_second_card_player_0{data2.SlotId}");
									PlayDealerSpeech(Index, Position, $"MINIGAME_BJACK_DEALER_{PlayerSplitHandValue(bJTableData.DealerFocus)}");
									bJTableData.Time = 1;
									if (data2.SplitHand.Count < 5 && PlayerSplitHandValue(bJTableData.DealerFocus) < 21)
									{
										bJTableData.AdditionalState = 2;
										break;
									}
									bJTableData.State = 4;
									bJTableData.AdditionalState = 0;
								}
								else
								{
									data2.Move = null;
									bJTableData.AdditionalState = 0;
									bJTableData.State = 4;
									bJTableData.Time = 0;
									ClientEvents.client_blackjack_isBtn(bJTableData.DealerFocus, 0, 0);
								}
								break;
							}
							bJTableData.State = 4;
							bJTableData.Time = 0;
							bJTableData.StateInWork = false;
							return;
						}
						bJTableData.State = 4;
						bJTableData.Time = 0;
						bJTableData.StateInWork = false;
						return;
					case 2:
						if (bJTableData.Time > 0)
						{
							bJTableData.Time--;
						}
						else if (bJTableData.Time == 0)
						{
							bJTableData.AdditionalState = 0;
						}
						break;
					}
					bJTableData.StateInWork = false;
					break;
				}
			}
			catch (Exception ex)
			{
				Log.Write("BlackJackGame Exception: " + ex.ToString());
			}
		}
	}

	private static void AnimationGameEnd(ExtPlayer player, string anim)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			Trigger.PlayAnimation(player, "anim_casino_b@amb@casino@games@shared@player@", $"reaction_{anim}_var_0{ThreadSafeRandom.Next(1, 5)}", 3);
			int timerPlayerId = player.Value;
			int timerGeneration = player.GetSessionData()?.SessionGeneration ?? 0;
			Timers.StartOnce(4000, () =>
			{
				if (Trigger.TryGetPlayerGeneration(timerPlayerId, timerGeneration, out ExtPlayer player2) && player2.IsCharacterData())
				{
					Trigger.PlayAnimation(player2, "anim_casino_b@amb@casino@games@shared@player@", "idle_var_01", 3);
				}
			}, isnapitask: true, "AnimationGameEnd", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 2060);
		}
		catch (Exception ex)
		{
			Log.Write("AnimationGameEnd Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.blackjack.move")]
	public static void BlackjackMove(ExtPlayer player, string move)
	{
		if (!InboundArgs.server_blackjack_moveArgs.TryParse(new object[1] { move }, out var dto, out var _))
		{
			CasinoUi.UnlockBlackjackBet(player);
			return;
		}
		move = dto.A0;
		try
		{
			if (!TryGetBlackjackPlayerData(player, out BlackjackPlayerInfo data))
			{
				CasinoUi.UnlockBlackjackBet(player);
				return;
			}
			lock (SharedSyncLocks.GetBlackjackTableLock(data.Index))
			{
				BlackjackPlayerInfo data2;
				if (!HasBlackjackPlayerData(player))
				{
					CasinoUi.UnlockBlackjackBet(player);
				}
				else if (TryGetBlackjackPlayerData(player, out data2))
				{
					data2.Move = move;
				}
			}
		}
		catch (Exception ex)
		{
			CasinoUi.UnlockBlackjackBet(player);
			Log.Write("BlackjackMove Exception: " + ex.ToString());
		}
	}

	[CustomEvent("server.blackjack.character_leave_place")]
	public static void BlackjackLeave(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData() || !TryGetBlackjackPlayerData(player, out BlackjackPlayerInfo data))
			{
				return;
			}
			lock (SharedSyncLocks.GetBlackjackTableLock(data.Index))
			{
				if (!TryGetBlackjackPlayerData(player, out BlackjackPlayerInfo data2) || (DealerData[data2.Index].GameRunning && data2.Rate >= 1))
				{
					return;
				}
			}
			BlackjackLeave(player, type: false);
		}
		catch (Exception ex)
		{
			Log.Write("BlackjackLeave Exception: " + ex.ToString());
		}
	}

	public static void BlackjackLeave(ExtPlayer player, bool type)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null || !TryGetBlackjackPlayerData(player, out BlackjackPlayerInfo data))
			{
				return;
			}
			long initialRate = data.InitialRate;
			Guid holdId = data.HoldId;
			Guid extraHoldId = data.ExtraHoldId;
			int index = data.Index;
			_ = data.SlotId;
			lock (SharedSyncLocks.GetBlackjackTableLock(data.Index))
			{
				if (!TryGetBlackjackPlayerData(player, out BlackjackPlayerInfo data2))
				{
					return;
				}
				initialRate = data2.InitialRate;
				holdId = data2.HoldId;
				extraHoldId = data2.ExtraHoldId;
				bool settled = data2.Settled;
				index = data2.Index;
				_ = data2.SlotId;
				data2.HoldId = Guid.Empty;
				data2.ExtraHoldId = Guid.Empty;
				DictionaryExtensions.TryRemove(PlayerData, GetPlayerUuid(player), out var _);
				DictionaryExtensions.TryRemove(LastBetTime, GetPlayerUuid(player), out var _);
				if (DealerData.ContainsKey(data2.Index))
				{
					if (BlackjackData[data2.Index].DealerFocus == player)
					{
						BlackjackData[data2.Index].DealerFocus = null;
					}
					if (!type && !DealerData[data2.Index].GameRunning && !settled && (holdId != Guid.Empty || initialRate > 0))
					{
						if (holdId != Guid.Empty || extraHoldId != Guid.Empty)
						{
							ReleaseHoldFireAndForget(holdId, player);
							ReleaseHoldFireAndForget(extraHoldId, player);
						}
						if (initialRate > 0)
						{
							GameLog.CasinoBJLog(initialRate);
							GameLog.Money("system", $"player({characterData.UUID})", initialRate, "BJBetReturn");
						}
					}
					else if (!settled && DealerData[data2.Index].GameRunning)
					{
						BurnHoldsFireAndForget(characterData.UUID, holdId, extraHoldId);
					}
					if (DealerData[data2.Index].Chairs.Contains(data2.SlotId))
					{
						DealerData[data2.Index].Chairs.Remove(data2.SlotId);
					}
					if (DealerData[data2.Index].Players.Contains(player))
					{
						DealerData[data2.Index].Players.Remove(player);
					}
					ClientEvents.client_blackjack_RetrieveCardsInRange(player.Position, 250f, data2.Index, data2.SlotId);
					if (DealerData[data2.Index].GamePlayers.Contains(player))
					{
						DealerData[data2.Index].GamePlayers.Remove(player);
					}
					if ((DealerData[data2.Index].GameRunning && DealerData[data2.Index].GamePlayers.Count == 0) || (!DealerData[data2.Index].GameRunning && DealerData[data2.Index].Players.Count == 0))
					{
						ClientEvents.client_blackjack_RetrieveCardsInRange(player.Position, 250f, data2.Index, 0);
						DealerData[data2.Index].Hand = new List<string>();
						DealerData[data2.Index].Cards = new List<string>();
						DealerData[data2.Index].GameRunning = false;
						BlackjackData[data2.Index].DealerFocus = null;
						string timer = BlackjackData[data2.Index].Timer;
						if (timer != null)
						{
							Timers.Stop(timer);
							BlackjackData[data2.Index].Timer = null;
						}
					}
				}
			}
			if (type)
			{
				return;
			}
			sessionData.IsCasinoGame = null;
			ClientEvents.client_blackjack_betWin(player, 0.0);
			Trigger.PlayAnimation(player, "anim_casino_b@amb@casino@games@shared@player@", "sit_exit_left", 39);
			ClientEvents.client_blackjack_PlayDealerSpeech(player, index, "MINIGAME_DEALER_LEAVE_NEUTRAL_GAME");
			ClientEvents.client_blackjack_successLeave(player);
			int leaveTimerPlayerId = player.Value;
			int leaveTimerGeneration = sessionData.SessionGeneration;
			Timers.StartOnce(2500, () =>
			{
				if (Trigger.TryGetPlayerGeneration(leaveTimerPlayerId, leaveTimerGeneration, out ExtPlayer player2) && player2.IsCharacterData())
				{
					Trigger.StopAnimation(player2);
				}
			}, isnapitask: true, "BlackjackLeave", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\NewCasino\\Blackjack\\Blackjack.cs", 2214);
		}
		catch (Exception ex)
		{
			Log.Write("BlackjackLeave Exception: " + ex.ToString());
		}
	}
}
