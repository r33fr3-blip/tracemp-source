using System;
using System.Collections.Generic;
using System.Threading;
using System.Timers;
using GTANetworkAPI;
using NeptuneEvo.Audio;
using NeptuneEvo.Audio.Enums;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Events;

internal class HappyCall : Script
{
	private struct ActiveCall
	{
		public Vector3 Position { get; set; }

		public int Handle { get; set; }

		public ExtColShape? ColShape { get; set; }

		public System.Timers.Timer? ExpiryTimer { get; set; }

		public string? SoundId { get; set; }

		public Entity? SoundObject { get; set; }
	}

	private static readonly List<Vector3> PhoneBoothLocations = new List<Vector3>
	{
		new Vector3(55.2567f, -1081.5848f, 29.454731f),
		new Vector3(56.156986f, -1079.8473f, 29.454859f),
		new Vector3(187.54544f, -1043.8188f, 29.330788f),
		new Vector3(190.26074f, -1044.6925f, 29.33104f),
		new Vector3(298.1457f, -795.6342f, 29.480696f),
		new Vector3(298.81378f, -793.83673f, 29.479158f),
		new Vector3(213.70596f, -853.1738f, 30.401278f),
		new Vector3(-173.3475f, -675.5225f, 34.3004f),
		new Vector3(-175.14421f, -674.8133f, 34.281975f),
		new Vector3(-213.32874f, -697.05884f, 33.788307f),
		new Vector3(-263.23944f, -767.3543f, 32.578968f),
		new Vector3(-262.50952f, -765.58594f, 32.609222f),
		new Vector3(-654.58716f, -859.6771f, 24.505474f),
		new Vector3(-1096.6603f, -806.6171f, 19.31554f),
		new Vector3(-1241.4677f, -464.77405f, 33.523857f),
		new Vector3(-1293.8296f, -391.64154f, 36.44656f),
		new Vector3(-1294.4432f, -390.59854f, 36.44983f),
		new Vector3(-1224.0151f, -322.94766f, 37.575798f),
		new Vector3(-1222.8617f, -322.3956f, 37.590984f),
		new Vector3(-1025.6097f, -216.45676f, 37.926716f),
		new Vector3(-1024.1765f, -217.19357f, 37.934143f),
		new Vector3(-963.8805f, -247.49635f, 38.043644f),
		new Vector3(-896.5882f, -247.25452f, 40.010826f),
		new Vector3(-701.9191f, -371.41074f, 34.286545f),
		new Vector3(-699.90234f, -372.22324f, 34.273987f),
		new Vector3(-616.5655f, -422.2551f, 34.790543f),
		new Vector3(-557.30396f, -387.16513f, 35.116684f),
		new Vector3(-556.02386f, -387.15683f, 35.121292f),
		new Vector3(-554.8444f, -387.147f, 35.129013f),
		new Vector3(-546.8719f, -334.36533f, 35.171364f),
		new Vector3(-618.7025f, -209.02478f, 37.352947f),
		new Vector3(-619.74915f, -207.25388f, 37.3769f),
		new Vector3(-543.9887f, -157.83612f, 38.54121f),
		new Vector3(-388.88712f, -321.28052f, 33.115112f),
		new Vector3(-387.3091f, -322.5385f, 33.05573f),
		new Vector3(653.422f, 272.98938f, 103.29646f),
		new Vector3(654.4708f, 272.38272f, 103.29565f),
		new Vector3(173.82495f, -1547.5491f, 29.26175f),
		new Vector3(-345.81314f, -1491.4651f, 30.789915f),
		new Vector3(-347.03427f, -1491.4601f, 30.794851f),
		new Vector3(-1046.4211f, -2516.3528f, 20.169277f),
		new Vector3(-1033.9772f, -2495.0662f, 20.169296f),
		new Vector3(-1061.0858f, -2541.7295f, 20.169298f),
		new Vector3(-965.3378f, -2524.8843f, 14.009699f),
		new Vector3(-865.4625f, -2529.038f, 13.996714f),
		new Vector3(1215.3378f, -1385.6113f, 35.35803f),
		new Vector3(1215.3286f, -1384.5415f, 35.360886f),
		new Vector3(1158.7488f, -776.9505f, 57.60225f),
		new Vector3(2559.5574f, 367.18225f, 108.62104f),
		new Vector3(2560.9863f, 395.30386f, 108.6207f),
		new Vector3(2560.9229f, 396.72214f, 108.6205f),
		new Vector3(1817.7667f, 3668.5168f, 34.28614f),
		new Vector3(1816.0461f, 3671.399f, 34.2958f),
		new Vector3(2007.4686f, 3785.0627f, 32.1956f),
		new Vector3(1663.026f, 4839.8164f, 42.04357f),
		new Vector3(1662.6879f, 4842.142f, 42.049778f),
		new Vector3(1662.4796f, 4819.642f, 42.04663f),
		new Vector3(-234.03847f, 6175.645f, 31.476463f),
		new Vector3(-235.04897f, 6176.437f, 31.48251f),
		new Vector3(-745.7503f, 5558.1357f, 36.709644f),
		new Vector3(-757.5505f, 5586.7676f, 36.706184f),
		new Vector3(-155.23001f, 6351.836f, 31.59281f),
		new Vector3(-154.40652f, 6350.8345f, 31.593882f),
		new Vector3(-25.178852f, 6494.674f, 31.527079f),
		new Vector3(-24.146338f, 6495.567f, 31.511225f),
		new Vector3(-184.13972f, 6332.6104f, 31.508547f),
		new Vector3(-184.8399f, 6331.9253f, 31.507435f),
		new Vector3(-2562.6973f, 2315.3486f, 33.2159f),
		new Vector3(-2564.1064f, 2315.2402f, 33.215874f)
	};

