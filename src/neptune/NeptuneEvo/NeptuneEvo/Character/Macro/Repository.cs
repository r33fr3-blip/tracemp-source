using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Localization;
using NeptuneEvo.Character.Macro.Models;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.Core;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Fractions.Player;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Table.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.World;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Redage.SDK;

namespace NeptuneEvo.Character.Macro;

public static class Repository
{
	private static readonly nLog Log = new nLog("Character.Macro.Repository");

	private static readonly ConcurrentDictionary<string, long> Cooldowns = new ConcurrentDictionary<string, long>();

	private static readonly JsonSerializerSettings CompactJson = JsonDefaults.Apply(new JsonSerializerSettings
	{
		NullValueHandling = NullValueHandling.Ignore,
		DefaultValueHandling = DefaultValueHandling.Ignore
	});

	public static void ClearCooldownsForUuid(int uuid)
	{
		if (uuid <= 0)
		{
			return;
		}
		string value = $"{uuid}:";
		foreach (string key in Cooldowns.Keys)
		{
			if (key != null && key.StartsWith(value, StringComparison.Ordinal))
			{
				Cooldowns.TryRemove(key, out var _);
			}
		}
	}

	public static MacroData CreateEmpty()
	{
		return new MacroData
		{
			Slots = Enumerable.Repeat<MacroSlot>(null, 10).ToList()
		};
	}

	public static MacroData Parse(string json)
	{
		try
		{
			if (string.IsNullOrWhiteSpace(json) || json == "{}")
			{
				return CreateEmpty();
			}
			JToken jToken = JToken.Parse(json);
			if (jToken.Type != JTokenType.Object)
			{
				return CreateEmpty();
			}
			JObject jObject = (JObject)jToken;
			JToken jToken2 = jObject["s"] ?? jObject["slots"];
			MacroData macroData = CreateEmpty();
			if (jToken2 is JArray jArray)
			{
				for (int i = 0; i < Math.Min(jArray.Count, 10); i++)
				{
					macroData.Slots[i] = ParseSlot(jArray[i], i);
				}
			}
			else if (jToken2 is JObject jObject2)
			{
				foreach (JProperty item in jObject2.Properties())
				{
					if (int.TryParse(item.Name, out var result) && result >= 0 && result < 10)
					{
						macroData.Slots[result] = ParseSlot(item.Value, result);
					}
				}
			}
			macroData.HudOrder = ParseIndexArray(jObject["o"] ?? jObject["hudOrder"]);
			macroData.ListOrder = ParseIndexArray(jObject["l"] ?? jObject["listOrder"]);
			return macroData;
		}
		catch (Exception arg)
		{
			Log.Write($"Parse Exception: {arg}");
			return CreateEmpty();
		}
	}

	private static List<int> ParseIndexArray(JToken? token)
	{
		List<int> list = new List<int>();
		if (token == null || token.Type != JTokenType.Array)
		{
			return list;
		}
		foreach (JToken item in (IEnumerable<JToken>)token)
		{
			if (int.TryParse(item?.ToString(), out var result) && result >= 0 && result < 10)
			{
				list.Add(result);
			}
		}
		return list;
	}

