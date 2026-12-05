using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTANetworkAPI;
using MySqlConnector;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Chars;
using NeptuneEvo.Chars.Models;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Events.HeliCrash.Models;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Inventory;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Events.HeliCrash;

public class Repository
{
	private static List<HeliCords> Cords = new List<HeliCords>
	{
		new HeliCords("Pacific Bluffs", new Vector3(-2219.26855, 113.428825, 159.576553), new Vector3(-4.92, 12.4, -0.87), new Vector3[3]
		{
			new Vector3(-2210.06641, 113.37027, 161.878754),
			new Vector3(-2219.11133, 94.99838, 157.797379),
			new Vector3(-2230.553, 106.5631, 157.4491)
		}, new Vector3[3]
		{
			new Vector3(12.65, 4.25, -93.45),
			new Vector3(-12.12, 8.13, -2.49),
			new Vector3(-11.45, -4.2, 81.36)
		}),
		new HeliCords("VineWood Hills", new Vector3(-1263.03662, 1142.36719, 280.522), new Vector3(-0.27, 8.07, 0.15), new Vector3[3]
		{
			new Vector3(-1275.26941, 1141.41138, 280.544037),
			new Vector3(-1261.62476, 1126.43945, 276.4463),
			new Vector3(-1249.79041, 1148.19873, 281.681061)
		}, new Vector3[3]
		{
			new Vector3(4.38, -9.66, -92.18),
			new Vector3(-20.54, -15.68, -0.08),
			new Vector3(4.45, -9.29, 80.21)
		}),
		new HeliCords("VineWood Hills", new Vector3(427.456573, 1467.124, 335.605652), new Vector3(14.29, 10.41, 2.26), new Vector3[3]
		{
			new Vector3(414.8403, 1466.51758, 333.894867),
			new Vector3(428.476685, 1450.70569, 333.4321),
			new Vector3(443.601624, 1468.78149, 338.3224)
		}, new Vector3[3]
		{
			new Vector3(4.38, -2.94, -92.18),
			new Vector3(-15.67, -1.9, -0.45),
			new Vector3(-7.11, 4.9, 78.79)
		}),
		new HeliCords("Land Act DAM", new Vector3(1795.37866, -249.620255, 291.150543), new Vector3(0.48, 4.07, -0.25), new Vector3[3]
		{
			new Vector3(1782.42419, -250.06604, 291.0833),
			new Vector3(1795.90564, -233.938766, 286.6399),
			new Vector3(1807.67737, -246.777039, 292.33136)
		}, new Vector3[3]
		{
			new Vector3(4.38, -0.69, -92.18),
			new Vector3(30.0, 7.07, -2.03),
			new Vector3(-5.13, 4.02, 78.88)
		}),
		new HeliCords("Palomino Highlands", new Vector3(1912.22266, -1704.93311, 197.946442), new Vector3(-5.65, -1.9, -0.69), new Vector3[3]
		{
			new Vector3(1898.74365, -1705.46277, 195.517609),
			new Vector3(1902.80078, -1723.1062, 197.924942),
			new Vector3(1913.08093, -1690.19153, 199.007324)
		}, new Vector3[3]
		{
			new Vector3(16.74, -11.78, -93.66),
			new Vector3(4.18, 1.33, 30.52),
			new Vector3(-4.22, 11.08, 18.37)
		}),
		new HeliCords("Los Santos Airport", new Vector3(-1306.67957, -2515.31787, 12.7466946), new Vector3(0.0, 1.1, 135.97), new Vector3[3]
		{
			new Vector3(-1293.585, -2514.79761, 12.9408665),
			new Vector3(-1307.525, -2499.9585, 12.9418993),
			new Vector3(-1316.6803, -2526.281, 12.94414)
		}, new Vector3[3]
		{
			new Vector3(0f, 0f, -96f),
			new Vector3(0f, 0f, 0f),
			new Vector3(0f, 0f, 39f)
		})
	};

	public const float HeliCrashDomeRadius = 125f;

	private const int UnlockMilliseconds = 30000;

	private static HeliCrashPlan? _plan;

