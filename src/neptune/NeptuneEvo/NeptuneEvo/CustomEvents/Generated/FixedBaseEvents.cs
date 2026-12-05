using System;
using System.Collections.Generic;

namespace NeptuneEvo.CustomEvents.Generated;

public static class FixedBaseEvents
{
	public static readonly HashSet<string> PreAuthLogical = new HashSet<string>(StringComparer.Ordinal)
	{
		"server.startGame", "server.device", "signin", "signin_totp", "signin_totp_cancel", "signup", "registration_cancel", "restorepass", "totprecover", "authcode",
		"server.email.confirm", "selectchar", "server.accounts.load_character", "server.creator.ready", "server.creator.cancel", "server.events.detected", "client_trycatch", "kickclient", "server.anticheat.tac", "server.sessionWire.ack"
	};

	public static readonly HashSet<string> BootstrapS2cLogical = new HashSet<string>(StringComparer.Ordinal)
	{
		"client.start", "client.eventToken.reissued", "client.device.request", "client.sessionWire.activate", "client.pack.unwrap", "client.init.cef", "client.init", "client.kick", "client.ban", "client.hardban",
		"client.connect.progress", "client.auth", "client.auth.totpRequired", "client.auth.codeRequired", "client.auth.emailFixRequired", "restorepassstep", "client.auth.creator_open", "client.AuthTotpBack", "client.registration.error", "client.registration.accountExists",
		"client.registration.sendEmail", "client.registration.emailConfirmed", "client.closeAll", "queue.text", "DateTime", "SetWeather", "SetWeatherCMD", "restart", "notify"
	};

	public static readonly HashSet<string> FixedBaseLogical = new HashSet<string>(StringComparer.Ordinal)
	{
		"client.start", "client.eventToken.reissued", "client.device.request", "client.sessionWire.activate", "client.pack.unwrap", "client.init.cef", "client.init", "client.kick", "client.ban", "client.hardban",
		"client.connect.progress", "client.auth", "client.auth.totpRequired", "client.auth.codeRequired", "client.auth.emailFixRequired", "restorepassstep", "client.auth.creator_open", "client.AuthTotpBack", "client.registration.error", "client.registration.accountExists",
		"client.registration.sendEmail", "client.registration.emailConfirmed", "client.closeAll", "queue.text", "DateTime", "SetWeather", "SetWeatherCMD", "restart", "notify", "server.startGame",
		"server.device", "signin", "signin_totp", "signin_totp_cancel", "signup", "registration_cancel", "restorepass", "totprecover", "authcode", "server.email.confirm",
		"selectchar", "server.accounts.load_character", "server.creator.ready", "server.creator.cancel", "server.events.detected", "client_trycatch", "kickclient", "server.anticheat.tac", "server.sessionWire.ack"
	};

	public static bool IsFixedBaseLogical(string logical)
	{
		if (!string.IsNullOrEmpty(logical))
		{
			return FixedBaseLogical.Contains(logical);
		}
		return false;
	}

	public static bool IsPreAuthLogical(string logical)
	{
		if (!string.IsNullOrEmpty(logical))
		{
			return PreAuthLogical.Contains(logical);
		}
		return false;
	}
}