	private static ActiveCall? CurrentCall;

	private static System.Timers.Timer? CallTimer;

	private static readonly object CallLock = new object();

	private static readonly nLog Log = new nLog("Events.HappyCall");

	private static readonly int RewardAmount = 250000000;

	private static readonly string RingSoundUrl = "https://cdn.trace-rp.com/cloud/sound/happy_call/global_1.ogg";

	private static readonly string RewardSoundUrl = "https://cdn.trace-rp.com/cloud/sound/happy_call/player_1.ogg";

	public HappyCall()
	{
		StartCallTimer();
	}

	private static void StartCallTimer()
	{
		if (CallTimer != null)
		{
			CallTimer.Stop();
			CallTimer.Dispose();
		}
		CallTimer = new System.Timers.Timer(TimeSpan.FromMinutes(15.0).TotalMilliseconds);
		CallTimer.Elapsed += (object sender, ElapsedEventArgs e) =>
		{
			Trigger.SetMainTask(() =>
			{
				TryStartNewCall();
			}, "StartCallTimer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\happy_call.cs", 129);
		};
		CallTimer.AutoReset = true;
		CallTimer.Start();
	}

	private static void TryStartNewCall()
	{
		lock (CallLock)
		{
			if (CurrentCall.HasValue)
			{
				return;
			}
		}
		StartNewCall(PhoneBoothLocations[ThreadSafeRandom.Next(PhoneBoothLocations.Count)]);
	}

	private static bool TryReserveCall(int handle, Vector3 position)
	{
		lock (CallLock)
		{
			if (CurrentCall.HasValue)
			{
				return false;
			}
			CurrentCall = new ActiveCall
			{
				Handle = handle,
				Position = position
			};
			return true;
		}
	}

	private static bool TryCommitCall(ActiveCall call)
	{
		lock (CallLock)
		{
			if (!CurrentCall.HasValue || CurrentCall.Value.Handle != call.Handle)
			{
				return false;
			}
			CurrentCall = call;
			return true;
		}
	}

	private static void AbortReserved(int handle)
	{
		lock (CallLock)
		{
			if (CurrentCall.HasValue && CurrentCall.Value.Handle == handle)
			{
				CurrentCall = null;
			}
		}
	}

	private static bool TryClaimCall(int? handle, out ActiveCall call)
	{
		lock (CallLock)
		{
			if (!CurrentCall.HasValue)
			{
				call = default;
				return false;
			}
			if (handle.HasValue && CurrentCall.Value.Handle != handle.Value)
			{
				call = default;
				return false;
			}
			call = CurrentCall.Value;
			CurrentCall = null;
			return true;
		}
	}

