using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using Localization;
using MySqlConnector;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Cases;
using NeptuneEvo.Character.Create;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Character.Save;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Database;
using NeptuneEvo.Handles;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.World.Creator.Classes;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.World.Creator;

public class CreatorManager : Script
{
	public sealed class AppearanceSaveContext
	{
		internal readonly StorefrontPurchases.Buyer Buyer;

		internal readonly CreatorData Creator;

		internal readonly int Uuid;

		internal readonly long AccountId;

		internal readonly int PlayerId;

		internal readonly bool Paid;

		internal readonly bool Legacy;

		internal readonly bool OldGender;

		internal CharacterSaveSnapshot? Snapshot;

		internal string? InventoryPayload;

		internal long SaveGeneration;

		internal int SqlStarted;

		internal int SqlFinished;

		internal int Ready;

		internal int Committed;

		internal int Terminal;

		internal string? FailureMessage;

		public string OperationId { get; }

		internal AppearanceSaveContext(StorefrontPurchases.Buyer buyer, CreatorData creator, string operationId, bool legacy)
		{
			Buyer = buyer;
			Creator = creator;
			Uuid = buyer.Character.UUID;
			AccountId = buyer.Account.AccountId;
			PlayerId = buyer.Player.Value;
			Paid = creator.PaidChange;
			Legacy = legacy;
			OldGender = buyer.Character.Gender;
			OperationId = operationId;
		}

		internal bool IsCurrent()
		{
			if (Trigger.TryResolvePlayer(PlayerId, Buyer.Generation, requireGeneration: true, out ExtPlayer player) && (object)player == Buyer.Player && Buyer.IsCurrent() && Buyer.Character.UUID == Uuid && Buyer.Account.AccountId == AccountId && Buyer.Session.CreatorData == Creator && Creator.Inside && Creator.Changed && Creator.Completing)
			{
				return string.Equals(Creator.OperationId, OperationId, StringComparison.Ordinal);
			}
			return false;
		}
	}

	private sealed class AppearanceProjection
	{
		public string OperationId { get; set; } = "";

		public long AccountId { get; set; }

		public int Uuid { get; set; }

		public List<ItemLedger.MutationSnap> Snaps { get; set; } = new List<ItemLedger.MutationSnap>();
	}

	private sealed class CreatorReadyPayload
	{
		[JsonProperty("slot")]
		public int Slot { get; set; }

		[JsonProperty("name")]
		public string Name { get; set; } = "";

		[JsonProperty("surname")]
		public string Surname { get; set; } = "";

		[JsonProperty("genderId")]
		public int GenderId { get; set; }

		[JsonProperty("mother")]
		public int Mother { get; set; }

		[JsonProperty("father")]
		public int Father { get; set; }

		[JsonProperty("similarity")]
		public float Similarity { get; set; }

		[JsonProperty("skinSimilarity")]
		public float SkinSimilarity { get; set; }

		[JsonProperty("hair")]
		public int Hair { get; set; }

		[JsonProperty("hairColor1")]
		public int HairColor1 { get; set; }

		[JsonProperty("hairColor2")]
		public int HairColor2 { get; set; }

		[JsonProperty("eyeColor")]
		public int EyeColor { get; set; }

		[JsonProperty("overlay")]
		public List<OverlayData> Overlay { get; set; } = new List<OverlayData>();

		[JsonProperty("faceFeatureParams")]
		public float[] FaceFeatureParams { get; set; } = Array.Empty<float>();

		[JsonProperty("clothes")]
		public Dictionary<string, NeptuneEvo.World.Creator.Classes.ClothesData> Clothes { get; set; } = new Dictionary<string, NeptuneEvo.World.Creator.Classes.ClothesData>();
	}

	private static readonly ConcurrentDictionary<string, AppearanceSaveContext> AppearanceSaves = new ConcurrentDictionary<string, AppearanceSaveContext>();

	private static readonly KeyedRetryBuffer<AppearanceSaveContext> AppearanceRetries = new KeyedRetryBuffer<AppearanceSaveContext>(1024, 2);

	private static readonly SemaphoreSlim AppearanceRecoverySlots = new SemaphoreSlim(1024, 1024);

	private static readonly nLog Log = new nLog("CreatorManager");

	private static readonly Regex NameRegex = new Regex("^[a-zA-Zа-яА-ЯёЁ\\s\\-']{3,24}$", RegexOptions.Compiled);

	public static void RegisterAppearanceEffects()
	{
		EconomyEffects.Register("appearance:projection:", ProjectAppearanceAsync);
		using (SqlExecutionScope.Enter(CancellationToken.None))
		{
			WorkerLifecycle.Start("AppearanceSaveRecovery", async (CancellationToken ct) =>
			{
				while (!ct.IsCancellationRequested)
				{
					await AppearanceRetries.DrainAsync(RetryAppearanceAsync, ct).ConfigureAwait(continueOnCapturedContext: false);
					await Task.Delay(1000, ct).ConfigureAwait(continueOnCapturedContext: false);
				}
			});
		}
	}