	private static MacroSlot? ParseSlot(JToken token, int index)
	{
		if (token == null || token.Type == JTokenType.Null)
		{
			return null;
		}
		if (token.Type != JTokenType.Object)
		{
			return null;
		}
		JObject jObject = (JObject)token;
		JToken jToken = jObject["st"] ?? jObject["steps"];
		if (jToken == null || jToken.Type != JTokenType.Array)
		{
			return null;
		}
		List<MacroStep> list = new List<MacroStep>();
		foreach (JToken item in (IEnumerable<JToken>)jToken)
		{
			MacroStep macroStep = ParseStep(item);
			if (macroStep != null)
			{
				list.Add(macroStep);
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		string text = SanitizeName((string?)(jObject["n"] ?? jObject["name"]));
		if (string.IsNullOrWhiteSpace(text))
		{
			text = $"Макрос {index + 1}";
		}
		int? hud = null;
		JToken jToken2 = jObject["h"] ?? jObject["showInHud"];
		if (jToken2 != null)
		{
			if (jToken2.Type == JTokenType.Boolean)
			{
				hud = (jToken2.Value<bool>() ? 1 : 0);
			}
			else if (jToken2.Type == JTokenType.Integer)
			{
				hud = ((jToken2.Value<int>() != 0) ? 1 : 0);
			}
		}
		return new MacroSlot
		{
			Name = text,
			Steps = list,
			Hud = hud
		};
	}

	private static MacroStep? ParseStep(JToken token)
	{
		if (token == null || token.Type != JTokenType.Object)
		{
			return null;
		}
		JObject jObject = (JObject)token;
		string text = ((string?)(jObject["t"] ?? jObject["type"]))?.Trim().ToLowerInvariant();
		if ((text == "d" || text == "delay") ? true : false)
		{
			int val = ((int?)jObject["m"]) ?? ((int?)jObject["ms"]) ?? 200;
			val = Math.Max(200, Math.Min(5000, val));
			return new MacroStep
			{
				Type = "d",
				Ms = val
			};
		}
		if ((!(text == "c") && !(text == "chat")) || 1 == 0)
		{
			return null;
		}
		string text2 = ((string?)(jObject["c"] ?? jObject["cmd"]))?.Trim().ToLowerInvariant();
		string text3 = SanitizeText((string?)(jObject["x"] ?? jObject["text"]));
		if (string.IsNullOrWhiteSpace(text2) || string.IsNullOrWhiteSpace(text3))
		{
			return null;
		}
		return new MacroStep
		{
			Type = "c",
			Cmd = text2,
			Text = text3
		};
	}

	public static string Serialize(MacroData? data)
	{
		List<MacroSlot> list = data?.Slots ?? CreateEmpty().Slots;
		int num = list.Count - 1;
		while (num >= 0 && list[num] == null)
		{
			num--;
		}
		if (num < 0)
		{
			return "{}";
		}
		return JsonConvert.SerializeObject(new MacroData
		{
			Slots = list.Take(num + 1).ToList(),
			HudOrder = (data?.HudOrder ?? new List<int>()),
			ListOrder = (data?.ListOrder ?? new List<int>())
		}, CompactJson);
	}

	public static bool TryValidateAndNormalize(string json, out MacroData? data, out string? error)
	{
		data = null;
		error = null;
		bool flag;
		try
		{
			MacroData macroData = Parse(json);
			MacroData normalized = CreateEmpty();
			int num = 0;
			while (true)
			{
				if (num < 10)
				{
					MacroSlot macroSlot = macroData.Slots[num];
					if (macroSlot?.Steps != null && macroSlot.Steps.Count != 0)
					{
						List<MacroStep> list = macroSlot.Steps.Take(10).ToList();
						List<MacroStep> list2 = new List<MacroStep>();
						foreach (MacroStep item in list)
						{
							if (item == null || string.IsNullOrWhiteSpace(item.Type))
							{
								continue;
							}
							string text = item.Type.Trim().ToLowerInvariant();
							flag = ((text == "d" || text == "delay") ? true : false);
							if (flag)
							{
								int num2 = item.Ms;
								if (num2 < 200)
								{
									num2 = 200;
								}
								if (num2 > 5000)
								{
									num2 = 5000;
								}
								list2.Add(new MacroStep
								{
									Type = "d",
									Ms = num2
								});
								continue;
							}
							flag = ((text == "c" || text == "chat") ? true : false);
							if (!flag)
							{
								continue;
							}
							string text2 = (item.Cmd ?? "").Trim().ToLowerInvariant();
							if (!MacroSettings.AllowedCommands.Contains(text2))
							{
								error = "Недопустимая команда в макросе.";
								flag = false;
								goto end_IL_0265;
							}
							string text3 = SanitizeText(item.Text);
							if (!string.IsNullOrWhiteSpace(text3))
							{
								if (text3.StartsWith("/"))
								{
									error = "Текст шага не должен начинаться с /.";
									flag = false;
									goto end_IL_0265;
								}
								list2.Add(new MacroStep
								{
									Type = "c",
									Cmd = text2,
									Text = text3
								});
							}
						}
						if (list2.Count != 0)
						{
							string text4 = SanitizeName(macroSlot.Name);
							if (string.IsNullOrWhiteSpace(text4))
							{
								text4 = $"Макрос {num + 1}";
							}
							normalized.Slots[num] = new MacroSlot
							{
								Name = text4,
								Steps = list2,
								Hud = macroSlot.Hud
							};
						}
					}
					num++;
					continue;
				}
				normalized.HudOrder = ParseIndexArray(JToken.FromObject(macroData.HudOrder ?? new List<int>())).FindAll((int index) =>
				{
					MacroSlot macroSlot2 = normalized.Slots[index];
					return macroSlot2 != null && macroSlot2.Hud == 1;
				});
				normalized.ListOrder = ParseIndexArray(JToken.FromObject(macroData.ListOrder ?? new List<int>())).FindAll((int index) => normalized.Slots[index] != null);
				for (int num3 = 0; num3 < 10; num3++)
				{
					if (normalized.Slots[num3] != null && !normalized.ListOrder.Contains(num3))
					{
						normalized.ListOrder.Add(num3);
					}
				}
				data = normalized;
				flag = true;
				break;
				continue;
				end_IL_0265:
				break;
			}
		}
		catch (Exception arg)
		{
			Log.Write($"TryValidateAndNormalize Exception: {arg}");
			error = "Некорректные данные макросов.";
			flag = false;
		}
		return flag;
	}

	private static string SanitizeText(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		string text2 = text.Replace("\r", " ").Replace("\n", " ").Trim();
		if (text2.Length > 128)
		{
			text2 = text2.Substring(0, 128);
		}
		return text2;
	}

	private static string SanitizeName(string? name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return "";
		}
		string text = Regex.Replace(name.Trim(), "[\\r\\n\\t]+", " ");
		if (text.Length > 32)
		{
			text = text.Substring(0, 32);
		}
		return text;
	}

	public static void Save(ExtPlayer player, string json)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData != null)
			{
				if (!TryValidateAndNormalize(json, out MacroData data, out string error) || data == null)
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, error ?? "Ошибка сохранения макросов.", 3000);
					return;
				}
				string text = Serialize(data);
				characterData.ConfigData.MacroData = text;
				PushInit(player, text);
				Notify.Send(player, NotifyType.Success, NotifyPosition.BottomCenter, "Макросы сохранены.", 2000);
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Save Exception: {arg}");
		}
	}

	public static string GetUiFlagsJson(ExtPlayer player)
	{
		bool value = player.IsFractionAccess(RankToAccess.Dep, notify: false);
		bool value2 = player.IsFractionAccess(RankToAccess.Gov, notify: false);
		return JsonConvert.SerializeObject(new Dictionary<string, int>
		{
			["dep"] = (value ? 1 : 0),
			["gov"] = (value2 ? 1 : 0)
		});
	}

	public static void PushInit(ExtPlayer player, string macroJson)
	{
		ClientEvents.client_macroStore_init(player, string.IsNullOrEmpty(macroJson) ? "{}" : macroJson, GetUiFlagsJson(player));
	}

	public static void PushFlags(ExtPlayer player)
	{
		ClientEvents.client_macroStore_flags(player, GetUiFlagsJson(player));
	}

	public static void Execute(ExtPlayer player, byte slotIndex)
	{
		try
		{
			if (slotIndex >= 10)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			CharacterData characterData = player.GetCharacterData();
			if (sessionData == null || characterData == null)
			{
				return;
			}
			if (!CanExecute(player, sessionData, characterData, out string reason))
			{
				if (!string.IsNullOrEmpty(reason))
				{
					Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, reason, 3000);
				}
				return;
			}
			MacroSlot macroSlot = Parse(characterData.ConfigData.MacroData).Slots[slotIndex];
			if (macroSlot?.Steps == null || macroSlot.Steps.Count == 0)
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Слот макроса пуст.", 2000);
				return;
			}
			int uUID = characterData.UUID;
			string key = $"{uUID}:{slotIndex}";
			long num = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			if (Cooldowns.TryGetValue(key, out var value) && num - value < 3000)
			{
				double num2 = Math.Ceiling((double)(3000 - (num - value)) / 1000.0);
				Notify.Send(player, NotifyType.Warning, NotifyPosition.BottomCenter, $"Подождите {num2} сек. перед повторным запуском.", 2500);
			}
			else
			{
				Cooldowns[key] = num;
				GameLog.AddInfo($"(Macro) player({uUID}) slot={slotIndex + 1} steps={macroSlot.Steps.Count}");
				RunStepsAsync(player, macroSlot.Steps.ToList());
			}
		}
		catch (Exception arg)
		{
			Log.Write($"Execute Exception: {arg}");
		}
	}

	private static bool CanExecute(ExtPlayer player, SessionData sessionData, CharacterData characterData, out string? reason)
	{
		reason = null;
		if (characterData.Unmute > 0)
		{
			reason = LangFunc.GetText(LangType.Ru, DataName.YouMutedMins, DurationFormat.FromSeconds(characterData.Unmute));
			return false;
		}
		if (sessionData.DeathData.InDeath)
		{
			reason = "Нельзя использовать макросы в этом состоянии.";
			return false;
		}
		if (sessionData.CuffedData.Cuffed)
		{
			reason = LangFunc.GetText(LangType.Ru, DataName.IsCuffed);
			return false;
		}
		return true;
	}

	private static async Task RunStepsAsync(ExtPlayer player, List<MacroStep> steps)
	{
		try
		{
			foreach (MacroStep step in steps)
			{
				bool flag = player == null;
				if (!flag)
				{
					flag = !(await Main.ExistsOnMainAsync(player).ConfigureAwait(continueOnCapturedContext: false));
				}
				if (flag)
				{
					return;
				}
				string text = (step.Type ?? "").Trim().ToLowerInvariant();
				if ((text == "d" || text == "delay") ? true : false)
				{
					int num = ((step.Ms > 0) ? step.Ms : 0);
					if (num > 0)
					{
						await Task.Delay(num);
					}
				}
				else if ((text == "c" || text == "chat") ? true : false)
				{
					if (await Trigger.RunOnMainThreadAsync(() =>
					{
						if (player == null || !player.Exists)
						{
							return true;
						}
						SessionData sessionData = player.GetSessionData();
						CharacterData characterData = player.GetCharacterData();
						if (sessionData == null || characterData == null)
						{
							return true;
						}
						if (!CanExecute(player, sessionData, characterData, out string _))
						{
							return true;
						}
						ExecuteChatStep(player, sessionData, characterData, step);
						return false;
					}, "RunStepsAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Character\\Macro\\Repository.cs", 451))
					{
						return;
					}
					await Task.Delay(150);
				}
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RunStepsAsync Exception: {arg}");
		}
	}

	private static void ExecuteChatStep(ExtPlayer player, SessionData sessionData, CharacterData characterData, MacroStep step)
	{
		string text = (step.Cmd ?? "").Trim().ToLowerInvariant();
		string text2 = SanitizeText(step.Text);
		if (string.IsNullOrWhiteSpace(text2))
		{
			return;
		}
		text2 = Main.RainbowExploit(text2);
		if (text == null)
		{
			return;
		}
		switch (text.Length)
		{
		case 2:
			switch (text[0])
			{
			case 'm':
				if (text == "me")
				{
					Commands.CMD_chatMe(player, text2);
				}
				break;
			case 'd':
				if (text == "do")
				{
					Commands.CMD_chatDo(player, text2);
				}
				break;
			case 'i':
				if (text == "ic")
				{
					ExecuteIcChat(player, sessionData, characterData, text2);
				}
				break;
			}
			break;
		case 3:
			switch (text[0])
			{
			case 't':
				if (text == "try")
				{
					Commands.CMD_chatTry(player, text2);
				}
				break;
			case 'd':
				if (text == "dep")
				{
					Commands.CMD_govFracChat(player, text2);
				}
				break;
			case 'g':
				if (text == "gov")
				{
					Commands.CMD_gov(player, text2);
				}
				break;
			}
			break;
		case 1:
			if (text == "b")
			{
				Commands.CMD_chatB(player, text2);
			}
			break;
		}
	}

	private static void ExecuteIcChat(ExtPlayer player, SessionData sessionData, CharacterData characterData, string message)
	{
		string message2 = message;
		if (!Main.TryAcceptPlayerChat(player, ref message2) || message2 == null)
		{
			return;
		}
		message = message2;
		if (Main.stringDefaultBlock.Any((string c) => message.ToLower().Contains(c)))
		{
			return;
		}
		int[] value = new int[1] { player.Value };
		string a = "{name}: " + message;
		if (characterData.AdminLVL > 0 && characterData.ConfigData.AdminOption.RedName)
		{
			a = "(( Администратор {name}: " + message + " ))";
		}
		foreach (ExtPlayer item in Main.GetPlayersInRadiusOfPosition(player.Position, 10f, UpdateData.GetPlayerDimension(player)))
		{
			ClientEvents.sendRPMessage(item, "chat", a, EventJson.Of(value));
			ChatHeadOverlay.SendOverlayMessage(item, player.Value, ChatHeadOverlay.MessageType.Message, message);
		}
		if (sessionData.VoiceData.CallingState == "talk")
		{
			ExtPlayer target = sessionData.VoiceData.Target;
			CharacterData characterData2 = (((object)target != null) ? target.GetCharacterData() : null);
			if (target != null && characterData2 != null)
			{
				Trigger.SendChatMessage(target, "[В телефоне]: " + message);
				GameLog.AddInfo($"(CChat) player({characterData.UUID}) {message} -> player({characterData2.UUID})");
			}
		}
		else
		{
			GameLog.AddInfo($"(Chat) player({characterData.UUID}) {message}");
		}
	}
}
