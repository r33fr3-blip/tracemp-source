using System;
using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace NeptuneEvo.Utils;

public static class PasswordArgon2Hasher
{
	private const int SaltSize = 16;

	private const int HashSize = 32;

	private const int DegreeOfParallelism = 4;

	private const int MemorySizeKb = 65536;

	private const int Iterations = 4;

	public static string Hash(string plainPassword)
	{
		if (plainPassword == null)
		{
			throw new ArgumentNullException("plainPassword");
		}
		byte[] array = new byte[16];
		using (RandomNumberGenerator randomNumberGenerator = RandomNumberGenerator.Create())
		{
			randomNumberGenerator.GetBytes(array);
		}
		using Argon2id argon2id = new Argon2id(Encoding.UTF8.GetBytes(plainPassword));
		argon2id.Salt = array;
		argon2id.DegreeOfParallelism = 4;
		argon2id.MemorySize = 65536;
		argon2id.Iterations = 4;
		byte[] bytes = argon2id.GetBytes(32);
		return EncodePhc(array, bytes, 65536, 4, 4);
	}

	public static bool Verify(string phc, string plainPassword)
	{
		if (string.IsNullOrEmpty(phc) || plainPassword == null)
		{
			return false;
		}
		try
		{
			string[] array = phc.Split('$');
			if (array.Length < 6 || array[1] != "argon2id")
			{
				return false;
			}
			string obj = array[3];
			int memorySize = 65536;
			int iterations = 4;
			int degreeOfParallelism = 4;
			string[] array2 = obj.Split(',');
			foreach (string text in array2)
			{
				int num = text.IndexOf('=');
				if (num >= 0)
				{
					string text2 = text.Substring(0, num).Trim();
					string s = text.Substring(num + 1).Trim();
					int result2;
					int result3;
					if (text2 == "m" && int.TryParse(s, out var result))
					{
						memorySize = result;
					}
					else if (text2 == "t" && int.TryParse(s, out result2))
					{
						iterations = result2;
					}
					else if (text2 == "p" && int.TryParse(s, out result3))
					{
						degreeOfParallelism = result3;
					}
				}
			}
			byte[] salt = Convert.FromBase64String(array[4]);
			byte[] array3 = Convert.FromBase64String(array[5]);
			using Argon2id argon2id = new Argon2id(Encoding.UTF8.GetBytes(plainPassword));
			argon2id.Salt = salt;
			argon2id.DegreeOfParallelism = degreeOfParallelism;
			argon2id.MemorySize = memorySize;
			argon2id.Iterations = iterations;
			return CryptographicOperations.FixedTimeEquals(argon2id.GetBytes(array3.Length), array3);
		}
		catch
		{
			return false;
		}
	}

	private static string EncodePhc(byte[] salt, byte[] hash, int memoryKb, int iterations, int parallelism)
	{
		string text = Convert.ToBase64String(salt);
		string text2 = Convert.ToBase64String(hash);
		return $"$argon2id$v=19$m={memoryKb},t={iterations},p={parallelism}${text}${text2}";
	}
}
