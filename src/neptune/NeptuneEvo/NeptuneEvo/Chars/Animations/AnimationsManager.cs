using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GTANetworkAPI;
using NeptuneEvo.Audio;
using NeptuneEvo.BattlePass;
using NeptuneEvo.Character;
using NeptuneEvo.Chars.Animations.Classes;
using NeptuneEvo.Chars.Animations.DTOs;
using NeptuneEvo.Chars.Animations.Data;
using NeptuneEvo.Chars.Animations.Players;
using NeptuneEvo.Chars.Animations.Players.Classes;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils.Sync;
using NeptuneEvo.World.ActivityWar;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Chars.Animations;

public class AnimationsManager : Script
{
	public static ConcurrentDictionary<string, AnimationData> Animations = new ConcurrentDictionary<string, AnimationData>();

	public static AnimationsConfig Config = new AnimationsConfig();

	private static readonly ConcurrentDictionary<int, SemaphoreSlim> _animationBuyLocks = new ConcurrentDictionary<int, SemaphoreSlim>();

	private const int MediaSoundCooldownMs = 250;

	private const int MediaSoundMaxDistance = 10;

	public const string MediaSoundImageUrl = "https://cdn.trace-rp.com/cloud/animations/pictures/mediaSounds/music.webp";

	private static SemaphoreSlim GetAnimationBuyLock(int playerId)
	{
		return _animationBuyLocks.GetOrAdd(playerId, (int _) => new SemaphoreSlim(1, 1));
	}

	public static void ClearPlayerCaches(int playerId)
	{
		if (playerId < 0 || !_animationBuyLocks.TryRemove(playerId, out SemaphoreSlim value))
		{
			return;
		}
		try
		{
			value.Dispose();
		}
		catch
		{
		}
	}

	[ServerEvent(Event.ResourceStart)]
	public static void OnStart()
	{
		if (ServerBootCoordinator.DeferResourceStart("NeptuneEvo.Chars.Animations.AnimationsManager.OnStart", () =>
		{
			OnStart();
		}))
		{
			return;
		}
		AnimationCategoryData[] animations = Config.Animations;
		for (int num = 0; num < animations.Length; num++)
		{
			foreach (KeyValuePair<string, AnimationData> animation in animations[num].Animations)
			{
				Animations.TryAdd(animation.Key, animation.Value);
			}
		}
		NeptuneEvo.Chars.Animations.Players.Controller.OnStart();
	}

	public static bool GetAnimationData(string animationId, out AnimationData? animationData)
	{
		return Animations.TryGetValue(animationId, out animationData);
	}

	private static bool IsExclusiveAnimationKey(string animationKey)
	{
		if (string.IsNullOrEmpty(animationKey) || Config?.Animations == null)
		{
			return false;
		}
		AnimationCategoryData[] animations = Config.Animations;
		foreach (AnimationCategoryData animationCategoryData in animations)
		{
			if (animationCategoryData?.Animations != null && string.Equals(animationCategoryData.Type, "exclusive", StringComparison.Ordinal))
			{
				return animationCategoryData.Animations.ContainsKey(animationKey);
			}
		}
		return false;
	}

