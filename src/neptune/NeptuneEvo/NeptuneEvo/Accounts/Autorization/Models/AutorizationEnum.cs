namespace NeptuneEvo.Accounts.Autorization.Models;

public enum AutorizationEnum
{
	Already,
	Authorized,
	Refused,
	SclubError,
	SclubTaken,
	SclubInvalid,
	Error,
	LoadingError,
	Banned,
	MaxSlots,
	NeedsTotp,
	NeedsScBind,
	NeedsGate,
	DeviceLocked,
	NeedRegister,
	IdentityUnavailable,
	DeviceSerialInvalid
}
