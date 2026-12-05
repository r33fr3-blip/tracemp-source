using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using Localization;
using NeptuneEvo.Accounts.Autorization;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.ArmorSkins;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Fractions;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Handles;
using NeptuneEvo.Houses;
using NeptuneEvo.MoneySystem;
using NeptuneEvo.Organizations;
using NeptuneEvo.Organizations.Models;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Accounts.LoadCharacter;

internal class Repository
{
	private static readonly nLog Log = new nLog("Core.Accounts.LoadCharacter");

	public static void Schedule(ExtPlayer player, DateTime testSpeedLoad, bool isReg = false)
	{
		if (!(player == null) && Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			await Load(live, testSpeedLoad, isReg, ct).ConfigureAwait(continueOnCapturedContext: false);
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Schedule", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\LoadCharacter\\Repository.cs", 36) == TaskQueueAdmitResult.Rejected)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервер занят. Попробуйте ещё раз.", 4000);
		}
	}

	public static async Task Load(ExtPlayer player, DateTime TestSpeedLoad, bool isReg = false, CancellationToken cancellationToken = default(CancellationToken))
	{
		SessionData sessionData = player.GetSessionData();
		if (sessionData == null)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сессия не найдена. Войдите ещё раз.", 4000);
			return;
		}
		if (sessionData.IsLoadCharacterInProgress)
		{
			if (!(sessionData.LoadCharacterStartedAt != default(DateTime)) || !((DateTime.Now - sessionData.LoadCharacterStartedAt).TotalSeconds > 30.0))
			{
				Log.Write("LoadCharacter already in progress for " + sessionData.Name);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, "Список персонажей ещё загружается.", 3000);
				return;
			}
			sessionData.IsLoadCharacterInProgress = false;
		}
		sessionData.IsLoadCharacterInProgress = true;
		sessionData.LoadCharacterStartedAt = DateTime.Now;
		bool slotsHandedToMain = false;
		try
		{
			AccountData accountData = player.GetAccountData();
			if (accountData == null)
			{
				NeptuneEvo.Accounts.Autorization.Repository.OpenLoginUi(player);
				return;
			}
			if (accountData.Chars == null)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.Center, LangFunc.GetText(LangType.Ru, DataName.CharDataGetError), 5000);
				return;
			}
			Dictionary<string, object> returnData = new Dictionary<string, object>
			{
				{
					"Login",
					accountData.Login ?? ""
				},
				{
					"Email",
					accountData.Email ?? ""
				},
				{ "EmailHealthOk", accountData.EmailHealthOk },
				{
					"Ga",
					accountData.Ga ?? ""
				},
				{ "TwoFactorEnabled", accountData.TotpEnabled },
				{
					"SocialClub",
					sessionData.SocialClubName ?? ""
				},
				{ "TraceCoins", accountData.TraceCoins },
				{ "RubleCoins", accountData.RubleCoins },
				{ "LastSelectCharUUID", accountData.LastSelectCharUUID }
			};
			Dictionary<int, object> charsData = new Dictionary<int, object>();
			await using ServerBD db = ServerDb.OpenMain();
			var list = await LinqToDBAsyncCompatibility.ToListAsync(from v in db.Characters
				select new
				{
					v.Uuid, v.IsDelete, v.DeleteData, v.Firstname, v.Lastname, v.Lvl, v.Exp, v.Money, v.Bank, v.Gender,
					v.Pos, v.Adminlvl
				} into v
				where v.Uuid.In(accountData.Chars)
				select v);
			Dictionary<int, Customizations> customizationsData = new Dictionary<int, Customizations>();
			Dictionary<int, Dictionary<int, ComponentVariation>> clothesData = new Dictionary<int, Dictionary<int, ComponentVariation>>();
			Dictionary<int, Dictionary<int, ComponentVariation>> accessoryData = new Dictionary<int, Dictionary<int, ComponentVariation>>();
			int num = 0;
			foreach (int charData in accountData.Chars.ToList())
			{
				if (charData > 0 && list.FirstOrDefault(c => c.Uuid == charData) == null)
				{
					Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.CharDelete, charData), 3000);
					accountData.Chars[num] = -1;
				}
				num++;
			}
			foreach (var item in list)
			{
				var character = item;
				try
				{
					if (!accountData.Chars.Contains(character.Uuid))
					{
						continue;
					}
					Dictionary<string, object> playerData = new Dictionary<string, object>();
					Banneds banneds = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(from v in db.Banned
						where v.Uuid == character.Uuid
						where v.Until > ServerTime.NowMsk
						select v);
					if (banneds != null)
					{
						playerData.Add("Type", "ban");
						playerData.Add("ban", new Dictionary<string, object>
						{
							{ "Reason", banneds.Reason },
							{ "Admin", banneds.Byadmin },
							{
								"Time",
								ServerTime.FormatPlayer(banneds.Time)
							},
							{
								"Until",
								ServerTime.FormatPlayer(banneds.Until)
							}
						});
					}
					else
					{
						playerData.Add("Type", "char");
					}
					string value = ((character.Adminlvl > 0) ? "Администратор" : "Игрок");
					playerData.Add("TypeData", value);
					Customizations customizationPlayer = await LinqToDBAsyncCompatibility.FirstOrDefaultAsync(db.Customization.Where((Customizations c) => c.Uuid == character.Uuid));
					if (customizationPlayer != null)
					{
						int index = 0;
						foreach (int @char in accountData.Chars)
						{
							if (character.Uuid == @char)
							{
								sessionData.SelectUUID = character.Uuid;
								CharacterData armorPreview = new CharacterData
								{
									UUID = character.Uuid,
									Gender = (character.Gender == 1)
								};
								await ArmorSkinPlayerStore.LoadAsync(db, character.Uuid, armorPreview);
								sessionData.ArmorSkinSelectPreview = armorPreview;
								bool genderMale = character.Gender == 1;
								NeptuneEvo.Chars.Repository.EnsureLoaded($"char_{character.Uuid}");
								try
								{
									await Trigger.RunOnMainThreadAsync(() =>
									{
										NeptuneEvo.Chars.Repository.LoadAccessories(player, genderMale);
									}, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\LoadCharacter\\Repository.cs", 193);
								}
								finally
								{
									sessionData.ArmorSkinSelectPreview = null;
								}
								customizationsData[index] = customizationPlayer;
								customizationsData[index].Gender = character.Gender;
								if (sessionData.Clothes.ContainsKey(character.Uuid))
								{
									clothesData[index] = sessionData.Clothes[character.Uuid];
								}
								if (sessionData.Accessory.ContainsKey(character.Uuid))
								{
									accessoryData[index] = sessionData.Accessory[character.Uuid];
								}
								break;
							}
							index++;
						}
					}
					FractionMemberData fractionMemberData = NeptuneEvo.Fractions.Manager.GetFractionMemberData(character.Uuid);
					OrganizationMemberData organizationMemberData = NeptuneEvo.Organizations.Manager.GetOrganizationMemberData(character.Uuid);
					List<House> list2 = (from h in HouseManager.GetOwnedHouses(character.Uuid)
						orderby h.ID
						select h).ToList();
					Vector3 vector = null;
					if (!string.IsNullOrWhiteSpace(character.Pos))
					{
						try
						{
							vector = JsonConvert.DeserializeObject<Vector3>(character.Pos);
						}
						catch
						{
							vector = null;
						}
					}
					vector = ((!(vector == null)) ? SpawnPlacementResolver.NormalizeOwnedPropertyZ(character.Uuid, vector) : Customization.GetSpawnPos(0));
					playerData.Add("Data", new Dictionary<string, object>
					{
						{ "UUID", character.Uuid },
						{
							"DeleteData",
							character.IsDelete ? (character.DeleteData.ToString() ?? "-") : "-"
						},
						{
							"FirstName",
							character.Firstname ?? ""
						},
						{
							"LastName",
							character.Lastname ?? ""
						},
						{
							"LVL",
							character.Lvl.GetValueOrDefault()
						},
						{
							"EXP",
							character.Exp.GetValueOrDefault()
						},
						{
							"FractionID",
							fractionMemberData?.Id ?? 0
						},
						{
							"OrganizationID",
							organizationMemberData?.Id ?? 0
						},
						{
							"houseId",
							(list2.Count > 0) ? "+" : "-"
						},
						{
							"Money",
							character.Money.GetValueOrDefault()
						},
						{
							"Bank",
							Bank.GetBalance(character.Bank.GetValueOrDefault())
						}
					});
					Dictionary<string, object> dictionary = new Dictionary<string, object>();
					dictionary.Add("last", new
					{
						Position = vector,
						Name = "Точка выхода"
					});
					if (list2.Count == 1)
					{
						dictionary.Add("house", new
						{
							Position = list2[0].Position,
							Name = $"Дом #{list2[0].ID}"
						});
					}
					else
					{
						foreach (House item2 in list2)
						{
							dictionary.Add($"house_{item2.ID}", new
							{
								Position = item2.Position,
								Name = $"Дом #{item2.ID}"
							});
						}
					}
					if (fractionMemberData != null && fractionMemberData.Id > 0 && NeptuneEvo.Fractions.Manager.FractionSpawns.TryGetValue(fractionMemberData.Id, out Vector3 value2))
					{
						dictionary.Add("organization", new
						{
							Position = value2,
							Name = "Фракция"
						});
					}
					if (organizationMemberData != null && organizationMemberData.Id > 0)
					{
						OrganizationData organizationData = NeptuneEvo.Organizations.Manager.GetOrganizationData(organizationMemberData.Id);
						if (organizationData != null)
						{
							Vector3 position = new Vector3(-774.045, 311.2569, 85.70606);
							if (organizationData.HouseId != -1)
							{
								House house = HouseManager.Houses.FirstOrDefault((House h) => h.ID == organizationData.HouseId);
								if (house != null && house.Position != null && house.Position != null)
								{
									position = house.Position;
								}
							}
							dictionary.Add("family", new
							{
								Position = position,
								Name = "Семья"
							});
						}
					}
					Vector3 spawnPos = Customization.GetSpawnPos(Customization.GetNearestSpawnId(vector));
					dictionary.Add("default", new
					{
						Position = spawnPos,
						Name = "Спавн"
					});
					playerData.Add("Spawn", dictionary);
					charsData.Add(character.Uuid, playerData);
					if (!isReg)
					{
						continue;
					}
					sbyte? cutsceneGender = character.Gender;
					string cutsceneName = character.Firstname + " " + character.Lastname;
					Trigger.SetMainTask(() =>
					{
						if (!(player == null))
						{
							player.TriggerEvent("startWelcomeCutscene", cutsceneGender, cutsceneName);
						}
					}, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\LoadCharacter\\Repository.cs", 330);
				}
				catch (Exception ex)
				{
					Log.Write("LoadSlots(" + accountData.Login + ") Foreach Exception: " + ex.ToString());
				}
			}
			returnData.Add("charsSlot", accountData.Chars);
			returnData.Add("chars", charsData);
			string toslotsA0 = EventJson.Of(EventJson.From<ToslotsA0Payload>(returnData));
			string toslotsA1 = EventJson.Of(customizationsData);
			string toslotsA2 = EventJson.Of(clothesData);
			string toslotsA3 = EventJson.Of(accessoryData);
			string authLogin = accountData.Login;
			DateTime loadStartedAt = TestSpeedLoad;
			int generation = sessionData.SessionGeneration;
			slotsHandedToMain = true;
			Log.Write($"handshake toslots queued login={authLogin} gen={generation} player={player.Value}");
			Trigger.SetMainTask(() =>
			{
				try
				{
					if (!(player == null) && player.Exists)
					{
						SessionData sessionData2 = player.GetSessionData();
						if (sessionData2 != null && sessionData2.IsConnect)
						{
							if (sessionData2.SessionGeneration != generation)
							{
								Log.Write($"handshake toslots stale gen want={generation} have={sessionData2.SessionGeneration} login={authLogin}");
							}
							else if (sessionData2.EventsRejected)
							{
								Log.Write("handshake toslots denied EventsRejected login=" + authLogin);
								Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось открыть выбор персонажа. Перезайдите на сервер.", 5000);
							}
							else
							{
								CustomEventManager.ActivateSessionWire(player);
								if (!string.IsNullOrEmpty(sessionData2.EventWireSalt))
								{
									sessionData2.PendingToslotsArgs = null;
									ClientEvent.EventSync(player, "toslots", toslotsA0, toslotsA1, toslotsA2, toslotsA3);
									Log.Write($"handshake toslots sent login={authLogin} gen={generation}");
								}
								else if (!string.IsNullOrEmpty(sessionData2.EventWireSaltPending))
								{
									sessionData2.PendingToslotsArgs = new object[4] { toslotsA0, toslotsA1, toslotsA2, toslotsA3 };
									Log.Write($"handshake toslots pending-wire login={authLogin} gen={generation}");
								}
								else
								{
									Log.Write("handshake toslots denied no-wire-salt login=" + authLogin);
									Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Не удалось открыть выбор персонажа. Перезайдите на сервер.", 5000);
								}
								sessionData2.Clothes.Clear();
								sessionData2.Accessory.Clear();
								Log.Write($"[{DateTime.Now - loadStartedAt}] Auth to ({authLogin})");
							}
						}
					}
				}
				catch (Exception arg)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.Center, LangFunc.GetText(LangType.Ru, DataName.CharDataGetError), 5000);
					Log.Write($"LoadSlots MainTask Exception: {arg}");
				}
				finally
				{
					SessionData sessionData3 = player?.GetSessionData();
					if (sessionData3 != null)
					{
						sessionData3.ArmorSkinSelectPreview = null;
						sessionData3.IsLoadCharacterInProgress = false;
					}
				}
			}, "Load", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\LoadCharacter\\Repository.cs", 356);
		}
		catch (Exception ex2)
		{
			Notify.Send(player, NotifyType.Error, NotifyPosition.Center, LangFunc.GetText(LangType.Ru, DataName.CharDataGetError), 5000);
			Log.Write("LoadSlots Exception: " + ex2.ToString());
		}
		finally
		{
			if (!slotsHandedToMain && sessionData != null)
			{
				sessionData.ArmorSkinSelectPreview = null;
				sessionData.IsLoadCharacterInProgress = false;
			}
		}
	}
}