	public static AppearanceSaveContext? BeginAppearanceSave(ExtPlayer player, bool legacy)
	{
		if (!Trigger.IsOnMainThread)
		{
			return Trigger.RunOnMainThreadAsync(() => BeginAppearanceSave(player, legacy), "BeginAppearanceSave", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\Creator\\CreatorManager.Appearance.cs", 98).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter()
				.GetResult();
		}
		StorefrontPurchases.Buyer buyer = new StorefrontPurchases.Buyer(player);
		if (!buyer.IsCurrent() || buyer.Character.UUID <= 0 || buyer.Account.AccountId <= 0 || buyer.Account.AccountId > int.MaxValue)
		{
			return null;
		}
		CreatorData creatorData = buyer.Session.CreatorData;
		if (!creatorData.Inside || !creatorData.Changed || creatorData.Completing)
		{
			return null;
		}
		if (!AppearanceRecoverySlots.Wait(0))
		{
			AppearanceSaveError(player, "Сервис перегружен, попробуйте ещё раз", legacy);
			return null;
		}
		string text = Guid.NewGuid().ToString("N");
		if (!PlayerSaveCoordinator.TryBeginAppearance(buyer.Character.UUID, text))
		{
			AppearanceRecoverySlots.Release();
			AppearanceSaveError(player, "Предыдущее сохранение внешности ещё обрабатывается", legacy);
			return null;
		}
		AppearanceSaveContext appearanceSaveContext = new AppearanceSaveContext(buyer, creatorData, text, legacy);
		if (!AppearanceRetries.TryAdd(text, appearanceSaveContext))
		{
			PlayerSaveCoordinator.EndAppearance(appearanceSaveContext.Uuid, text);
			AppearanceRecoverySlots.Release();
			AppearanceSaveError(player, "Сервис перегружен, попробуйте ещё раз", legacy);
			return null;
		}
		AppearanceSaves[text] = appearanceSaveContext;
		creatorData.OperationId = text;
		creatorData.Completing = true;
		return appearanceSaveContext;
	}

	public static void AppearanceSaveError(ExtPlayer player, string message, bool legacy = false)
	{
		ClientEvents.client_creator_saveResult(player, false, message);
		if (legacy)
		{
			ClientEvents.client_characters_create_error(player, message);
		}
		else
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 4000);
		}
	}

	public static void AppearanceInputError(ExtPlayer player, string message, bool legacy = false)
	{
		CreatorData creatorData = player.GetSessionData()?.CreatorData;
		if (creatorData != null && creatorData.Inside && creatorData.Changed && !creatorData.Completing)
		{
			AppearanceSaveError(player, message, legacy);
		}
		else if (!legacy)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, message, 4000);
		}
	}

	public static void RejectAppearanceSave(AppearanceSaveContext context, string message)
	{
		if (Volatile.Read(in context.Committed) != 0 || Volatile.Read(in context.Terminal) != 0)
		{
			return;
		}
		Interlocked.CompareExchange(ref context.FailureMessage, message, null);
		message = Volatile.Read(in context.FailureMessage);
		Volatile.Write(ref context.Ready, 1);
		if (!Trigger.IsOnMainThread)
		{
			return;
		}
		try
		{
			ApplyAppearanceRejection(context, message);
		}
		catch (Exception ex)
		{
			Log.Write($"Appearance rejection pending uuid={context.Uuid}: {ex.GetType().Name}");
		}
	}

	private static void ApplyAppearanceRejection(AppearanceSaveContext context, string message)
	{
		if (Volatile.Read(in context.Committed) == 0 && Volatile.Read(in context.Terminal) == 0)
		{
			if (context.IsCurrent())
			{
				AppearanceSaveError(context.Buyer.Player, message, context.Legacy);
				context.Creator.Completing = false;
				context.Creator.OperationId = "";
			}
			FinishAppearanceSave(context);
		}
	}

	private static void FinishAppearanceSave(AppearanceSaveContext context)
	{
		if (Interlocked.Exchange(ref context.Terminal, 1) == 0)
		{
			PlayerSaveCoordinator.EndAppearance(context.Uuid, context.OperationId);
			AppearanceSaves.TryRemove(context.OperationId, out AppearanceSaveContext _);
			AppearanceRecoverySlots.Release();
		}
	}

	public static Dictionary<int, string> BuildAppearanceClothes(Dictionary<string, NeptuneEvo.World.Creator.Classes.ClothesData> clothes, bool gender)
	{
		Dictionary<int, string> dictionary = new Dictionary<int, string>();
		foreach (KeyValuePair<string, NeptuneEvo.World.Creator.Classes.ClothesData> item in clothes)
		{
			if (item.Value == null || item.Value.Drawable == -1)
			{
				continue;
			}
			ClothesComponent clothesComponent = ((item.Key == "tops") ? ClothesComponent.Tops : ((item.Key == "legs") ? ClothesComponent.Legs : ((item.Key == "shoes") ? ClothesComponent.Shoes : ClothesComponent.None)));
			int num;
			if (item.Key == "tops")
			{
				num = 11;
			}
			else if (item.Key == "legs")
			{
				num = 4;
			}
			else
			{
				num = ((item.Key == "shoes") ? 6 : (-1));
			}
			if (clothesComponent != ClothesComponent.None && item.Value.Component == num && ((!gender) ? ((!(item.Key == "tops")) ? ((!(item.Key == "legs")) ? new string[3] { "3:0", "13:3", "5:0" } : new string[3] { "4:3", "12:8", "14:1" }) : new string[3] { "1:1", "2:7", "3:1" }) : ((!(item.Key == "tops")) ? ((!(item.Key == "legs")) ? new string[3] { "9:2", "35:0", "6:0" } : new string[3] { "43:1", "5:2", "5:0" }) : new string[3] { "32:2", "2:0", "22:1" })).Contains($"{item.Value.Drawable}:{item.Value.Texture}") && ClothesComponents.TryGetClothesMap(gender, clothesComponent, out ConcurrentDictionary<int, NeptuneEvo.Chars.ClothesData> map))
			{
				KeyValuePair<int, NeptuneEvo.Chars.ClothesData> keyValuePair = (from pair in map
					where pair.Value.Variation == item.Value.Drawable && ClothesComponents.IsKnownClothesTexture(pair.Value, item.Value.Texture)
					orderby pair.Key
					select pair).FirstOrDefault();
				if (keyValuePair.Value != null)
				{
					int key;
					if (item.Key == "tops")
					{
						key = (ClothesComponents.IsTopDown(keyValuePair.Value) ? 6 : 5);
					}
					else
					{
						key = ((item.Key == "legs") ? 9 : 13);
					}
					dictionary[key] = $"{keyValuePair.Key}_{item.Value.Texture}_{gender}";
				}
			}
		}
		return dictionary;
	}

	public static Dictionary<int, string> BuildAppearanceClothes(ComponentVariation[]? clothes, bool gender)
	{
		Dictionary<int, string> dictionary = new Dictionary<int, string>();
		if (clothes == null || clothes.Length < 4)
		{
			return dictionary;
		}
		ClothesComponent[] array = new ClothesComponent[4]
		{
			ClothesComponent.Masks,
			ClothesComponent.Tops,
			ClothesComponent.Legs,
			ClothesComponent.Shoes
		};
		for (int i = 0; i < array.Length; i++)
		{
			ComponentVariation componentVariation = clothes[i];
			if (componentVariation.Drawable != -1 && ClothesComponents.TryGetClothesMap(gender, array[i], out ConcurrentDictionary<int, NeptuneEvo.Chars.ClothesData> map) && map.TryGetValue(componentVariation.Drawable, out var value) && ClothesComponents.IsKnownClothesTexture(value, componentVariation.Texture))
			{
				dictionary[i switch
				{
					2 => 9, 
					1 => ClothesComponents.IsTopDown(value) ? 6 : 5, 
					0 => 0, 
					_ => 13, 
				}] = $"{componentVariation.Drawable}_{componentVariation.Texture}_{gender}";
			}
		}
		return dictionary;
	}

	public static async Task CompleteAppearanceSaveAsync(AppearanceSaveContext context, PlayerCustomization selected, IReadOnlyDictionary<int, string> clothes, CancellationToken ct)
	{
		(bool Committed, bool OutcomeKnown, int TraceCoins, int RubleCoins) outcome = (Committed: false, OutcomeKnown: true, TraceCoins: -1, RubleCoins: -1);
		try
		{
			using CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct);
			using (SqlExecutionScope.Enter(budget.Token))
			{
				bool gender = selected.Gender == 0;
				bool genderChanged = context.OldGender != gender;
				IReadOnlyList<int> readOnlyList = ((!genderChanged) ? Array.Empty<int>() : (await InventoryDomainService.ReadGenderChangeBackpackIdsAsync(context.Uuid, budget.Token).ConfigureAwait(continueOnCapturedContext: false)));
				IReadOnlyList<int> backpacks = readOnlyList;
				context.InventoryPayload = (genderChanged ? JsonConvert.SerializeObject(new
				{
					OldGender = context.OldGender,
					Gender = gender,
					Clothes = clothes.OrderBy((KeyValuePair<int, string> item) => item.Key).ToArray(),
					Backpacks = backpacks.OrderBy((int id) => id).ToArray()
				}) : null);
				await InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys(new string[1] { $"char_{context.Uuid}" }.Concat(backpacks.Select((int id) => $"backpack_{id}")).ToArray()), (CancellationToken token) => EconomyWriteCoordinator.RunAsync(new string[2]
				{
					"account:" + context.AccountId,
					EconomyWriteCoordinator.Character(context.Uuid)
				}, () => NeptuneEvo.Character.Cases.Repository.RunExclusiveAsync(context.Uuid, async () =>
				{
					context.SaveGeneration = PlayerSaveCoordinator.Begin(context.Uuid);
					await PlayerSaveCoordinator.RunAsync(context.Uuid, context.SaveGeneration, async (CancellationToken saveToken) =>
					{
						AppearanceSaveContext appearanceSaveContext = context;
						appearanceSaveContext.Snapshot = await Trigger.RunOnMainThreadAsync(() => (!context.IsCurrent()) ? null : NeptuneEvo.Character.Save.Repository.Capture(context.Buyer.Player, Customization.Capture(selected, context.Uuid, updateCreate: true), new Vector3(-1039.687, -2741.4824, 20.169268)), saveToken, "CompleteAppearanceSaveAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\Creator\\CreatorManager.Appearance.cs", 260).ConfigureAwait(continueOnCapturedContext: false);
						if (context.Snapshot == null)
						{
							throw new InvalidOperationException("Appearance save source changed");
						}
						saveToken.ThrowIfCancellationRequested();
						Volatile.Write(ref context.SqlStarted, 1);
						await using ServerBD db = ServerDb.OpenMain();
						(bool, bool, int, int) tuple = await NeptuneEvo.Character.Save.Repository.SaveAppearanceSqlAsync(db, context.AccountId, context.OperationId, context.Snapshot, context.Paid, saveToken, genderChanged ? ((Func<MySqlConnection, MySqlTransaction, CancellationToken, Task<List<ItemLedger.MutationSnap>>>)((MySqlConnection connection, MySqlTransaction transaction, CancellationToken cancellation) => InventoryDomainService.ChangeGenderInTransactionAsync(connection, transaction, context.Uuid, context.OldGender, gender, clothes, backpacks))) : null, context.InventoryPayload).ConfigureAwait(continueOnCapturedContext: false);
						outcome = tuple;
						Volatile.Write(ref context.SqlFinished, 1);
						if (!outcome.Committed)
						{
							throw new InvalidOperationException("Appearance save not committed");
						}
					}, token, 30000, context.OperationId, null, 0).ConfigureAwait(continueOnCapturedContext: false);
					return true;
				}, token), 5000, token), budget.Token, "appearance:" + context.OperationId).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (Exception ex)
		{
			Log.Write($"Appearance save account={context.AccountId} uuid={context.Uuid}: {ex.GetType().Name}");
		}
		if (Volatile.Read(in context.SqlStarted) != 0 && Volatile.Read(in context.SqlFinished) == 0 && !outcome.Committed)
		{
			outcome.OutcomeKnown = false;
		}
		if (outcome.Committed)
		{
			Volatile.Write(ref context.Committed, 1);
			PlayerSaveCoordinator.ConfirmAppearanceCommit(context.Uuid, context.OperationId, context.SaveGeneration);
		}
		Volatile.Write(ref context.Ready, 1);
		if (outcome.OutcomeKnown && !outcome.Committed)
		{
			RejectAppearanceSave(context, "Не удалось сохранить внешность. Проверьте баланс и попробуйте ещё раз.");
		}
		else if (outcome.Committed)
		{
			await EconomyEffects.DispatchCommittedSafeAsync("appearance:projection:" + context.OperationId).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static async Task<bool> RetryAppearanceAsync(AppearanceSaveContext context, CancellationToken ct)
	{
		if (Volatile.Read(in context.Terminal) != 0)
		{
			return true;
		}
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget(ct, 10000);
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				string failure = Volatile.Read(in context.FailureMessage);
				if (failure != null && Volatile.Read(in context.Committed) == 0)
				{
					await Trigger.RunOnMainThreadAsync(() =>
					{
						ApplyAppearanceRejection(context, failure);
					}, budget.Token, "RetryAppearanceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\Creator\\CreatorManager.Appearance.cs", 316).ConfigureAwait(continueOnCapturedContext: false);
					return Volatile.Read(in context.Terminal) != 0;
				}
				if (Volatile.Read(in context.Ready) == 0 || context.Snapshot == null)
				{
					return false;
				}
				if (Volatile.Read(in context.Committed) == 0)
				{
					(bool, bool, int, int) tuple = await EconomyWriteCoordinator.RunAsync(new string[2]
					{
						"account:" + context.AccountId,
						EconomyWriteCoordinator.Character(context.Uuid)
					}, async () =>
					{
						(bool Committed, bool OutcomeKnown, int TraceCoins, int RubleCoins) result;
						await using (ServerBD db = ServerDb.OpenMain())
						{
							result = await NeptuneEvo.Character.Save.Repository.ResolveAppearanceSqlAsync(db, context.AccountId, context.OperationId, context.Snapshot, context.Paid, budget.Token, context.InventoryPayload).ConfigureAwait(continueOnCapturedContext: false);
						}
						return result;
					}, 5000, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
					if (!tuple.Item2)
					{
						return false;
					}
					if (!tuple.Item1)
					{
						RejectAppearanceSave(context, "Внешность не сохранена. Попробуйте ещё раз.");
						return false;
					}
					Volatile.Write(ref context.Committed, 1);
					PlayerSaveCoordinator.ConfirmAppearanceCommit(context.Uuid, context.OperationId, context.SaveGeneration);
				}
				await EconomyEffects.DispatchCommittedByEffectKeyAsync("appearance:projection:" + context.OperationId).ConfigureAwait(continueOnCapturedContext: false);
				return Volatile.Read(in context.Terminal) != 0;
			}
		}
		finally
		{
			if (budget != null)
			{
				((IDisposable)budget).Dispose();
			}
		}
	}

	private static async Task ProjectAppearanceAsync(string? json)
	{
		AppearanceProjection projection = JsonConvert.DeserializeObject<AppearanceProjection>(json ?? "") ?? throw new ArgumentException("Appearance projection missing");
		if (!Guid.TryParseExact(projection.OperationId, "N", out var _) || projection.Uuid <= 0 || projection.AccountId <= 0 || projection.AccountId > int.MaxValue || projection.Snaps == null)
		{
			throw new ArgumentException("Invalid appearance projection identity");
		}
		CancellationTokenSource budget = SqlExecutionScope.CreateBudget();
		try
		{
			using (SqlExecutionScope.Enter(budget.Token))
			{
				AppearanceSaves.TryGetValue(projection.OperationId, out AppearanceSaveContext context);
				if (context != null)
				{
					Volatile.Write(ref context.Committed, 1);
					PlayerSaveCoordinator.ConfirmAppearanceCommit(context.Uuid, context.OperationId, context.SaveGeneration);
				}
				StorefrontPurchases.Buyer publication = null;
				await InventoryWriteChannel.RunAsync(InventoryWriteChannel.OrderedBagKeys(projection.Snaps.Select((ItemLedger.MutationSnap snap) => snap.DataId).Append($"char_{projection.Uuid}").ToArray()), async (CancellationToken inventoryToken) =>
				{
					await InventoryDomainService.ProjectAppearanceItemsAsync(projection.Snaps, inventoryToken).ConfigureAwait(continueOnCapturedContext: false);
					await EconomyWriteCoordinator.RunAsync(new string[2]
					{
						"account:" + projection.AccountId,
						EconomyWriteCoordinator.Character(projection.Uuid)
					}, async () =>
					{
						StorefrontPurchases.Buyer recipient = await Trigger.RunOnMainThreadAsync(() =>
						{
							ExtPlayer playerByUUID = Main.GetPlayerByUUID(projection.Uuid);
							if (playerByUUID == null)
							{
								return (StorefrontPurchases.Buyer)null;
							}
							StorefrontPurchases.Buyer buyer = new StorefrontPurchases.Buyer(playerByUUID);
							return (!buyer.IsCurrent() || buyer.Account.AccountId != projection.AccountId) ? null : buyer;
						}, budget.Token, "ProjectAppearanceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\Creator\\CreatorManager.Appearance.cs", 368).ConfigureAwait(continueOnCapturedContext: false);
						await using MySqlConnection connection = new MySqlConnection(MySQL.GetMainConnectionString());
						await connection.OpenAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false);
						await using MySqlCommand command = new MySqlCommand("SELECT c.gender,k.gender,k.parents,k.features,k.appearance,k.hair,k.eyec,k.tattoos,a.TraceCoins,a.RubleCoins FROM characters c JOIN customization k ON k.uuid=c.uuid JOIN accounts a ON a.id=@a WHERE c.uuid=@u AND (a.character1=@u OR a.character2=@u OR a.character3=@u)", connection);
						command.Parameters.AddWithValue("@a", projection.AccountId);
						command.Parameters.AddWithValue("@u", projection.Uuid);
						bool gender;
						PlayerCustomization custom;
						int traceCoins;
						int rubleCoins;
						await using (MySqlDataReader reader = await command.ExecuteReaderAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false))
						{
							if (!(await reader.ReadAsync(budget.Token).ConfigureAwait(continueOnCapturedContext: false)))
							{
								throw new InvalidOperationException("Appearance projection recipient missing");
							}
							gender = reader.GetSByte(0) != 0;
							custom = new PlayerCustomization
							{
								Gender = reader.GetSByte(1),
								Parents = JsonConvert.DeserializeObject<ParentData>(reader.GetString(2)),
								Features = (JsonConvert.DeserializeObject<float[]>(reader.GetString(3)) ?? throw new InvalidOperationException("Appearance features missing")),
								Appearance = (JsonConvert.DeserializeObject<AppearanceItem[]>(reader.GetString(4)) ?? throw new InvalidOperationException("Appearance overlays missing")),
								Hair = JsonConvert.DeserializeObject<HairData>(reader.GetString(5)),
								EyeColor = reader.GetInt32(6),
								Tattoos = (JsonConvert.DeserializeObject<Dictionary<int, List<Tattoo>>>(reader.GetString(7)) ?? new Dictionary<int, List<Tattoo>>())
							};
							traceCoins = reader.GetInt32(8);
							rubleCoins = reader.GetInt32(9);
						}
						if (custom.Gender < 0 || custom.Gender > 1 || gender != (custom.Gender == 0))
						{
							throw new InvalidOperationException("Appearance projection gender mismatch");
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (recipient != null && recipient.IsCurrent() && recipient.Character.UUID == projection.Uuid && recipient.Account.AccountId == projection.AccountId)
							{
								CreatorData creatorData = recipient.Session.CreatorData;
								bool flag3 = context != null && context.IsCurrent() && (object)context.Buyer.Player == recipient.Player;
								if ((!creatorData.Completing || string.Equals(creatorData.OperationId, projection.OperationId, StringComparison.Ordinal)) && (flag3 || recipient.Character.Gender != gender || !recipient.Character.IsSpawned))
								{
									if (!NeptuneEvo.Chars.Repository.IsLocationReady($"char_{projection.Uuid}"))
									{
										throw new EconomyEffectDeferredException("Appearance wardrobe not loaded");
									}
									recipient.Character.Gender = gender;
									recipient.Player.SetCustomization(custom);
									ClientEvents.client_charStore_Gender(recipient.Player, gender);
									recipient.Player.SetDefaultSkin();
									ClothesComponents.ClearClothes(recipient.Player, gender);
									NeptuneEvo.Chars.Repository.ApplyAccessoriesVisuals(recipient.Player, gender, isUpdateClothes: true, persistArmorNormalization: false);
								}
								if (!BodyArmorCatalog.IsBodyArmor(NeptuneEvo.Chars.Repository.GetItemData(recipient.Player, "accessories", 7).ItemId) && projection.Snaps.Any((ItemLedger.MutationSnap snap) => snap.Deleted && snap.DataId == $"char_{projection.Uuid}" && snap.Location == "accessories" && snap.SlotId == 7 && BodyArmorCatalog.IsBodyArmor((ItemId)snap.ItemId)))
								{
									recipient.Character.Armor = 0;
									recipient.Session.ArmorHealth = -1;
									AnticheatTac.SetPlayerArmor(recipient.Player, 0);
								}
								recipient.Account.TraceCoins = traceCoins;
								recipient.Account.RubleCoins = rubleCoins;
								publication = recipient;
							}
						}, budget.Token, "ProjectAppearanceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\Creator\\CreatorManager.Appearance.cs", 406).ConfigureAwait(continueOnCapturedContext: false);
					}, 5000, inventoryToken).ConfigureAwait(continueOnCapturedContext: false);
					return true;
				}, budget.Token).ConfigureAwait(continueOnCapturedContext: false);
				bool flag = publication != null;
				if (flag)
				{
					bool flag2 = !(await CurrencyHudReceipts.PublishAsync(publication.Player, rubles: false, budget.Token, publication.Generation, publication.Account, publication.Session).ConfigureAwait(continueOnCapturedContext: false));
					if (!flag2)
					{
						flag2 = !(await CurrencyHudReceipts.PublishAsync(publication.Player, rubles: true, budget.Token, publication.Generation, publication.Account, publication.Session).ConfigureAwait(continueOnCapturedContext: false));
					}
					flag = flag2;
				}
				if (flag)
				{
					throw new EconomyEffectDeferredException("Appearance balance publication unconfirmed");
				}
				if (context == null)
				{
					return;
				}
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (Volatile.Read(in context.Terminal) == 0)
					{
						if (context.IsCurrent())
						{
							ExtPlayer player = context.Buyer.Player;
							Vector3 vector = new Vector3(-1039.687, -2741.4824, 20.169268);
							context.Buyer.Character.SpawnPos = vector;
							context.Buyer.Character.CurPosition = vector;
							if (context.Legacy)
							{
								ClientEvents.client_charcreate_close(player);
							}
							else
							{
								ClientEvents.client_creator_close(player);
							}
							context.Buyer.Session.CreatorData = new CreatorData();
							Main.ClientEvent_Spawn(player, "last");
						}
						FinishAppearanceSave(context);
					}
				}, budget.Token, "ProjectAppearanceAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\Creator\\CreatorManager.Appearance.cs", 449).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		finally
		{
			if (budget != null)
			{
				((IDisposable)budget).Dispose();
			}
		}
	}

	public static bool SendCreator(ExtPlayer player, bool isFirst)
	{
		if (!Trigger.IsOnMainThread)
		{
			return Trigger.RunOnMainThreadAsync(() => SendCreator(player, isFirst), "SendCreator", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\Creator\\CreatorManager.cs", 35).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter()
				.GetResult();
		}
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			if (sessionData.CreatorData.Inside || sessionData.CreatorData.Completing)
			{
				return false;
			}
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			int num = accountData.Chars.IndexOf(characterData.UUID);
			if (num == -1)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка отправки в меню кастомизации", 3000);
				return false;
			}
			PlayerCustomization playerCustomization = player.GetCustomization();
			if (playerCustomization == null)
			{
				playerCustomization = new PlayerCustomization();
				Log.Write($"SendCreator recovery uuid={characterData.UUID} IsCreate=false");
			}
			CreatorData creatorData = (sessionData.CreatorData = new CreatorData
			{
				Inside = true,
				Changed = true,
				IsCreate = (player.GetCustomization() != null && sessionData.CreatorData.IsCreate),
				Tattoos = (playerCustomization.Tattoos ?? new Dictionary<int, List<Tattoo>>())
			});
			try
			{
				if (player.IsInVehicle)
				{
					player.WarpOutOfVehicle();
				}
				TeleportDetectMonitor.ChangeDimensionArmed(player, (uint)(player.Value + 1));
				TeleportDetectMonitor.SetEntityPositionWithReset(player, new Vector3(-760.47f, 314.92f, 217.05f), skipVoiceReset: false, 48f);
				TeleportDetectMonitor.ResetAfterServerTeleport(player);
				TeleportDetectMonitor.ExtendUiTeleportWatchSilence(player);
				ClientEvents.client_creator_open(player, isFirst, characterData.FirstName, characterData.LastName, num);
				return true;
			}
			catch (Exception ex)
			{
				if (sessionData.CreatorData == creatorData)
				{
					sessionData.CreatorData = new CreatorData();
				}
				Log.Write("SendCreator: " + ex.ToString());
				return false;
			}
		}
		catch (Exception ex2)
		{
			Log.Write("SendCreator: " + ex2.ToString());
			return false;
		}
	}

	[CustomEvent("server.creator.cancel")]
	public void OnCancel(ExtPlayer player)
	{
		try
		{
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Войдите ещё раз.", 4000);
			}
			else if (!sessionData.CreatorData.Inside)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выйти из редактора. Попробуйте ещё раз.", 4000);
			}
			else
			{
				if (sessionData.CreatorData.Completing)
				{
					return;
				}
				AccountData sourceAccount = player.GetAccountData();
				CharacterData sourceCharacter = player.GetCharacterData();
				int sourceUuid = sourceCharacter?.UUID ?? 0;
				CreatorData canceledCreator = new CreatorData();
				sessionData.CreatorData = canceledCreator;
				int cancelPlayerId = player.Value;
				int cancelGen = sessionData.SessionGeneration;
				Trigger.SetMainTask(() =>
				{
					try
					{
						if (Trigger.TryResolvePlayer(cancelPlayerId, cancelGen, requireGeneration: true, out ExtPlayer player2) && (object)player2 == player && player2.SessionData == sessionData && player2.AccountData == sourceAccount && player2.CharacterData == sourceCharacter && (player2.CharacterData?.UUID ?? 0) == sourceUuid && sessionData.CreatorData == canceledCreator)
						{
							ClientEvents.client_creator_close(player2);
							Main.ClientEvent_Spawn(player2, "last");
						}
					}
					catch (Exception ex2)
					{
						Log.Write("OnCancel.spawn: " + ex2.ToString());
						if (Trigger.TryResolvePlayer(cancelPlayerId, cancelGen, requireGeneration: true, out ExtPlayer player3))
						{
							Notify.Send(player3, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выйти из редактора. Попробуйте ещё раз.", 4000);
						}
					}
				}, "OnCancel", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\Creator\\CreatorManager.cs", 128);
			}
		}
		catch (Exception ex)
		{
			Log.Write("OnCancel: " + ex.ToString());
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось выйти из редактора. Попробуйте ещё раз.", 4000);
		}
	}

	[CustomEvent("server.creator.ready")]
	public void OnCreate(ExtPlayer player, string payload)
	{
		if (!InboundArgs.server_creator_readyArgs.TryParse(new object[1] { payload }, out var dto, out var error))
		{
			Log.Write("OnCreate parse: " + error);
			AppearanceInputError(player, "Не удалось прочитать данные персонажа");
			return;
		}
		payload = dto.A0;
		CreatorReadyPayload creatorReadyPayload;
		try
		{
			creatorReadyPayload = JsonConvert.DeserializeObject<CreatorReadyPayload>(payload);
		}
		catch (Exception ex)
		{
			Log.Write("OnCreate json: " + ex);
			AppearanceInputError(player, "Не удалось прочитать данные персонажа");
			return;
		}
		if (creatorReadyPayload == null)
		{
			Log.Write("OnCreate json: empty");
			AppearanceInputError(player, "Не удалось прочитать данные персонажа");
			return;
		}
		int slot = creatorReadyPayload.Slot;
		string name = creatorReadyPayload.Name ?? "";
		string surname = creatorReadyPayload.Surname ?? "";
		int genderId = creatorReadyPayload.GenderId;
		int mother = creatorReadyPayload.Mother;
		int father = creatorReadyPayload.Father;
		float similarity = creatorReadyPayload.Similarity;
		float skinSimilarity = creatorReadyPayload.SkinSimilarity;
		int hair = creatorReadyPayload.Hair;
		int hairColor1 = creatorReadyPayload.HairColor1;
		int hairColor2 = creatorReadyPayload.HairColor2;
		int eyeColor = creatorReadyPayload.EyeColor;
		List<OverlayData> overlays = creatorReadyPayload.Overlay;
		float[] featureData = creatorReadyPayload.FaceFeatureParams;
		Dictionary<string, NeptuneEvo.World.Creator.Classes.ClothesData> clothesData = creatorReadyPayload.Clothes;
		AccountData accountData = player.GetAccountData();
		SessionData sessionData = player.GetSessionData();
		int sourcePlayerId = player.Value;
		int sourceGeneration = sessionData?.SessionGeneration ?? 0;
		CharacterData characterData = player.GetCharacterData();
		if (accountData == null || sessionData == null)
		{
			return;
		}
		CharacterData sourceCharacter = characterData;
		CreatorData sourceCreator = sessionData.CreatorData;
		bool isChangingFlow = sourceCreator.Changed;
		string sourceCustomization = (isChangingFlow ? JsonConvert.SerializeObject(player.GetCustomization()) : null);
		string sourceTattoos = (isChangingFlow ? JsonConvert.SerializeObject(sourceCreator.Tattoos) : null);
		AppearanceSaveContext appearanceSave = (isChangingFlow ? BeginAppearanceSave(player, legacy: false) : null);
		if (isChangingFlow && appearanceSave == null)
		{
			return;
		}
		Func<ExtPlayer, CancellationToken, Task> createTask = async (ExtPlayer queuedPlayer, CancellationToken ct) =>
		{
			bool appearanceSubmitted = false;
			try
			{
				if ((object)queuedPlayer == player && player.SessionData == sessionData && player.AccountData == accountData && player.CharacterData == sourceCharacter && sessionData.CreatorData == sourceCreator && sessionData.IsConnect && sessionData.SessionGeneration == sourceGeneration)
				{
					if (accountData == null)
					{
						Log.Write("OnCreate: accountData is null");
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректное состояние игрока, Перезайдите на сервер", 3000);
					}
					else if (sessionData == null)
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Некорректное состояние игрока, Перезайдите на сервер", 3000);
					}
					else if (slot < 0 || slot > 2)
					{
						Fail("Некорректный слот персонажа");
					}
					else if (!isChangingFlow && (!NameRegex.IsMatch(name) || !NameRegex.IsMatch(surname)))
					{
						Fail("Недопустимые символы в имени или фамилии (разрешены только буквы, пробелы, дефисы)");
					}
					else if (genderId < 0 || genderId > 1)
					{
						Fail("Некорректный пол персонажа");
					}
					else if (mother < 0 || mother > 45 || father < 0 || father > 45)
					{
						Fail("Некорректные параметры родителей");
					}
					else if (!float.IsFinite(similarity) || !float.IsFinite(skinSimilarity) || similarity < 0f || similarity > 1f || skinSimilarity < 0f || skinSimilarity > 1f)
					{
						Fail("Некорректные параметры схожести");
					}
					else if (hairColor1 < 0 || hairColor1 > 63 || hairColor2 < 0 || hairColor2 > 63)
					{
						Fail("Некорректный цвет волос");
					}
					else if (eyeColor < 0 || eyeColor > 31)
					{
						Fail("Некорректный цвет глаз");
					}
					else if (overlays == null || overlays.Count < 10 || overlays.Count > 13 || overlays.Any((OverlayData value) => value == null || !float.IsFinite(value.Opacity)) || featureData == null || featureData.Length != 20 || featureData.Any((float value) => !float.IsFinite(value)) || clothesData == null)
					{
						Fail("Ошибка в данных кастомизации");
					}
					else
					{
						bool isChanging = isChangingFlow;
						bool isFirstCharacter = !isChanging && accountData.Chars.All((int characterId) => characterId < 0);
						PlayerCustomization custom = (isChanging ? (JsonConvert.DeserializeObject<PlayerCustomization>(sourceCustomization ?? "null") ?? new PlayerCustomization()) : new PlayerCustomization());
						if (!isChanging && (accountData.Chars[slot] > 0 || accountData.Chars[slot] == -2))
						{
							Fail("Слот занят!");
						}
						else if (player.SessionData == sessionData && player.AccountData == accountData && player.CharacterData == characterData && sessionData.IsConnect && sessionData.SessionGeneration == sourceGeneration)
						{
							if (isChanging && characterData == null)
							{
								Fail(isChanging ? "Персонаж не найден" : "Ошибка создания персонажа");
							}
							else
							{
								bool gender = genderId == 0;
								bool genderChanged = !isChanging || characterData.Gender != gender;
								custom.Gender = genderId;
								if (custom.Parents == null)
								{
									custom.Parents = new ParentData(0, 0, 1f, 1f);
								}
								if (custom.Hair == null)
								{
									custom.Hair = new HairData(0, 0, 0);
								}
								custom.Parents.Father = father;
								custom.Parents.Mother = mother;
								custom.Parents.Similarity = similarity;
								custom.Parents.SkinSimilarity = skinSimilarity;
								custom.Features = featureData;
								custom.Appearance = overlays.Select((OverlayData x) => new AppearanceItem(x.Index, x.Opacity, x.Color1)).ToArray();
								custom.Hair.Hair = hair;
								custom.Hair.Color = hairColor1;
								custom.Hair.HighlightColor = hairColor2;
								custom.EyeColor = eyeColor;
								if (!genderChanged & isChanging)
								{
									custom.Tattoos = JsonConvert.DeserializeObject<Dictionary<int, List<Tattoo>>>(sourceTattoos ?? "{}") ?? new Dictionary<int, List<Tattoo>>();
								}
								if (isChanging)
								{
									Dictionary<int, string> clothes = BuildAppearanceClothes(clothesData, gender);
									appearanceSubmitted = true;
									await CompleteAppearanceSaveAsync(appearanceSave, custom, clothes, ct).ConfigureAwait(continueOnCapturedContext: false);
								}
								else
								{
									if (!isChanging)
									{
										int result = await NeptuneEvo.Character.Create.Repository.Create(player, name, surname, slot, custom, sessionData, accountData, sourceCharacter, ct).ConfigureAwait(continueOnCapturedContext: false);
										if (result == -1)
										{
											return;
										}
										characterData = await Trigger.RunOnMainThreadAsync(() =>
										{
											if (Trigger.TryResolvePlayer(sourcePlayerId, sourceGeneration, requireGeneration: true, out ExtPlayer player2) && (object)player2 == player && player2.SessionData == sessionData && player2.AccountData == accountData && sessionData.CreatorData == sourceCreator)
											{
												CharacterData? characterData2 = player2.CharacterData;
												if (characterData2 != null && characterData2.UUID == result)
												{
													return player2.CharacterData;
												}
											}
											return (CharacterData)null;
										}, ct, "OnCreate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\Creator\\CreatorManager.cs", 383).ConfigureAwait(continueOnCapturedContext: false);
										if (characterData == null)
										{
											return;
										}
									}
									if (characterData != null)
									{
										int createPlayerId = player.Value;
										int createGen = sourceGeneration;
										if (await Trigger.RunOnMainThreadAsync(() =>
										{
											if (!Trigger.TryResolvePlayer(createPlayerId, createGen, requireGeneration: true, out ExtPlayer live) || (object)live != player || live.SessionData != sessionData || live.AccountData != accountData || live.CharacterData != characterData || live.Customization != custom || sessionData.CreatorData != sourceCreator)
											{
												return false;
											}
											ClientEvents.client_charStore_Gender(live, gender);
											live.SetDefaultSkin();
											ApplyCreatorClothes();
											ClientEvents.client_creator_close(live);
											if (!isChanging)
											{
												sessionData.LoggedIn = true;
												Main.HelloText(live);
												Trigger.SendToAdmins(1, LangFunc.GetText(LangType.Ru, DataName.NewChar, live.Name, live.Value), 0);
												ClientEvents.client_OnOpenHelpMenu(live);
												characterData.CurPosition = characterData.SpawnPos;
											}
											else
											{
												characterData.SpawnPos = new Vector3(-1039.687, -2741.4824, 20.169268);
												characterData.CurPosition = characterData.SpawnPos;
											}
											sessionData.CreatorData = new CreatorData();
											Main.ClientEvent_Spawn(live, "last");
											if (isFirstCharacter && !accountData.StarterTcClaimed)
											{
												EventSys.SendCoolMsg(live, "Стартовый бонус", "Добро пожаловать!", "Вы получили $" + Wallet.Format(Main.MoneySettings.CreateCharMoney) + " наличными. " + Wallet.Format(30000) + " TC будут начислены после прохождения стартовой квестовой линии.", "", 15000);
											}
											return true;
											void ApplyCreatorClothes()
											{
												if (!isChanging | genderChanged)
												{
													foreach (KeyValuePair<string, NeptuneEvo.World.Creator.Classes.ClothesData> item in clothesData)
													{
														if (item.Value != null && item.Value.Drawable != -1)
														{
															ClothesComponent clothesComponent = ((item.Key == "tops") ? ClothesComponent.Tops : ((item.Key == "legs") ? ClothesComponent.Legs : ((item.Key == "shoes") ? ClothesComponent.Shoes : ClothesComponent.None)));
															int num;
															if (item.Key == "tops")
															{
																num = 11;
															}
															else if (item.Key == "legs")
															{
																num = 4;
															}
															else
															{
																num = ((item.Key == "shoes") ? 6 : (-1));
															}
															if (clothesComponent != ClothesComponent.None && item.Value.Component == num && ((!gender) ? ((!(item.Key == "tops")) ? ((!(item.Key == "legs")) ? new string[3] { "3:0", "13:3", "5:0" } : new string[3] { "4:3", "12:8", "14:1" }) : new string[3] { "1:1", "2:7", "3:1" }) : ((!(item.Key == "tops")) ? ((!(item.Key == "legs")) ? new string[3] { "9:2", "35:0", "6:0" } : new string[3] { "43:1", "5:2", "5:0" }) : new string[3] { "32:2", "2:0", "22:1" })).Contains($"{item.Value.Drawable}:{item.Value.Texture}") && ClothesComponents.TryGetClothesMap(gender, clothesComponent, out ConcurrentDictionary<int, NeptuneEvo.Chars.ClothesData> map))
															{
																List<KeyValuePair<int, NeptuneEvo.Chars.ClothesData>> list = (from x in map
																	where x.Value.Variation == item.Value.Drawable && ClothesComponents.IsKnownClothesTexture(x.Value, item.Value.Texture)
																	orderby x.Key
																	select x).ToList();
																if (list.Count == 0)
																{
																	Log.Write($"Creator clothing unavailable component={clothesComponent} drawable={item.Value.Drawable} gender={gender}", nLog.Type.Warn);
																}
																else
																{
																	KeyValuePair<int, NeptuneEvo.Chars.ClothesData> keyValuePair = list[0];
																	int slotId;
																	if (item.Key == "tops")
																	{
																		slotId = (ClothesComponents.IsTopDown(keyValuePair.Value) ? 6 : 5);
																	}
																	else
																	{
																		slotId = ((item.Key == "legs") ? 9 : 13);
																	}
																	NeptuneEvo.Chars.Repository.ChangeAccessoriesItem(live, slotId, $"{keyValuePair.Key}_{item.Value.Texture}_{characterData.Gender}");
																}
															}
														}
													}
												}
											}
										}, ct, "OnCreate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\Creator\\CreatorManager.cs", 395).ConfigureAwait(continueOnCapturedContext: false))
										{
										}
									}
								}
							}
						}
					}
				}
			}
			catch (Exception ex2)
			{
				Log.Write("OnCreate: " + ex2.ToString());
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryResolvePlayer(sourcePlayerId, sourceGeneration, requireGeneration: true, out ExtPlayer player2) && (object)player2 == player && player2.SessionData == sessionData && player2.AccountData == accountData && player2.CharacterData == characterData)
					{
						Notify.Send(player2, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка обработки запроса", 3000);
					}
				}, "OnCreate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\Creator\\CreatorManager.cs", 485);
			}
			finally
			{
				if (appearanceSave != null && !appearanceSubmitted)
				{
					RejectAppearanceSave(appearanceSave, "Не удалось сохранить внешность. Попробуйте ещё раз.");
				}
			}
		};
		if (((appearanceSave != null) ? Trigger.SetDurabilityTask((CancellationToken token) => createTask(player, token), "appearance:" + appearanceSave.OperationId, sourcePlayerId, default, 0, TaskQueueWorkPolicy.MustRun, "OnCreate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\Creator\\CreatorManager.cs", 500) : Trigger.SetPlayerDefaultTask(player, createTask, sessionData.LifecycleToken, 0, TaskQueueWorkPolicy.ExecuteAll, "OnCreate", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\World\\Creator\\CreatorManager.cs", 502)) != TaskQueueAdmitResult.Accepted)
		{
			Log.Write("CreatorManager admit rejected");
			if (appearanceSave != null)
			{
				RejectAppearanceSave(appearanceSave, "Сервис перегружен, попробуйте ещё раз");
			}
		}
		void Fail(string msg, int ms = 3000)
		{
			try
			{
				if (player.SessionData == sessionData && player.AccountData == accountData && player.CharacterData == characterData && sessionData.IsConnect && sessionData.SessionGeneration == sourceGeneration && sessionData.CreatorData == sourceCreator)
				{
					if (isChangingFlow)
					{
						RejectAppearanceSave(appearanceSave, msg);
					}
					else
					{
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, msg, ms);
					}
				}
			}
			catch (Exception ex2)
			{
				Log.Write("OnCreate.Fail: " + ex2.ToString());
			}
		}
	}
}