	private static void DeleteSoundObject(Entity? soundObject)
	{
		if (!(soundObject == null))
		{
			if (Thread.CurrentThread.Name == "Main")
			{
				Delete();
			}
			else
			{
				Trigger.SetMainTask(Delete, "DeleteSoundObject", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\happy_call.cs", 206);
			}
		}
		void Delete()
		{
			if (soundObject.Exists)
			{
				soundObject.Delete();
			}
		}
	}

	private static void DisposeCallResources(ActiveCall call, bool deleteSoundObject)
	{
		if (!string.IsNullOrEmpty(call.SoundId))
		{
			Controller.Destroy(call.SoundId);
		}
		if (deleteSoundObject)
		{
			DeleteSoundObject(call.SoundObject);
		}
		if (call.ColShape != null)
		{
			CustomColShape.DeleteColShape(call.ColShape);
		}
		call.ExpiryTimer?.Stop();
		call.ExpiryTimer?.Dispose();
	}

	private static void FinishCall(ActiveCall call, bool answered)
	{
		DisposeCallResources(call, !answered);
		if (answered)
		{
			Log.Write($"answered handle={call.Handle}");
		}
		else
		{
			Log.Debug($"expired handle={call.Handle} (nobody picked up)");
		}
		StartCallTimer();
	}

	private static void StartNewCall(Vector3 position)
	{
		int handle = ThreadSafeRandom.Next();
		if (!TryReserveCall(handle, position))
		{
			return;
		}
		System.Timers.Timer timer = null;
		ExtColShape colShape = null;
		Entity entity = null;
		string soundId = null;
		try
		{
			timer = new System.Timers.Timer(TimeSpan.FromMinutes(5.0).TotalMilliseconds);
			timer.Elapsed += (object sender, ElapsedEventArgs e) =>
			{
				Trigger.SetMainTask(() =>
				{
					if (TryClaimCall(handle, out var call2))
					{
						FinishCall(call2, answered: false);
					}
				}, "StartNewCall", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\happy_call.cs", 246);
			};
			timer.AutoReset = false;
			timer.Start();
			colShape = CustomColShape.CreateCylinderColShape(position, 1f, 2f, 0u, ColShapeEnums.HappyCall, handle);
			entity = NAPI.Object.CreateObject(NAPI.Util.GetHashKey("prop_phone_ing"), position, new Vector3(0f, 0f, 0f), byte.MaxValue, 0u);
			NAPI.Native.SendNativeToAllPlayers(Hash.SET_ENTITY_ALPHA, entity.Handle, 0, false);
			soundId = Controller.CreateSound(entity, SoundType.Object, RingSoundUrl, 50, isLooped: true, 50);
			ActiveCall call = new ActiveCall
			{
				Position = position,
				Handle = handle,
				ColShape = colShape,
				ExpiryTimer = timer,
				SoundId = soundId,
				SoundObject = entity
			};
			if (!TryCommitCall(call))
			{
				DisposeCallResources(call, deleteSoundObject: true);
				return;
			}
			Log.Write($"started handle={handle} pos={position.X:0.##},{position.Y:0.##},{position.Z:0.##}");
		}
		catch (Exception arg)
		{
			AbortReserved(handle);
			DisposeCallResources(new ActiveCall
			{
				Handle = handle,
				ColShape = colShape,
				ExpiryTimer = timer,
				SoundId = soundId,
				SoundObject = entity
			}, deleteSoundObject: true);
			Log.Write($"StartNewCall Exception: {arg}");
		}
	}

	[Interaction(ColShapeEnums.HappyCall, false, false)]
	public static void OnInteraction(ExtPlayer player, int callHandle)
	{
		if (player == null || !player.Exists || !TryClaimCall(callHandle, out var call))
		{
			return;
		}
		Entity soundObject = call.SoundObject;
		Vector3 callPosition = call.Position;
		CharacterData characterData = player.GetCharacterData();
		if (characterData != null)
		{
			EconomyGrants.EnqueueCharacterCredit($"happycall:reward:{characterData.UUID}:h{call.Handle}", "happycall", "reward", characterData.UUID, RewardAmount, "happy_call");
		}
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Поздравляем! Вы получили {RewardAmount:N0}$ за ответ на счастливый звонок!", 3000);
		FinishCall(call, answered: true);
		Timers.StartOnce(200, () =>
		{
			Trigger.SetMainTask(() =>
			{
				PlayRewardSound(callPosition, soundObject);
			}, "OnInteraction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\happy_call.cs", 310);
		}, isnapitask: true, "OnInteraction", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\happy_call.cs", 310);
	}

	private static void PlayRewardSound(Vector3 position, Entity? oldSoundObject)
	{
		if (oldSoundObject != null && oldSoundObject.Exists)
		{
			oldSoundObject.Delete();
		}
		GTANetworkAPI.Object rewardSoundObject = NAPI.Object.CreateObject(NAPI.Util.GetHashKey("prop_phone_ing"), position, new Vector3(0f, 0f, 0f), byte.MaxValue, 0u);
		NAPI.Native.SendNativeToAllPlayers(Hash.SET_ENTITY_ALPHA, rewardSoundObject.Handle, 0, false);
		string rewardSoundId = Controller.CreateSound(rewardSoundObject, SoundType.Object, RewardSoundUrl, 50, isLooped: false, 30);
		Timers.StartOnce(5000, () =>
		{
			Trigger.SetMainTask(() =>
			{
				if (!string.IsNullOrEmpty(rewardSoundId))
				{
					Controller.Destroy(rewardSoundId);
				}
				if (rewardSoundObject != null && rewardSoundObject.Exists)
				{
					rewardSoundObject.Delete();
				}
			}, "PlayRewardSound", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\happy_call.cs", 324);
		}, isnapitask: true, "PlayRewardSound", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Events\\happy_call.cs", 324);
	}

	[Command("test_happy_call", GreedyArg = true)]
	public void TestHappyCallCommand(ExtPlayer player, string args)
	{
		if (player == null || !player.Exists || !player.IsCharacterData() || player.GetCharacterData() == null || !CommandsAccess.CanUseCmd(player, "test_happy_call"))
		{
			return;
		}
		lock (CallLock)
		{
			if (CurrentCall.HasValue)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Счастливый звонок уже активен.", 3000);
				return;
			}
		}
		int result;
		if (string.IsNullOrEmpty(args))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, $"Использование: /test_happy_call [номер_координаты] (1-{PhoneBoothLocations.Count})", 3000);
		}
		else if (int.TryParse(args, out result) && result >= 1 && result <= PhoneBoothLocations.Count)
		{
			Vector3 vector = PhoneBoothLocations[result - 1];
			StartNewCall(vector);
			Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Тестовый счастливый звонок запущен на координатах {result}: {vector}", 3000);
		}
		else
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Неверный номер координаты. Должно быть от 1 до {PhoneBoothLocations.Count}.", 3000);
		}
	}

	[Command("play_sound_all", GreedyArg = true)]
	public void PlayHappyCallSoundCommand(ExtPlayer player, string args)
	{
		if (player == null || !player.Exists || !player.IsCharacterData())
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || !CommandsAccess.CanUseCmd(player, "play_sound_all"))
		{
			return;
		}
		if (string.IsNullOrEmpty(args))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Использование: /play_sound_all [url] [громкость] [радиус]", 3000);
			return;
		}
		string[] array = args.Split(' ');
		if (array.Length < 1)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Использование: /play_sound_all [url] [громкость] [радиус]", 3000);
			return;
		}
		if (!SoundPathValidator.TryValidateSoundRelativePath(array[0], out string safePath))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недопустимый путь к звуковому файлу", 3000);
			return;
		}
		float result = 1f;
		float result2 = 0f;
		if (array.Length >= 2)
		{
			if (!float.TryParse(array[1], out result))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Громкость должна быть числом (0.0 - 1.0)", 3000);
				return;
			}
			if (result < 0f || result > 1f)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Громкость должна быть от 0.0 до 1.0", 3000);
				return;
			}
		}
		if (array.Length >= 3)
		{
			if (!float.TryParse(array[2], out result2))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Радиус должен быть числом", 3000);
				return;
			}
			if (result2 < 0f)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Радиус должен быть положительным числом", 3000);
				return;
			}
		}
		List<ExtPlayer> list = ((!(result2 > 0f)) ? NeptuneEvo.Character.Repository.GetPlayers() : Main.GetPlayersInRadiusOfPosition(player.Position, dimension: UpdateData.GetPlayerDimension(player), radius: result2));
		foreach (ExtPlayer item in list)
		{
			if (item != null && item.Exists)
			{
				Sounds.Play2d(item, Sounds.ToAbsoluteCdnUrl(safePath), result);
			}
		}
		string text = ((result2 > 0f) ? $"Радиус: {result2}" : "Всем игрокам");
		Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) проиграл звук. URL: {safePath}, Громкость: {result}, {text}, Игроков: {list.Count}", 1, "#FFB833", highRankActionHide: true, 9);
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Звук проигран ({list.Count} игроков). URL: {safePath}, Громкость: {result}, {text}", 3000);
	}

	[Command("attach_sound", GreedyArg = true)]
	public void AttachSoundCommand(ExtPlayer player, string args)
	{
		if (player == null || !player.Exists || !player.IsCharacterData())
		{
			return;
		}
		CharacterData characterData = player.GetCharacterData();
		if (characterData == null || !CommandsAccess.CanUseCmd(player, "attach_sound"))
		{
			return;
		}
		if (string.IsNullOrEmpty(args))
		{
			Notify.Send(player, NotifyType.Info, NotifyPosition.BottomCenter, "Использование: /attach_sound [url] [громкость] [зациклено] [макс_расстояние]", 3000);
			return;
		}
		string[] array = args.Split(' ');
		if (array.Length < 1)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Использование: /attach_sound [url] [громкость] [зациклено] [макс_расстояние]", 3000);
			return;
		}
		if (!SoundPathValidator.TryValidateSoundRelativePath(array[0], out string safePath))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Недопустимый путь к звуковому файлу", 3000);
			return;
		}
		int result = 50;
		bool result2 = false;
		int result3 = 50;
		if (array.Length >= 2)
		{
			if (!int.TryParse(array[1], out result))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Громкость должна быть числом (0 - 100)", 3000);
				return;
			}
			if (result < 0 || result > 100)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Громкость должна быть от 0 до 100", 3000);
				return;
			}
		}
		if (array.Length >= 3 && !bool.TryParse(array[2], out result2))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Зациклено должно быть true или false", 3000);
			return;
		}
		if (array.Length >= 4)
		{
			if (!int.TryParse(array[3], out result3))
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Максимальное расстояние должно быть числом", 3000);
				return;
			}
			if (result3 < 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Максимальное расстояние должно быть положительным числом", 3000);
				return;
			}
		}
		Entity entity = null;
		SoundType type;
		string text;
		if (player.IsInVehicle && player.Vehicle != null)
		{
			entity = player.Vehicle;
			type = SoundType.Vehicle;
			text = "машине";
		}
		else
		{
			entity = player;
			type = SoundType.Player;
			text = "игроку";
		}
		if (entity.HasData("sound.id"))
		{
			string data = entity.GetData<string>("sound.id");
			if (!string.IsNullOrEmpty(data))
			{
				Controller.Destroy(data);
			}
		}
		if (string.IsNullOrEmpty(Controller.CreateSound(entity, type, Sounds.ToAbsoluteCdnUrl(safePath), result, result2, result3)))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Ошибка при создании звука", 3000);
			return;
		}
		Admin.AdminsLog(characterData.AdminLVL, $"{player.Name} ({player.Value}) прикрепил звук к {text}. URL: {safePath}, Громкость: {result}, Зациклено: {result2}, Макс. расстояние: {result3}", 1, "#FFB833", highRankActionHide: true, 9);
		Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, $"Звук прикреплен к {text}. URL: {safePath}, Громкость: {result}, Зациклено: {result2}, Макс. расстояние: {result3}", 3000);
	}
}