	private static HeliCords? _heliCords;

	private static HeliType _heliType;

	private static ExtObject? _heliObj;

	private static ExtObject? _wreck;

	private static ExtBlip? _blip;

	private static TextLabel? _label;

	private static string? _timer;

	private static readonly List<HeliBox> Boxes = new List<HeliBox>();

	private static bool _starting;

	private static bool _stopping;

	private static bool _spawned;

	private static bool _revealed;

	private static bool _warnedFive;

	private static bool _warnedOne;

	private static int _flightStage;

	private static string _lastInfo = "";

	private static string TypeName
	{
		get
		{
			if (_heliType != HeliType.Army)
			{
				if (_heliType != HeliType.Medical)
				{
					return "Технический груз";
				}
				return "Медицинский груз";
			}
			return "Военный груз";
		}
	}

	public static void OnResourceStart()
	{
		_starting = true;
		Background(async () =>
		{
			await HeliCrashStore.InitializeAsync().ConfigureAwait(continueOnCapturedContext: false);
			HeliCrashPlan plan = await HeliCrashStore.ReadAsync().ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				_starting = false;
				if (plan != null)
				{
					Activate(plan);
				}
			}, "OnResourceStart", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\HeliCrash\\Repository.cs", 145).ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	private static void Background(Func<Task> work)
	{
		if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
		{
			using (SqlExecutionScope.Enter(ct))
			{
				try
				{
					await work().ConfigureAwait(continueOnCapturedContext: false);
				}
				catch (Exception e)
				{
					NeptuneEvo.Debugs.Repository.Exception(e);
					await Trigger.RunOnMainThreadAsync(() =>
					{
						_starting = false;
						_stopping = false;
					}, "Background", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\HeliCrash\\Repository.cs", 162).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Background", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\HeliCrash\\Repository.cs", 155) != TaskQueueAdmitResult.Accepted)
		{
			_starting = false;
			_stopping = false;
			throw new InvalidOperationException("HeliCrash task admission rejected");
		}
	}

	public static bool IsHeliCrashActive()
	{
		if (!_starting)
		{
			return _plan != null;
		}
		return true;
	}

	public static Vector3? GetHeliCrashDomeCenter()
	{
		if (_plan == null || _stopping || !(DateTime.UtcNow >= _plan.CrashAt) || !(DateTime.UtcNow < _plan.EndsAt))
		{
			return null;
		}
		return _heliCords?.HeliPosition;
	}

	public static void Create()
	{
		Start(null, manual: false);
	}

	public static void Start(HeliType? type, bool manual)
	{
		if (IsHeliCrashActive() || (!manual && Main.ServerNumber != 0 && ServerTime.NowMsk.Hour < 8))
		{
			return;
		}
		_starting = true;
		int num = ThreadSafeRandom.Next(100);
		DateTime utcNow = DateTime.UtcNow;
		HeliCrashPlan plan = new HeliCrashPlan
		{
			Key = (manual ? ("manual:" + Guid.NewGuid().ToString("N")) : ("hour:" + ServerTime.NowMsk.ToString("yyyyMMddHH"))),
			Type = (((int?)type) ?? ((num < 40) ? 1 : ((num >= 80) ? 2 : 0))),
			Location = ThreadSafeRandom.Next(Cords.Count),
			CrashAt = utcNow.AddMinutes(5.0).AddSeconds(38.0),
			EndsAt = utcNow.AddMinutes(25.0).AddSeconds(38.0)
		};
		plan.Loot = HeliCrashLoot.Build((HeliType)plan.Type);
		Background(async () =>
		{
			HeliCrashPlan saved = await HeliCrashStore.CreateAsync(plan).ConfigureAwait(continueOnCapturedContext: false);
			await Trigger.RunOnMainThreadAsync(() =>
			{
				_starting = false;
				if (!saved.Complete && saved.EndsAt > DateTime.UtcNow)
				{
					Activate(saved);
				}
			}, "Start", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\HeliCrash\\Repository.cs", 199).ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	private static void Activate(HeliCrashPlan plan)
	{
		if (_plan != null || plan.Location < 0 || plan.Location >= Cords.Count || plan.Loot.Length != 3)
		{
			return;
		}
		_plan = plan;
		_heliCords = Cords[plan.Location];
		_heliType = (HeliType)plan.Type;
		_spawned = false;
		_revealed = false;
		_stopping = false;
		_warnedFive = false;
		_warnedOne = false;
		_flightStage = 0;
		_lastInfo = "";
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			OnPlayerSpawn(player);
		}
		if (DateTime.UtcNow < plan.CrashAt)
		{
			NAPI.Chat.SendChatMessageToAll("~o~[HeliCrash] " + TypeName + ": сигнал бедствия в районе " + _heliCords.Name + ". Область поиска отмечена на карте.");
		}
		_timer = Timers.Start("helicrashState", 1000, Tick, isnapitask: true);
		Tick();
	}

	public static void OnPlayerSpawn(ExtPlayer player)
	{
		if (_plan != null && _heliCords != null && player.Exists && !_stopping)
		{
			Vector3 heliPosition = _heliCords.HeliPosition;
			bool flag = DateTime.UtcNow >= _plan.CrashAt.AddMinutes(2.0);
			ClientEvents.client_helicrashZone_create(player, flag ? heliPosition.X : ((float)Math.Round(heliPosition.X / 500f) * 500f), flag ? heliPosition.Y : ((float)Math.Round(heliPosition.Y / 500f) * 500f), heliPosition.Z, flag ? 125 : 750, flag ? 1 : 3);
		}
	}

	private static void Tick()
	{
		HeliCrashPlan plan = _plan;
		if (plan == null || _heliCords == null || _stopping)
		{
			return;
		}
		DateTime utcNow = DateTime.UtcNow;
		if (utcNow >= plan.EndsAt)
		{
			Stop();
			return;
		}
		double totalSeconds = (plan.CrashAt - utcNow).TotalSeconds;
		if (!_spawned && totalSeconds <= 0.0)
		{
			SpawnObjects(plan);
		}
		else if (!_spawned && totalSeconds <= 38.0)
		{
			ObjectType objectType = ((totalSeconds > 13.0) ? ObjectType.Target : ((totalSeconds > 8.0) ? ObjectType.StartCrash : ObjectType.Explode));
			if (_heliObj == null || !_heliObj.Exists)
			{
				_heliObj = new ExtObject(NAPI.Object.CreateObject(NAPI.Util.GetHashKey("bkr_prop_meth_ammonia"), _heliCords.HeliPosition - new Vector3(0f, 0f, 10f), new Vector3(), 0, 0u).Handle);
			}
			if (_flightStage != (int)objectType)
			{
				_flightStage = (int)objectType;
				_heliObj.SetSharedData("HeliCrash", objectType);
			}
		}
		if (_spawned && !_revealed && utcNow >= plan.CrashAt.AddMinutes(2.0))
		{
			_revealed = true;
			Vector3 heliPosition = _heliCords.HeliPosition;
			_blip = (ExtBlip)NAPI.Blip.CreateBlip(753, heliPosition, 1f, 1, Main.StringToU16("HeliCrash: " + TypeName), byte.MaxValue, 0f, shortRange: false, 0, 0u);
			foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
			{
				OnPlayerSpawn(player);
			}
		}
		if (!_spawned)
		{
			return;
		}
		double totalMinutes = (plan.EndsAt - utcNow).TotalMinutes;
		if (!_warnedFive && totalMinutes <= 5.0)
		{
			_warnedFive = true;
			NAPI.Chat.SendChatMessageToAll("~o~[HeliCrash] До завершения события осталось 5 минут.");
		}
		if (!_warnedOne && totalMinutes <= 1.0)
		{
			_warnedOne = true;
			NAPI.Chat.SendChatMessageToAll("~o~[HeliCrash] До завершения события осталась 1 минута.");
		}
		foreach (HeliBox box in Boxes)
		{
			ExtPlayer isHack = box.IsHack;
			if (!(isHack != null) || box.Committing)
			{
				continue;
			}
			if (CanInteract(isHack, box) && isHack.GetSessionData()?.SessionGeneration == box.Generation && isHack.Health >= box.StartHealth && isHack.Armor >= box.StartArmor)
			{
				DateTime? dateTime = isHack.GetSessionData()?.LastCombatAt;
				DateTime startCombatAt = box.StartCombatAt;
				if (dateTime.HasValue && !(dateTime.GetValueOrDefault() != startCombatAt) && isHack.GetSessionData()?.DeathData.DeathEpoch == box.DeathEpoch)
				{
					continue;
				}
			}
			KeyClamp.ClearKeyClamp(isHack, ColShapeEnums.HeliCrash);
		}
		int num = 0;
		for (int i = 0; i < Boxes.Count; i++)
		{
			HeliBox heliBox = Boxes[i];
			bool flag = (plan.Opened & (1 << i)) != 0;
			int num2;
			if (flag)
			{
				num2 = (IsEmpty(i) ? 1 : 0);
				if (num2 != 0)
				{
					num++;
				}
			}
			else
			{
				num2 = 0;
			}
			string text;
			if (num2 != 0)
			{
				text = "Пуст";
			}
			else if (flag)
			{
				text = "Открыт";
			}
			else
			{
				text = ((heliBox.IsHack != null) ? "Вскрывается" : "Закрыт");
			}
			if (heliBox.Label != null && heliBox.Label.Exists)
			{
				heliBox.Label.Text = Main.StringToU16(BoxName(i) + "\n" + text);
			}
		}
		TimeSpan timeSpan = TimeSpan.FromSeconds(Math.Max(0.0, (plan.EndsAt - utcNow).TotalSeconds));
		if (_label != null && _label.Exists)
		{
			_label.Text = Main.StringToU16($"{TypeName} · {timeSpan.Minutes:00}:{timeSpan.Seconds:00} · контейнеры {num}/3");
		}
		string text2 = $"{TypeName}|{new DateTimeOffset(plan.EndsAt).ToUnixTimeMilliseconds()}|{num}";
		if (text2 != _lastInfo && _wreck != null && _wreck.Exists)
		{
			_lastInfo = text2;
			_wreck.SetSharedData("HeliCrashInfo", text2);
		}
		if (Boxes.Count == 3 && Boxes.All((HeliBox box) => box.Ready) && num == 3)
		{
			Stop();
		}
	}

	private static string BoxName(int index)
	{
		if (index == 2)
		{
			return "Материалы · 500 ед. · E: взять ящик";
		}
		return _heliType switch
		{
			HeliType.Army => (index == 0) ? "Оружие и патроны" : "Защита и снаряжение", 
			HeliType.Medical => (index == 0) ? "Перевязочные средства" : "Средства реанимации", 
			_ => (index == 0) ? "Ремонтные инструменты" : "Средства вскрытия", 
		};
	}

	private static bool IsEmpty(int index)
	{
		if (_plan == null || index >= Boxes.Count || !Boxes[index].Ready)
		{
			return false;
		}
		if (index == 2)
		{
			return (_plan.Claimed & 4) != 0;
		}
		string text = "helicrash_" + (index + 1);
		if (!NeptuneEvo.Chars.Repository.IsLocationReady(text))
		{
			return false;
		}
		if (NeptuneEvo.Chars.Repository.ItemsData.TryGetValue(text, out ConcurrentDictionary<string, ConcurrentDictionary<int, InventoryItemData>> value) && value != null && value.TryGetValue("helicrash", out var value2))
		{
			return value2.Values.All((InventoryItemData item) => item.ItemId == ItemId.Debug || item.Count <= 0);
		}
		return true;
	}

	private static void SpawnObjects(HeliCrashPlan plan)
	{
		_spawned = true;
		if (_heliObj != null && _heliObj.Exists)
		{
			_heliObj.Delete();
		}
		_heliObj = null;
		_wreck = new ExtObject(NAPI.Object.CreateObject(NAPI.Util.GetHashKey("p_crahsed_heli_s"), _heliCords.HeliPosition, _heliCords.HeliRotation, byte.MaxValue, 0u).Handle);
		_wreck.SetSharedData("HeliCrash", ObjectType.Heli);
		_label = NAPI.TextLabel.CreateTextLabel(Main.StringToU16(TypeName), _heliCords.HeliPosition + new Vector3(0.0, 0.0, 2.5), 80f, 0.4f, 0, new Color(255, 255, 255), entitySeethrough: false, 0u);
		for (int i = 0; i < 3; i++)
		{
			Vector3 vector = _heliCords.BoxPositions[i];
			HeliBox item = new HeliBox
			{
				Obj = new ExtObject(NAPI.Object.CreateObject(NAPI.Util.GetHashKey((i == 2) ? "prop_box_ammo03a" : ((_heliType == HeliType.Medical) ? "ex_prop_crate_med_sc" : "prop_box_ammo03a")), vector, _heliCords.BoxRotations[i], byte.MaxValue, 0u).Handle),
				Shape = CustomColShape.CreateCylinderColShape(vector, 2f, 3.5f, 0u, ColShapeEnums.HeliCrash, i + 1),
				Health = (((plan.Opened & (1 << i)) == 0) ? 30000 : 0),
				Label = NAPI.TextLabel.CreateTextLabel(Main.StringToU16(BoxName(i)), vector + new Vector3(0f, 0f, 1f), 12f, 0.3f, 0, new Color(255, 255, 255), entitySeethrough: false, 0u)
			};
			Boxes.Add(item);
		}
		Background(async () =>
		{
			for (int index = 0; index < 3; index++)
			{
				int slot = index;
				bool seeded = await WorldEventLoot.SeedAsync("helicrash:" + plan.Key + ":" + slot, "helicrash_" + (slot + 1), "helicrash", plan.Loot[slot], 12, () => Trigger.RunOnMainThreadAsync(() => _plan == plan && !_stopping, "SpawnObjects", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\HeliCrash\\Repository.cs", 336)).ConfigureAwait(continueOnCapturedContext: false);
				await Trigger.RunOnMainThreadAsync(() =>
				{
					if (seeded && _plan == plan && !_stopping && slot < Boxes.Count)
					{
						Boxes[slot].Ready = true;
					}
				}, "SpawnObjects", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\HeliCrash\\Repository.cs", 337).ConfigureAwait(continueOnCapturedContext: false);
			}
		});
	}

	private static bool CanInteract(ExtPlayer player, HeliBox box)
	{
		SessionData sessionData = player.GetSessionData();
		if (_plan != null && !_stopping && DateTime.UtcNow < _plan.EndsAt && box.Ready && player.Exists && player.Dimension == 0 && player.IsCharacterData() && player.Health > 0 && !player.IsInVehicle && sessionData != null && !sessionData.DeathData.InDeath && !sessionData.DeathData.IsDying && !sessionData.CuffedData.Cuffed && !sessionData.CuffedData.CuffedByCop && !sessionData.CuffedData.CuffedByMafia && !MaterialCarryService.HasCarry(player) && !WorkToolHandLogic.IsHandsBusy(player) && box.Obj != null && box.Obj.Exists)
		{
			return player.Position.DistanceTo(box.Obj.Position) <= 2.5f;
		}
		return false;
	}

	[Interaction(ColShapeEnums.HeliCrash, false, false)]
	public void OpenHeliCrash(ExtPlayer player, int index)
	{
		if (index < 1 || index > Boxes.Count || _plan == null)
		{
			return;
		}
		HeliBox box = Boxes[index - 1];
		if (!CanInteract(player, box) || box.Health != 0 || IsEmpty(index - 1))
		{
			return;
		}
		if (index == 3)
		{
			HeliCrashPlan plan = _plan;
			ItemId crate;
			if (_heliType == HeliType.Army)
			{
				crate = ItemId.WeaponMaterialCrate;
			}
			else
			{
				crate = ((_heliType == HeliType.Medical) ? ItemId.MedicalMaterialCrate : ItemId.TechnicalMaterialCrate);
			}
			MaterialCarryService.Acquire(player, crate, tagged: false, (bool success) =>
			{
				if (success && _plan == plan)
				{
					plan.Claimed |= 4;
				}
			}, 0, null, (MySqlConnection connection, MySqlTransaction tx) => HeliCrashStore.MarkAsync(connection, tx, plan.Key, 4, claim: true), (ExtPlayer live) => _plan == plan && CanInteract(live, box) && (plan.Claimed & 4) == 0);
		}
		else
		{
			NeptuneEvo.BattlePass.Repository.UpdateReward(player, 172);
			NeptuneEvo.Chars.Repository.LoadOtherItemsData(player, "helicrash", index.ToString(), 12);
		}
	}

	[Interaction(ColShapeEnums.HeliCrash, true, false)]
	public void InHeliCrash(ExtPlayer player, int index)
	{
		if (index >= 1 && index <= Boxes.Count)
		{
			if (Boxes[index - 1].Health == 0)
			{
				CustomColShape.SetColShapesData(player, ColShapeEnums.HeliCrash, index, -99, isAddColShapeData: true);
				return;
			}
			KeyClampData keyClampData = new KeyClampData
			{
				ColShapesData = new ExtColShapeData(ColShapeEnums.HeliCrash, index, -99),
				EndCB = End,
				GetHealthCB = GetHealth
			};
			keyClampData.SetName("heliCrash");
			KeyClamp.SetKeyClamp(player, keyClampData);
		}
	}

	private static (int, int) GetHealth(ExtPlayer player)
	{
		int valueOrDefault = (player.GetKeyClampData()?.ColShapesData?.Index).GetValueOrDefault();
		if (valueOrDefault < 1 || valueOrDefault > Boxes.Count)
		{
			return (0, 0);
		}
		HeliBox heliBox = Boxes[valueOrDefault - 1];
		if (!CanInteract(player, heliBox) || heliBox.Health == 0 || heliBox.Committing)
		{
			return (0, 0);
		}
		if (heliBox.IsHack != null && heliBox.IsHack != player)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Этот контейнер уже вскрывают.", 3000);
			return (0, 0);
		}
		if (!ArmyLockpickAccess.TryRequireInInventory(player))
		{
			return (0, 0);
		}
		heliBox.IsHack = player;
		heliBox.Generation = player.GetSessionData().SessionGeneration;
		heliBox.HackStarted = DateTime.UtcNow;
		heliBox.StartHealth = player.Health;
		heliBox.StartArmor = player.Armor;
		heliBox.StartCombatAt = player.GetSessionData().LastCombatAt;
		heliBox.DeathEpoch = player.GetSessionData().DeathData.DeathEpoch;
		Trigger.PlayAnimation(player, "mp_weapons_deal_sting", "crackhead_bag_loop", 39, share: true, null, forceReplay: true);
		return (30000, 30000);
	}

	private static void End(ExtPlayer player, int value)
	{
		int index = (player.GetKeyClampData()?.ColShapesData?.Index).GetValueOrDefault();
		if (index < 1 || index > Boxes.Count || _plan == null)
		{
			return;
		}
		HeliBox box = Boxes[index - 1];
		if (box.IsHack != player || box.Committing)
		{
			return;
		}
		Trigger.StopAnimation(player);
		if (value == 0 && CanInteract(player, box) && !((DateTime.UtcNow - box.HackStarted).TotalMilliseconds < 29900.0) && player.Health >= box.StartHealth && player.Armor >= box.StartArmor)
		{
			DateTime? dateTime = player.GetSessionData()?.LastCombatAt;
			DateTime startCombatAt = box.StartCombatAt;
			if (dateTime.HasValue && !(dateTime.GetValueOrDefault() != startCombatAt) && player.GetSessionData()?.DeathData.DeathEpoch == box.DeathEpoch)
			{
				HeliCrashPlan plan = _plan;
				SessionData session = player.GetSessionData();
				int uuid = player.GetUUID();
				int playerId = player.Value;
				int generation = session.SessionGeneration;
				DateTime started = box.HackStarted;
				string bag = "char_" + uuid;
				box.Committing = true;
				Background(async () =>
				{
					try
					{
						InventoryDomainService.ExecuteResult result = await InventoryDomainService.ExecuteAsync($"helicrash:unlock:{plan.Key}:{index}:{uuid}:{started.Ticks}", "helicrash_unlock", uuid, InventoryWriteChannel.OrderedBagKeys(bag), async (MySqlConnection connection, MySqlTransaction tx) =>
						{
							if (!(await Trigger.RunOnMainThreadAsync(() => Trigger.TryResolvePlayer(playerId, generation, requireGeneration: true, out ExtPlayer player2) && player2.GetSessionData() == session && _plan == plan && box.IsHack == player2 && box.HackStarted == started && CanInteract(player2, box) && player2.Health >= box.StartHealth && player2.Armor >= box.StartArmor && session.LastCombatAt == box.StartCombatAt && session.DeathData.DeathEpoch == box.DeathEpoch, "End", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\HeliCrash\\Repository.cs", 445).ConfigureAwait(continueOnCapturedContext: false)))
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
							}
							List<ItemLedger.SlotSnap> rows = await ItemLedger.LoadSlotsForUpdateAsync(connection, tx, bag, "inventory").ConfigureAwait(continueOnCapturedContext: false);
							HashSet<int> usable = await MaterialCargoStore.UsableSqlIdsAsync(rows, playerId, generation, uuid).ConfigureAwait(continueOnCapturedContext: false);
							ItemLedger.SlotSnap tool = rows.FirstOrDefault((ItemLedger.SlotSnap row) => !row.RamOnly && row.ItemId == 16 && row.Count > 0 && usable.Contains(row.AutoId));
							bool flag = tool == null;
							if (!flag)
							{
								flag = !(await HeliCrashStore.MarkAsync(connection, tx, plan.Key, 1 << index - 1, claim: false).ConfigureAwait(continueOnCapturedContext: false));
							}
							if (flag)
							{
								return (Snaps: new List<ItemLedger.MutationSnap>(), ResultJson: "fail:access_denied");
							}
							ItemLedger.LedgerResult ledgerResult = await ItemLedger.ConsumeFromSlotAsync(connection, tx, bag, "inventory", tool.SlotId, 1).ConfigureAwait(continueOnCapturedContext: false);
							return (Snaps: ledgerResult.Snaps, ResultJson: ledgerResult.Ok ? null : ("fail:" + ledgerResult.FailReason));
						}, null, recordOperation: true, projectViaOutbox: true, refreshProjectionFromSql: true).ConfigureAwait(continueOnCapturedContext: false);
						if (result.Ok)
						{
							await InventoryDomainService.ApplyLocalProjectionAsync(result.Snaps).ConfigureAwait(continueOnCapturedContext: false);
						}
						await Trigger.RunOnMainThreadAsync(() =>
						{
							if (_plan == plan)
							{
								if (result.Ok)
								{
									plan.Opened |= 1 << index - 1;
									box.Health = 0;
									GrantUnlockedInteract(index);
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Контейнер открыт.", 3000);
									NeptuneEvo.BattlePass.Repository.UpdateReward(player, 172);
								}
								else if (player.Exists)
								{
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось вскрыть контейнер. Проверьте военную отмычку и повторите.", 4000);
								}
							}
						}, "End", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\HeliCrash\\Repository.cs", 459).ConfigureAwait(continueOnCapturedContext: false);
					}
					finally
					{
						await Trigger.RunOnMainThreadAsync(() =>
						{
							box.Committing = false;
							box.IsHack = null;
						}, "End", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\HeliCrash\\Repository.cs", 475).ConfigureAwait(continueOnCapturedContext: false);
					}
				});
				return;
			}
		}
		box.IsHack = null;
	}

	private static void GrantUnlockedInteract(int index)
	{
		if (index < 1 || index > Boxes.Count)
		{
			return;
		}
		HeliBox heliBox = Boxes[index - 1];
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			if (player.Dimension == 0 && !(heliBox.Shape == null) && CustomColShape.IsPointWithinColshape(heliBox.Shape, player.Position))
			{
				KeyClamp.ClearKeyClamp(player, ColShapeEnums.HeliCrash, index);
				CustomColShape.SetColShapesData(player, ColShapeEnums.HeliCrash, index, -99, isAddColShapeData: true);
			}
		}
	}

	[Interaction(ColShapeEnums.HeliCrash, false, true)]
	public void OutHeliCrash(ExtPlayer player, int index)
	{
		KeyClamp.ClearKeyClamp(player, ColShapeEnums.HeliCrash, index);
		ClearBox(player);
		if (player.GetSessionData()?.InventoryOtherLocationName == "helicrash_" + index)
		{
			NeptuneEvo.Chars.Repository.OtherClose(player);
		}
	}

	public static void ClearBox(ExtPlayer player)
	{
		foreach (HeliBox item in Boxes.Where((HeliBox box) => box.IsHack == player && !box.Committing))
		{
			item.IsHack = null;
		}
	}

	public static void ForceCrash()
	{
		HeliCrashPlan plan = _plan;
		if (plan != null && !_spawned && !_stopping)
		{
			plan.CrashAt = DateTime.UtcNow;
			plan.EndsAt = plan.CrashAt.AddMinutes(20.0);
			Background(async () =>
			{
				await HeliCrashStore.RescheduleAsync(plan).ConfigureAwait(continueOnCapturedContext: false);
			});
			Tick();
		}
	}

	public static void Stop()
	{
		HeliCrashPlan plan = _plan;
		if (plan == null || _stopping)
		{
			return;
		}
		_stopping = true;
		foreach (ExtPlayer player in NeptuneEvo.Character.Repository.GetPlayers())
		{
			KeyClamp.ClearKeyClamp(player, ColShapeEnums.HeliCrash);
			SessionData? sessionData = player.GetSessionData();
			if (sessionData != null && sessionData.InventoryOtherLocationName?.StartsWith("helicrash_", StringComparison.Ordinal) == true)
			{
				NeptuneEvo.Chars.Repository.OtherClose(player);
			}
		}
		Background(async () =>
		{
			await HeliCrashStore.FinishAsync(plan.Key).ConfigureAwait(continueOnCapturedContext: false);
			for (int index = 1; index <= 3; index++)
			{
				InventoryDomainService.ExecuteResult executeResult = await InventoryDomainService.PurgeBagAsync("helicrash_" + index).ConfigureAwait(continueOnCapturedContext: false);
				if (!executeResult.Ok)
				{
					throw new InvalidOperationException("HeliCrash cleanup: " + executeResult.Error);
				}
				await InventoryDomainService.ApplyLocalProjectionAsync(executeResult.Snaps).ConfigureAwait(continueOnCapturedContext: false);
			}
			await Trigger.RunOnMainThreadAsync(ClearVisuals, "Stop", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\HeliCrash\\Repository.cs", 535).ConfigureAwait(continueOnCapturedContext: false);
		});
	}

	private static void ClearVisuals()
	{
		if (_timer != null)
		{
			Timers.Stop(_timer);
		}
		_timer = null;
		foreach (HeliBox box in Boxes)
		{
			if (box.Obj != null && box.Obj.Exists)
			{
				box.Obj.Delete();
			}
			if (box.Label != null && box.Label.Exists)
			{
				box.Label.Delete();
			}
			CustomColShape.DeleteColShape(box.Shape);
		}
		Boxes.Clear();
		if (_heliObj != null && _heliObj.Exists)
		{
			_heliObj.Delete();
		}
		if (_wreck != null && _wreck.Exists)
		{
			_wreck.Delete();
		}
		if (_blip != null && _blip.Exists)
		{
			_blip.Delete();
		}
		if (_label != null && _label.Exists)
		{
			_label.Delete();
		}
		_heliObj = null;
		_wreck = null;
		_blip = null;
		_label = null;
		_plan = null;
		_stopping = false;
		ClientEvents.client_helicrashZone_removeForAll();
	}
}
