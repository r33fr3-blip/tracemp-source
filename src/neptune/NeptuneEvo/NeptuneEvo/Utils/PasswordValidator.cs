using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeptuneEvo.Utils.Sync;

namespace NeptuneEvo.Utils;

public static class PasswordValidator
{
	public const int MinLength = 8;

	public const int MaxLength = 64;

	private static readonly Regex AllowedChars = new Regex("^[a-zA-Z0-9!@#$%^&*()_+=\\-`~]+$", RegexOptions.Compiled);

	private static readonly Regex HasLower = new Regex("[a-z]", RegexOptions.Compiled);

	private static readonly Regex HasUpper = new Regex("[A-Z]", RegexOptions.Compiled);

	private static readonly Regex HasDigit = new Regex("[0-9]", RegexOptions.Compiled);

	private static readonly Regex HasSpecial = new Regex("[!@#$%^&*()_+=\\-`~]", RegexOptions.Compiled);

	private static readonly HashSet<string> Blocklist = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"password", "password1", "12345678", "123456789", "qwerty12", "qwerty123", "admin123", "letmein1", "welcome1", "monkey12",
		"dragon12", "master1", "sunshine", "princess", "football", "baseball", "iloveyou", "trustno1", "access12", "passw0rd",
		"p@ssw0rd", "qwe12345", "1q2w3e4r", "zaq12wsx", "Welcome1!", "Summer12!", "Winter12!", "January1!", "Moscow12!", "Russia12!",
		"Player12!", "Server12!", "Qwerty1!x", "Asdf123!"
	};

	private const string GenLower = "abcdefghijklmnopqrstuvwxyz";

	private const string GenUpper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

	private const string GenDigit = "0123456789";

	private const string GenSpecial = "!@#$%^&*()_+=`-~";

	public static string? GenerateCompliantRandom(int targetLength, string loginOrNull, int maxAttempts = 1088)
	{
		int num = targetLength;
		if (num < 8)
		{
			num = 8;
		}
		if (num > 64)
		{
			num = 64;
		}
		for (int i = 0; i < maxAttempts; i++)
		{
			string text = GenerateRandomCandidate(num);
			if (Validate(text, loginOrNull) == PasswordValidationCode.Valid)
			{
				return text;
			}
		}
		return null;
	}

	private static string GenerateRandomCandidate(int len)
	{
		string text = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!@#$%^&*()_+=`-~";
		char[] array = new char[len];
		array[0] = "abcdefghijklmnopqrstuvwxyz"[ThreadSafeRandom.Next("abcdefghijklmnopqrstuvwxyz".Length)];
		array[1] = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"[ThreadSafeRandom.Next("ABCDEFGHIJKLMNOPQRSTUVWXYZ".Length)];
		array[2] = "0123456789"[ThreadSafeRandom.Next("0123456789".Length)];
		array[3] = "!@#$%^&*()_+=`-~"[ThreadSafeRandom.Next("!@#$%^&*()_+=`-~".Length)];
		for (int i = 4; i < len; i++)
		{
			array[i] = text[ThreadSafeRandom.Next(text.Length)];
		}
		Shuffle(array);
		return new string(array);
	}

	private static void Shuffle(char[] a)
	{
		for (int num = a.Length - 1; num > 0; num--)
		{
			int num2 = ThreadSafeRandom.Next(num + 1);
			ref char reference = ref a[num];
			ref char reference2 = ref a[num2];
			char c = a[num2];
			char c2 = a[num];
			reference = c;
			reference2 = c2;
		}
	}

	public static PasswordValidationCode Validate(string password, string loginOrNull)
	{
		if (password == null)
		{
			return PasswordValidationCode.Empty;
		}
		string text = password.Trim();
		if (text.Length == 0)
		{
			return PasswordValidationCode.Empty;
		}
		if (text.Length < 8)
		{
			return PasswordValidationCode.TooShort;
		}
		if (text.Length > 64)
		{
			return PasswordValidationCode.TooLong;
		}
		if (!AllowedChars.IsMatch(text))
		{
			return PasswordValidationCode.InvalidChar;
		}
		if (!HasLower.IsMatch(text))
		{
			return PasswordValidationCode.MissingLower;
		}
		if (!HasUpper.IsMatch(text))
		{
			return PasswordValidationCode.MissingUpper;
		}
		if (!HasDigit.IsMatch(text))
		{
			return PasswordValidationCode.MissingDigit;
		}
		if (!HasSpecial.IsMatch(text))
		{
			return PasswordValidationCode.MissingSpecial;
		}
		if (Blocklist.Contains(text))
		{
			return PasswordValidationCode.TooCommon;
		}
		string text2 = loginOrNull?.Trim().ToLowerInvariant() ?? string.Empty;
		if (text2.Length >= 2 && text.ToLowerInvariant().Contains(text2))
		{
			return PasswordValidationCode.ContainsLogin;
		}
		return PasswordValidationCode.Valid;
	}

	public static string FormatMessage(PasswordValidationCode code)
	{
		return code switch
		{
			PasswordValidationCode.Empty => "Введите пароль.", 
			PasswordValidationCode.TooShort => $"Пароль не может быть короче {8} символов.", 
			PasswordValidationCode.TooLong => $"Пароль не может быть длиннее {64} символов.", 
			PasswordValidationCode.InvalidChar => "Пароль может содержать только латинские буквы, цифры и символы !@#$%^&*()_+-=`~", 
			PasswordValidationCode.MissingLower => "Пароль должен содержать хотя бы одну строчную латинскую букву.", 
			PasswordValidationCode.MissingUpper => "Пароль должен содержать хотя бы одну заглавную латинскую букву.", 
			PasswordValidationCode.MissingDigit => "Пароль должен содержать хотя бы одну цифру.", 
			PasswordValidationCode.MissingSpecial => "Пароль должен содержать хотя бы один спецсимвол: !@#$%^&*()_+-=`~", 
			PasswordValidationCode.TooCommon => "Этот пароль слишком распространённый. Придумайте другой.", 
			PasswordValidationCode.ContainsLogin => "Пароль не должен содержать ваш логин.", 
			_ => string.Empty, 
		};
	}
}
