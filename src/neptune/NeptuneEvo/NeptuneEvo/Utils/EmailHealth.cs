namespace NeptuneEvo.Utils;

public static class EmailHealth
{
	public static bool IsDeliverable(string? email)
	{
		if (string.IsNullOrWhiteSpace(email))
		{
			return false;
		}
		string canonical;
		return EmailValidator.Validate(email, out canonical) != EmailValidationCode.InvalidFormat;
	}

	public static bool IsPolicyCompliant(string? email)
	{
		if (string.IsNullOrWhiteSpace(email))
		{
			return false;
		}
		return EmailValidator.Validate(email) == EmailValidationCode.Valid;
	}

	public static string DescribeIssue(string? email)
	{
		if (string.IsNullOrWhiteSpace(email))
		{
			return "empty";
		}
		EmailValidationCode emailValidationCode = EmailValidator.Validate(email, out string _);
		return emailValidationCode switch
		{
			EmailValidationCode.Valid => "ok", 
			EmailValidationCode.InvalidFormat => "invalid_format", 
			EmailValidationCode.DomainNotAllowed => "domain_not_allowed", 
			EmailValidationCode.MustMatchCanonical => "must_match_canonical", 
			_ => emailValidationCode.ToString(), 
		};
	}

	public static string? ExtractDomain(string? email)
	{
		if (string.IsNullOrWhiteSpace(email))
		{
			return null;
		}
		int num = email.Trim().ToLowerInvariant().LastIndexOf('@');
		if (num <= 0 || num >= email.Length - 1)
		{
			return null;
		}
		return email.Substring(num + 1).Trim().ToLowerInvariant();
	}
}
