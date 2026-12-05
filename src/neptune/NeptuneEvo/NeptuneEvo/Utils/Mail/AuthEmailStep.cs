using NeptuneEvo.CustomEvents;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Utils.Mail;

public static class AuthEmailStep
{
	public static object Payload(int step, string? reason = null, int waitSeconds = 0, string? purpose = null, bool deferrable = false, string? message = null)
	{
		return new
		{
			step = step,
			reason = (reason ?? ""),
			waitSeconds = waitSeconds,
			purpose = (purpose ?? ""),
			deferrable = deferrable,
			message = (message ?? "")
		};
	}

	public static void AuthCode(ExtPlayer player, int step, string? reason = null, int waitSeconds = 0, string? purpose = null, string? message = null)
	{
		ClientEvents.authcodestep(player, Payload(step, reason, waitSeconds, purpose, deferrable: false, message));
	}

	public static void TotpRecover(ExtPlayer player, int step, string? reason = null, int waitSeconds = 0, string? message = null)
	{
		ClientEvents.totprecoverstep(player, Payload(step, reason, waitSeconds, null, deferrable: false, message));
	}

	public static void EmailFix(ExtPlayer player, int step, string? reason = null, int waitSeconds = 0, bool deferrable = false, string? message = null)
	{
		ClientEvents.emailfixstep(player, Payload(step, reason, waitSeconds, null, deferrable, message));
	}

	public static void EmailFixInGame(ExtPlayer player, int step, string? reason = null, int waitSeconds = 0, string? message = null)
	{
		ClientEvents.emailfix_ingamestep(player, Payload(step, reason, waitSeconds, null, deferrable: false, message));
	}

	public static void Recovery(ExtPlayer player, int step, string? reason = null, int waitSeconds = 0, string? message = null)
	{
		ClientEvents.restorepassstep(player, EventJson.Of(new
		{
			step = step,
			reason = (reason ?? ""),
			waitSeconds = waitSeconds,
			purpose = "",
			deferrable = false,
			message = (message ?? "")
		}));
	}

	public static void KeepSentClearBusy(ExtPlayer player, AuthEmailGate gate, bool inGame = false, string? purpose = null)
	{
		Emit(player, gate, 1, "sent", 0, inGame, purpose, null);
	}

	public static void RejectKeepSent(ExtPlayer player, AuthEmailGate gate, string message, bool inGame = false, string? purpose = null)
	{
		Emit(player, gate, 1, "bind_rejected", 0, inGame, purpose, message);
	}

	public static void GateComplete(ExtPlayer player, AuthEmailGate gate, bool inGame = false, string? purpose = null)
	{
		Emit(player, gate, 0, "gate_complete", 0, inGame, purpose, null);
	}

	private static void Emit(ExtPlayer player, AuthEmailGate gate, int step, string reason, int waitSeconds, bool inGame, string? purpose, string? message)
	{
		switch (gate)
		{
		case AuthEmailGate.AuthCode:
			AuthCode(player, step, reason, waitSeconds, purpose, message);
			break;
		case AuthEmailGate.TotpRecover:
			TotpRecover(player, step, reason, waitSeconds, message);
			break;
		case AuthEmailGate.EmailFix:
			if (inGame)
			{
				EmailFixInGame(player, step, reason, waitSeconds, message);
			}
			else
			{
				EmailFix(player, step, reason, waitSeconds, deferrable: false, message);
			}
			break;
		}
	}
}