	public static void LoadPlayer(ExtPlayer player)
	{
		int playerId = player.Value;
		int gen = player.SessionData?.SessionGeneration ?? 0;
		bool requireGen = player.SessionData != null;
		Timers.StartOnce(250, () =>
		{
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
					{
						UpdatePurchasedAnimations(player2);
						UpdateFavouriteAnimations(player2);
					}
				}
				catch
				{
				}
			}, "LoadPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Animations\\AnimationsManager.cs", 92);
		}, isnapitask: true, "LoadPlayer", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Animations\\AnimationsManager.cs", 92);
	}

	[CustomEvent("e-dev.animations.request_sync")]
	public static void RequestSync(ExtPlayer player)
	{
		if (!(player == null) && player.IsCharacterData())
		{
			UpdatePurchasedAnimations(player);
			UpdateFavouriteAnimations(player);
		}
	}

	private static bool IsMediaSound(AnimationData animationData)
	{
		if (!string.IsNullOrEmpty(animationData.Music))
		{
			if (!animationData.Music.StartsWith("mediaSounds/", StringComparison.Ordinal))
			{
				return string.Equals(animationData.Name, "silence_speaker", StringComparison.Ordinal);
			}
			return true;
		}
		return false;
	}

	public static void OnExternalSoundDestroyed(string soundId, Entity? entity)
	{
		if (string.IsNullOrEmpty(soundId) || entity == null)
		{
			return;
		}
		ExtPlayer extPlayer = ExtPlayer.FromEntity(entity);
		if (extPlayer == null)
		{
			return;
		}
		AnimationPlayerData animationPlayerData = extPlayer.GetSessionData()?.AnimationData;
		if (animationPlayerData != null && string.Equals(animationPlayerData.SoundId, soundId, StringComparison.Ordinal))
		{
			animationPlayerData.SoundId = null;
			if (!animationPlayerData.Stopping && animationPlayerData.CurrentAnimation != null && IsMediaSound(animationPlayerData.CurrentAnimation))
			{
				StopAnimation(extPlayer, keepSound: true);
			}
		}
	}

	public static bool IsPurchasableAnimationKey(string? key)
	{
		if (!string.IsNullOrEmpty(key))
		{
			if (!key.StartsWith("animations.list.", StringComparison.Ordinal))
			{
				return key.StartsWith("mediaSounds.list.", StringComparison.Ordinal);
			}
			return true;
		}
		return false;
	}

	public static string ResolveAnimationPictureUrl(string animationKey, AnimationData? animationData)
	{
		if (animationKey.StartsWith("mediaSounds.list.", StringComparison.Ordinal))
		{
			return "https://cdn.trace-rp.com/cloud/animations/pictures/mediaSounds/music.webp";
		}
		if (animationData != null && !string.IsNullOrEmpty(animationData.Dictionary) && !string.IsNullOrEmpty(animationData.Name))
		{
			return "https://cdn.trace-rp.com/cloud/animations/pictures/" + animationData.Dictionary + "^" + animationData.Name + ".png";
		}
		return string.Empty;
	}

	private static void WipePlayerAnimSound(ExtPlayer player, AnimationPlayerData animationData)
	{
		animationData.SoundId = null;
		NeptuneEvo.Audio.Controller.DestroyAllOnEntity(player);
	}

	[CustomEvent("e-dev.animations.play_animation")]
	public static void PlayAnimation(ExtPlayer player, string animationKey)
	{
		if (!InboundArgs.e_dev_animations_play_animationArgs.TryParse(new object[1] { animationKey }, out var dto, out var _))
		{
			return;
		}
		animationKey = dto.A0;
		SessionData? sessionData = player.GetSessionData();
		if ((sessionData != null && sessionData.IsInAirDropZone) || !GetAnimationData(animationKey, out AnimationData animationData) || animationData == null || Manager.IsPlayerCaptured(player))
		{
			return;
		}
		if (animationData.Price > 0 && !NeptuneEvo.Chars.Animations.Players.Controller.HasAnimation(player.GetUUID(), animationKey))
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас нет этой анимации!", 3000);
			return;
		}
		if (IsMediaSound(animationData))
		{
			SessionData sessionData2 = player.GetSessionData();
			if (sessionData2?.AnimationData != null)
			{
				AnimationPlayerData animationData2 = sessionData2.AnimationData;
				if (animationData2.CurrentAnimation != animationData)
				{
					long num = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
					long num2 = num - animationData2.LastMediaSoundAtMs;
					if (num2 < 250)
					{
						int num3 = Math.Max(1, (int)Math.Ceiling((double)(250 - num2) / 1000.0));
						Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, $"Звуки нельзя использовать слишком часто! Попробуйте через {num3} сек.", 3000);
						return;
					}
					animationData2.LastMediaSoundAtMs = num;
				}
				else
				{
					animationData2.LastMediaSoundAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
				}
			}
		}
		PlayAnimation(player, animationData);
	}

	[CustomEvent("e-dev.animations.stop_animation")]
	public static void StopAnimation(ExtPlayer player)
	{
		StopAnimation(player, keepSound: false);
	}

	public static void StopAnimation(ExtPlayer player, bool keepSound)
	{
		HoldingHands.Stop(player);
		if ((object)player == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.DrugWithdrawalData.Active)
		{
			return;
		}
		AnimationPlayerData animationData = sessionData.AnimationData;
		if (animationData == null || animationData.Stopping)
		{
			return;
		}
		animationData.Stopping = true;
		try
		{
			if (!string.IsNullOrEmpty(animationData.PendingPlayTimer))
			{
				try
				{
					Timers.Stop(animationData.PendingPlayTimer);
				}
				catch
				{
				}
				animationData.PendingPlayTimer = null;
			}
			animationData.PlayGeneration++;
			ExtPlayer owner = animationData.Owner;
			List<ExtPlayer> list = null;
			if (owner == null || owner == player)
			{
				if (animationData.Subscribers != null && animationData.Subscribers.Count > 0)
				{
					list = new List<ExtPlayer>(animationData.Subscribers.Count);
					for (int i = 0; i < animationData.Subscribers.Count; i++)
					{
						ExtPlayer extPlayer = animationData.Subscribers[i];
						if (!(extPlayer == null) && (object)extPlayer != player)
						{
							list.Add(extPlayer);
						}
					}
					animationData.Subscribers.Clear();
				}
			}
			else
			{
				AnimationPlayerData animationPlayerData = owner.SessionData?.AnimationData;
				animationPlayerData?.Subscribers?.Remove(player);
				if (animationPlayerData != null)
				{
					AnimationData currentAnimation = animationPlayerData.CurrentAnimation;
					int num = ((currentAnimation?.PairAnimation != null) ? (currentAnimation.PairAnimation.Count - (animationPlayerData.Subscribers?.Count ?? 0)) : 0);
					SetSharedIfChanged(owner, "3371881405", num);
				}
			}
			animationData.CurrentAnimation = null;
			animationData.Owner = null;
			animationData.Subscribers?.Clear();
			SetSharedIfChanged(player, "3371881405", 0);
			SetSharedIfChanged(player, "3235607774", "");
			if (!keepSound)
			{
				WipePlayerAnimSound(player, animationData);
			}
			SetSharedIfChanged(player, "Dance", false);
			if (list != null && list.Count != 0)
			{
				for (int j = 0; j < list.Count; j++)
				{
					StopAnimation(list[j], keepSound: false);
				}
			}
		}
		finally
		{
			animationData.Stopping = false;
		}
	}

	public static void StopAnimationForKill(ExtPlayer player)
	{
		HoldingHands.Stop(player);
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || (sessionData.AnimationData.CurrentAnimation == null && string.IsNullOrEmpty(player.GetSharedData<string>("3235607774")) && sessionData.AnimationData.SoundId == null))
		{
			return;
		}
		sessionData.AnimationData.CurrentAnimation = null;
		sessionData.AnimationData.Owner = null;
		sessionData.AnimationData.PlayGeneration++;
		if (!string.IsNullOrEmpty(sessionData.AnimationData.PendingPlayTimer))
		{
			try
			{
				Timers.Stop(sessionData.AnimationData.PendingPlayTimer);
			}
			catch
			{
			}
			sessionData.AnimationData.PendingPlayTimer = null;
		}
		SetSharedIfChanged(player, "3371881405", 0);
		SetSharedIfChanged(player, "3235607774", "");
		WipePlayerAnimSound(player, sessionData.AnimationData);
		SetSharedIfChanged(player, "Dance", false);
	}

	private static void SetSharedIfChanged(ExtPlayer player, string key, object value)
	{
		if (player == null)
		{
			return;
		}
		try
		{
			object sharedData = player.GetSharedData<object>(key);
			bool result2;
			if (value is string b)
			{
				if (string.Equals((sharedData as string) ?? sharedData?.ToString() ?? "", b, StringComparison.Ordinal))
				{
					return;
				}
			}
			else if (value is int num)
			{
				if ((sharedData is int num2 && num2 == num) || (sharedData != null && int.TryParse(sharedData.ToString(), out var result) && result == num))
				{
					return;
				}
			}
			else if (value is bool flag && ((sharedData is bool flag2 && flag2 == flag) || (sharedData != null && bool.TryParse(sharedData.ToString(), out result2) && result2 == flag)))
			{
				return;
			}
			player.SetSharedData(key, value);
		}
		catch
		{
			player.SetSharedData(key, value);
		}
	}

	[CustomEvent("e-dev.animations.buy_animation")]
	public static void BuyAnimation(ExtPlayer player, string animationKey)
	{
		if (InboundArgs.e_dev_animations_buy_animationArgs.TryParse(new object[1] { animationKey }, out var dto, out var _))
		{
			animationKey = dto.A0;
			string buyKey = animationKey;
			if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
			{
				SemaphoreSlim playerLock = GetAnimationBuyLock(player.Id);
				await playerLock.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
				try
				{
					if (GetAnimationData(buyKey, out AnimationData animationData) && animationData != null)
					{
						if (animationData.Price <= 0)
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Эта анимация доступна только из кейса!", 3000);
						}
						else if (NeptuneEvo.Chars.Animations.Players.Controller.HasAnimation(player.GetUUID(), buyKey))
						{
							Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас уже есть данная анимация!", 3000);
						}
						else
						{
							bool isMediaSound = buyKey.StartsWith("mediaSounds.", StringComparison.Ordinal);
							bool flag = isMediaSound || IsExclusiveAnimationKey(buyKey);
							if (player.AccountData != null)
							{
								if (flag)
								{
									if (player.AccountData.RubleCoins < animationData.Price)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас недостаточно рублей!", 3000);
										return;
									}
									string msg = (isMediaSound ? "Покупка звука" : "Покупка анимации");
									if (!(await UpdateData.RubleCoinsTryApplyAsync(player, -animationData.Price, msg).ConfigureAwait(continueOnCapturedContext: false)))
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас недостаточно рублей!", 3000);
										return;
									}
									NeptuneEvo.Chars.Animations.Players.Controller.AddAnimation(player.GetUUID(), buyKey);
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, isMediaSound ? "Вы успешно приобрели звук!" : "Вы успешно приобрели анимацию!", 3000);
								}
								else
								{
									if (player.AccountData.TraceCoins < animationData.Price)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас недостаточно TraceCoins!", 3000);
										return;
									}
									if (!(await UpdateData.TraceCoinsTryApplyAsync(player, -animationData.Price, "Покупка анимации").ConfigureAwait(continueOnCapturedContext: false)).Item1)
									{
										Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "У вас недостаточно TraceCoins!", 3000);
										return;
									}
									NeptuneEvo.Chars.Animations.Players.Controller.AddAnimation(player.GetUUID(), buyKey);
									Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Вы успешно приобрели анимацию!", 3000);
								}
								UpdatePurchasedAnimations(player);
							}
						}
					}
				}
				finally
				{
					playerLock.Release();
				}
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "BuyAnimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Animations\\AnimationsManager.cs", 384) != TaskQueueAdmitResult.Accepted)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}

	[CustomEvent("e-dev.animations.set_favourite")]
	public static void SetFavourite(ExtPlayer player, string animationKey)
	{
		if (InboundArgs.e_dev_animations_set_favouriteArgs.TryParse(new object[1] { animationKey }, out var dto, out var _))
		{
			animationKey = dto.A0;
			NeptuneEvo.Chars.Animations.Players.Controller.SetFavourite(player.GetUUID(), animationKey);
			UpdateFavouriteAnimations(player);
		}
	}

	[CustomEvent("e-dev.animations.paired.request")]
	public static void RequestPaired(ExtPlayer player, ExtPlayer? target)
	{
		if (!InboundArgs.e_dev_animations_paired_requestArgs.TryParse(new object[1] { target }, out var dto, out var _) || !(dto.A0 is Entity entity))
		{
			return;
		}
		target = ExtPlayer.FromEntity(entity);
		if ((object)target != null && (object)player != target && player.Value != target.Value && (object)target != null && target.SessionData != null && target.SessionData.AnimationData != null)
		{
			AnimationPlayerData animationData = target.SessionData.AnimationData;
			if (!(animationData.Owner != target) && animationData.CurrentAnimation != null && animationData.CurrentAnimation.PairAnimation != null && animationData.CurrentAnimation.PairAnimation.Count > animationData.Subscribers.Count && !animationData.Subscribers.Contains(player))
			{
				AnimationData animationData2 = animationData.CurrentAnimation.PairAnimation[animationData.Subscribers.Count];
				PlayAnimation(player, animationData2, target);
			}
		}
	}

	public static void PlayAnimation(ExtPlayer player, AnimationData animationData, ExtPlayer? ownerAnimation = null)
	{
		HoldingHands.Stop(player);
		if ((object)player == null)
		{
			return;
		}
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null || sessionData.AnimationData == null)
		{
			return;
		}
		bool flag = sessionData.AnimationData.CurrentAnimation == animationData;
		bool flag2 = IsMediaSound(animationData);
		if (flag)
		{
			if (!flag2 && string.IsNullOrEmpty(animationData.Music))
			{
				return;
			}
			if (!string.IsNullOrEmpty(sessionData.AnimationData.PendingPlayTimer))
			{
				try
				{
					Timers.Stop(sessionData.AnimationData.PendingPlayTimer);
				}
				catch
				{
				}
				sessionData.AnimationData.PendingPlayTimer = null;
			}
			int playGen = ++sessionData.AnimationData.PlayGeneration;
			int playerId = player.Value;
			int gen = player.SessionData?.SessionGeneration ?? 0;
			bool requireGen = player.SessionData != null;
			string pendingPlayTimer = Timers.StartOnce(75, () =>
			{
				Trigger.SetMainTask(() =>
				{
					if (Trigger.TryResolvePlayer(playerId, gen, requireGen, out ExtPlayer player2))
					{
						SessionData sessionData2 = player2.GetSessionData();
						if (sessionData2 != null && sessionData2.AnimationData != null && sessionData2.AnimationData.PlayGeneration == playGen)
						{
							sessionData2.AnimationData.PendingPlayTimer = null;
							sessionData2.AnimationData.CurrentAnimation = animationData;
							sessionData2.AnimationData.Owner = (((object)ownerAnimation == null) ? player2 : ownerAnimation);
							int pairSlot = -1;
							if (ownerAnimation != null && (object)player2 != ownerAnimation && ownerAnimation.SessionData?.AnimationData?.Subscribers != null)
							{
								List<ExtPlayer> subscribers = ownerAnimation.SessionData.AnimationData.Subscribers;
								if (!subscribers.Contains(player2))
								{
									subscribers.Add(player2);
								}
								pairSlot = subscribers.IndexOf(player2);
								ownerAnimation.SetSharedData("3371881405", (ownerAnimation.SessionData.AnimationData.CurrentAnimation?.PairAnimation != null) ? (ownerAnimation.SessionData.AnimationData.CurrentAnimation.PairAnimation.Count - subscribers.Count) : 0);
							}
							WipePlayerAnimSound(player2, sessionData2.AnimationData);
							long startAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
							int maxDistance = (IsMediaSound(animationData) ? 10 : 10);
							player2.SetSharedData("3235607774", JsonConvert.SerializeObject(new AnimationDataDTO(animationData, sessionData2.AnimationData.Owner?.Value ?? 0, pairSlot, startAt, maxDistance)));
							player2.SetSharedData("Dance", true);
						}
					}
				}, "PlayAnimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Animations\\AnimationsManager.cs", 526);
			}, isnapitask: true, "PlayAnimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Animations\\AnimationsManager.cs", 526);
			sessionData.AnimationData.PendingPlayTimer = pendingPlayTimer;
			return;
		}
		if (sessionData.AnimationData.CurrentAnimation != null)
		{
			StopAnimation(player, keepSound: false);
		}
		if (!string.IsNullOrEmpty(sessionData.AnimationData.PendingPlayTimer))
		{
			try
			{
				Timers.Stop(sessionData.AnimationData.PendingPlayTimer);
			}
			catch
			{
			}
			sessionData.AnimationData.PendingPlayTimer = null;
		}
		int nextPlayGen = ++sessionData.AnimationData.PlayGeneration;
		int nextPlayerId = player.Value;
		int nextGen = player.SessionData?.SessionGeneration ?? 0;
		bool nextRequireGen = player.SessionData != null;
		string pendingPlayTimer2 = Timers.StartOnce(75, () =>
		{
			Trigger.SetMainTask(() =>
			{
				if (Trigger.TryResolvePlayer(nextPlayerId, nextGen, nextRequireGen, out ExtPlayer player2))
				{
					SessionData sessionData2 = player2.GetSessionData();
					if (sessionData2 != null && sessionData2.AnimationData != null && sessionData2.AnimationData.PlayGeneration == nextPlayGen)
					{
						sessionData2.AnimationData.PendingPlayTimer = null;
						sessionData2.AnimationData.CurrentAnimation = animationData;
						sessionData2.AnimationData.Owner = (((object)ownerAnimation == null) ? player2 : ownerAnimation);
						int pairSlot = -1;
						if (ownerAnimation != null && ownerAnimation.SessionData?.AnimationData?.Subscribers != null)
						{
							List<ExtPlayer> subscribers = ownerAnimation.SessionData.AnimationData.Subscribers;
							if ((object)player2 != ownerAnimation && !subscribers.Contains(player2))
							{
								subscribers.Add(player2);
							}
							if ((object)player2 != ownerAnimation)
							{
								pairSlot = subscribers.IndexOf(player2);
							}
							ownerAnimation.SetSharedData("3371881405", (ownerAnimation.SessionData.AnimationData.CurrentAnimation?.PairAnimation != null) ? (ownerAnimation.SessionData.AnimationData.CurrentAnimation.PairAnimation.Count - subscribers.Count) : 0);
						}
						WipePlayerAnimSound(player2, sessionData2.AnimationData);
						long startAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
						int maxDistance = (IsMediaSound(animationData) ? 10 : 10);
						player2.SetSharedData("3235607774", JsonConvert.SerializeObject(new AnimationDataDTO(animationData, sessionData2.AnimationData.Owner?.Value ?? 0, pairSlot, startAt, maxDistance)));
						if ((object)ownerAnimation == null)
						{
							sessionData2.AnimationData.Owner?.SetSharedData("3371881405", (animationData.PairAnimation != null) ? (animationData.PairAnimation.Count - sessionData2.AnimationData.Subscribers.Count) : 0);
						}
						if ((object)ownerAnimation == null)
						{
							NeptuneEvo.BattlePass.Repository.UpdateReward(player2, 198);
						}
						player2.SetSharedData("Dance", true);
					}
				}
			}, "PlayAnimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Animations\\AnimationsManager.cs", 576);
		}, isnapitask: true, "PlayAnimation", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Animations\\AnimationsManager.cs", 576);
		sessionData.AnimationData.PendingPlayTimer = pendingPlayTimer2;
	}

	public static void UpdatePurchasedAnimations(ExtPlayer player)
	{
		int uUID = player.GetUUID();
		List<string> items = new List<string>();
		using (PlayerSyncLocks.AcquireCharacterLock(uUID))
		{
			if (NeptuneEvo.Chars.Animations.Players.Controller.PurchasedPlayerAnimations.TryGetValue(uUID, out PlayerAnimationsData value) && value?.PurchasedAnimations != null)
			{
				items = value.PurchasedAnimations.ToList();
			}
		}
		ClientEvents.e_dev_animations_update_purchased(player, EventJson.Of(new EDevAnimationsUpdatePurchasedA0Payload
		{
			Items = items
		}));
	}

	public static void UpdateFavouriteAnimations(ExtPlayer player)
	{
		int uUID = player.GetUUID();
		List<string> items = new List<string>();
		using (PlayerSyncLocks.AcquireCharacterLock(uUID))
		{
			if (NeptuneEvo.Chars.Animations.Players.Controller.PurchasedPlayerAnimations.TryGetValue(uUID, out PlayerAnimationsData value) && value?.FavouriteAnimations != null)
			{
				items = value.FavouriteAnimations.ToList();
			}
		}
		ClientEvents.e_dev_animations_update_favourites(player, EventJson.Of(new EDevAnimationsUpdateFavouritesA0Payload
		{
			Items = items
		}));
	}
}
