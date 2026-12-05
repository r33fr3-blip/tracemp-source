namespace NeptuneEvo.Utils;

public enum PasswordValidationCode
{
	Valid,
	Empty,
	TooShort,
	TooLong,
	InvalidChar,
	MissingLower,
	MissingUpper,
	MissingDigit,
	MissingSpecial,
	TooCommon,
	ContainsLogin
}
