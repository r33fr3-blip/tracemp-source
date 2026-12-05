using System;
using System.Collections.Generic;
using System.Threading;
using GTANetworkAPI;
using Localization;
using NeptuneEvo.Character;
using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.CustomEvents.Generated.Payloads;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.Accounts.NewPassword;

internal class Events : Script
{
	private static readonly nLog Log = new nLog("Accounts.NewPassword.Events");

	private static readonly Dictionary<int, DateTime> _lastChange = new Dictionary<int, DateTime>();

	[CustomEvent("server.gamemenu.security.changePassword")]
	private void ChangePassword(ExtPlayer player, string currentPlain, string newPlain)
	{
		if (!InboundArgs.server_gamemenu_security_changePasswordArgs.TryParse(new object[2] { currentPlain, newPlain }, out var dto, out var _))
		{
			ClientEvents.client_gta5devmenu_security_changePasswordResult(player, EventJson.Of(new Clientgta5devmenuSecurityChangePasswordResultA0Payload
			{
				ok = false,
				err = "fail"
			}));
			return;
		}
		currentPlain = dto.A0;
		newPlain = dto.A1;
		if (Trigger.SetPlayerLifecycleTask(player, async (ExtPlayer live, CancellationToken ct) =>
		{
			try
			{
				if (!live.IsCharacterData())
				{
					Trigger.SetMainTask(() =>
					{
						ClientEvents.client_gta5devmenu_security_changePasswordResult(live, EventJson.Of(new Clientgta5devmenuSecurityChangePasswordResultA0Payload
						{
							ok = false,
							err = "fail"
						}));
					}, "ChangePassword", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\NewPassword\\Events.cs", 42);
				}
				else if (live.GetAccountData() == null)
				{
					Trigger.SetMainTask(() =>
					{
						ClientEvents.client_gta5devmenu_security_changePasswordResult(live, EventJson.Of(new Clientgta5devmenuSecurityChangePasswordResultA0Payload
						{
							ok = false,
							err = "fail"
						}));
					}, "ChangePassword", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\NewPassword\\Events.cs", 49);
				}
				else
				{
					int value = live.Handle.Value;
					if (_lastChange.TryGetValue(value, out var value2) && (DateTime.Now - value2).TotalSeconds < 1.0)
					{
						Trigger.SetMainTask(() =>
						{
							ClientEvents.client_gta5devmenu_security_changePasswordResult(live, EventJson.Of(new Clientgta5devmenuSecurityChangePasswordResultA0Payload
							{
								ok = false,
								err = "ratelimit",
								wait = 1
							}));
						}, "ChangePassword", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\NewPassword\\Events.cs", 57);
					}
					else
					{
						_lastChange[value] = DateTime.Now;
						(Repository.ChangePasswordResult, PasswordValidationCode) tuple = await Repository.ChangePasswordWithCurrentAsync(live, currentPlain, newPlain);
						Repository.ChangePasswordResult item = tuple.Item1;
						PasswordValidationCode item2 = tuple.Item2;
						switch (item)
						{
						case Repository.ChangePasswordResult.Ok:
							Trigger.SetMainTask(() =>
							{
								ClientEvents.client_gta5devmenu_security_changePasswordResult(live, EventJson.Of(new Clientgta5devmenuSecurityChangePasswordResultA0Payload
								{
									ok = true
								}));
								Notify.Send(live, NotifyType.Alert, NotifyPosition.BottomCenter, LangFunc.GetText(LangType.Ru, DataName.PassChanged), 3000);
							}, "ChangePassword", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\NewPassword\\Events.cs", 67);
							break;
						case Repository.ChangePasswordResult.BadCurrent:
							Trigger.SetMainTask(() =>
							{
								ClientEvents.client_gta5devmenu_security_changePasswordResult(live, EventJson.Of(new Clientgta5devmenuSecurityChangePasswordResultA0Payload
								{
									ok = false,
									err = "password"
								}));
							}, "ChangePassword", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\NewPassword\\Events.cs", 75);
							break;
						case Repository.ChangePasswordResult.Same:
							Trigger.SetMainTask(() =>
							{
								ClientEvents.client_gta5devmenu_security_changePasswordResult(live, EventJson.Of(new Clientgta5devmenuSecurityChangePasswordResultA0Payload
								{
									ok = false,
									err = "same"
								}));
							}, "ChangePassword", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\NewPassword\\Events.cs", 79);
							break;
						case Repository.ChangePasswordResult.Policy:
						{
							string policyMsg = PasswordValidator.FormatMessage(item2);
							Trigger.SetMainTask(() =>
							{
								ClientEvents.client_gta5devmenu_security_changePasswordResult(live, EventJson.Of(new Clientgta5devmenuSecurityChangePasswordResultA0Payload
								{
									ok = false,
									err = "policy",
									msg = policyMsg
								}));
							}, "ChangePassword", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\NewPassword\\Events.cs", 84);
							break;
						}
						default:
							Trigger.SetMainTask(() =>
							{
								ClientEvents.client_gta5devmenu_security_changePasswordResult(live, EventJson.Of(new Clientgta5devmenuSecurityChangePasswordResultA0Payload
								{
									ok = false,
									err = "fail"
								}));
							}, "ChangePassword", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\NewPassword\\Events.cs", 88);
							break;
						}
					}
				}
			}
			catch (Exception arg)
			{
				Log.Write($"ChangePassword Exception: {arg}");
				Trigger.SetMainTask(() =>
				{
					ClientEvents.client_gta5devmenu_security_changePasswordResult(live, EventJson.Of(new Clientgta5devmenuSecurityChangePasswordResultA0Payload
					{
						ok = false,
						err = "fail"
					}));
				}, "ChangePassword", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\NewPassword\\Events.cs", 96);
			}
		}, default, 0, TaskQueueWorkPolicy.ExecuteAll, "ChangePassword", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Accounts\\NewPassword\\Events.cs", 36) == TaskQueueAdmitResult.Rejected)
		{
			ClientEvents.client_gta5devmenu_security_changePasswordResult(player, EventJson.Of(new Clientgta5devmenuSecurityChangePasswordResultA0Payload
			{
				ok = false,
				err = "fail"
			}));
		}
	}
}
