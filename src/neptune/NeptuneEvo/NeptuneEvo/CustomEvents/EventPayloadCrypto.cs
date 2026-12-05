using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using GTANetworkAPI;
using NeptuneEvo.Handles;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RAGE;

namespace NeptuneEvo.CustomEvents;

public static class EventPayloadCrypto
{
	public const string Info = "neptune.payload.v1";

	public const int KeyLen = 32;

	public const int NonceLen = 12;

	public const int TagLen = 16;

	public const byte NonceDirS2C = 2;

	public const string ChunkTag = "__npc";

	public const string EntityRefKey = "__ne";

	public const int MaxSealedBlobChars = 6000;

	public const int SealedBlobChunkChars = 4000;

	public const int ChunkMaxTotal = 256;

	public const byte NonceDirC2S = 1;

	public static byte[]? ParseSaltHex(string saltHex)
	{
		if (string.IsNullOrEmpty(saltHex) || (saltHex.Length & 1) != 0)
		{
			return null;
		}
		try
		{
			byte[] array = new byte[saltHex.Length / 2];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = Convert.ToByte(saltHex.Substring(i * 2, 2), 16);
			}
			return array;
		}
		catch
		{
			return null;
		}
	}

	public static byte[]? DeriveKey(string token, byte[] saltBytes)
	{
		if (saltBytes == null || saltBytes.Length == 0)
		{
			return null;
		}
		byte[] bytes = Encoding.UTF8.GetBytes(token ?? string.Empty);
		byte[] bytes2 = Encoding.UTF8.GetBytes("neptune.payload.v1");
		return HkdfSha256(bytes, saltBytes, bytes2, 32);
	}

	public static string Seal(byte[] key, object[] args)
	{
		if (key == null || key.Length != 32)
		{
			throw new ArgumentException("payload key");
		}
		byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(EncodeArgsForSeal(args)));
		byte[] array = new byte[12]
		{
			2, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0
		};
		using (RandomNumberGenerator randomNumberGenerator = RandomNumberGenerator.Create())
		{
			randomNumberGenerator.GetBytes(array, 1, 11);
		}
		byte[] array2 = new byte[bytes.Length];
		byte[] array3 = new byte[16];
		using (AesGcm aesGcm = new AesGcm(key))
		{
			aesGcm.Encrypt(array, bytes, array2, array3);
		}
		byte[] array4 = new byte[12 + array2.Length + 16];
		Buffer.BlockCopy(array, 0, array4, 0, 12);
		Buffer.BlockCopy(array2, 0, array4, 12, array2.Length);
		Buffer.BlockCopy(array3, 0, array4, 12 + array2.Length, 16);
		return ToBase64Url(array4);
	}

	public static bool TryReadC2sCounter(byte[] nonce, out ulong counter)
	{
		counter = 0uL;
		if (nonce == null || nonce.Length != 12 || nonce[0] != 1)
		{
			return false;
		}
		ulong num = 0uL;
		for (int i = 1; i < 12; i++)
		{
			num = (num << 8) | nonce[i];
		}
		counter = num;
		return counter != 0;
	}

	public static bool TryParseChunkFrame(object?[] opened, out int frameId, out int index, out int total, out string? part)
	{
		frameId = 0;
		index = 0;
		total = 0;
		part = null;
		if (opened == null || opened.Length != 5)
		{
			return false;
		}
		if (!(opened[0] is string text) || text != "__npc")
		{
			return false;
		}
		try
		{
			frameId = Convert.ToInt32(opened[1]);
			index = Convert.ToInt32(opened[2]);
			total = Convert.ToInt32(opened[3]);
		}
		catch
		{
			return false;
		}
		if (!(opened[4] is string text2) || total < 1 || index < 0 || index >= total)
		{
			return false;
		}
		part = text2;
		return true;
	}

	public static object?[]? Open(byte[] key, string blob)
	{
		byte[] nonceOut;
		return Open(key, blob, out nonceOut);
	}

	public static object?[]? Open(byte[] key, string blob, out byte[]? nonceOut)
	{
		nonceOut = null;
		if (key == null || key.Length != 32 || string.IsNullOrEmpty(blob))
		{
			return null;
		}
		byte[] array;
		try
		{
			array = FromBase64Url(blob);
		}
		catch
		{
			return null;
		}
		if (array == null || array.Length < 28)
		{
			return null;
		}
		byte[] array2 = new byte[12];
		Buffer.BlockCopy(array, 0, array2, 0, 12);
		int num = array.Length - 12 - 16;
		if (num < 0)
		{
			return null;
		}
		byte[] array3 = new byte[num];
		byte[] array4 = new byte[16];
		Buffer.BlockCopy(array, 12, array3, 0, num);
		Buffer.BlockCopy(array, 12 + num, array4, 0, 16);
		byte[] array5 = new byte[num];
		try
		{
			using AesGcm aesGcm = new AesGcm(key);
			aesGcm.Decrypt(array2, array3, array4, array5);
		}
		catch
		{
			return null;
		}
		try
		{
			JArray jArray = JArray.Parse(Encoding.UTF8.GetString(array5));
			object[] array6 = new object[jArray.Count];
			for (int i = 0; i < jArray.Count; i++)
			{
				array6[i] = ReviveArg(ConvertToken(jArray[i]));
			}
			nonceOut = array2;
			return array6;
		}
		catch
		{
			return null;
		}
	}

	public static object?[] ReviveArgs(object[] args)
	{
		if (args == null || args.Length == 0)
		{
			return args ?? Array.Empty<object>();
		}
		object[] array = new object[args.Length];
		for (int i = 0; i < args.Length; i++)
		{
			array[i] = ReviveArg(args[i]);
		}
		return array;
	}

	private static object? ReviveArg(object? arg)
	{
		if (arg is Dictionary<string, object> dictionary && dictionary.TryGetValue("__ne", out var value) && value is string kind && dictionary.TryGetValue("i", out var value2))
		{
			int id;
			try
			{
				id = Convert.ToInt32(value2);
			}
			catch
			{
				return null;
			}
			Entity entity = ResolveEntityRef(kind, id);
			if (entity != null)
			{
				return entity;
			}
			return new UnresolvedEntityRef(kind, id);
		}
		if (arg is Dictionary<string, object> dictionary2 && dictionary2.TryGetValue("__ne", out var value3) && value3 is string kind2 && dictionary2.TryGetValue("i", out var value4))
		{
			int id2;
			try
			{
				id2 = Convert.ToInt32(value4);
			}
			catch
			{
				return null;
			}
			Entity entity2 = ResolveEntityRef(kind2, id2);
			if (entity2 != null)
			{
				return entity2;
			}
			return new UnresolvedEntityRef(kind2, id2);
		}
		return arg;
	}

	private static Entity? ResolveEntityRef(string kind, int id)
	{
		if (id < 0)
		{
			return null;
		}
		try
		{
			switch (kind)
			{
			case "player":
			{
				ExtPlayer playerByIDv = Main.GetPlayerByIDv2(id);
				return (playerByIDv != null && playerByIDv.Exists) ? playerByIDv : null;
			}
			case "vehicle":
				return FindByValue(Entities.Vehicles.All, id);
			case "object":
			{
				Entity entity = FindById(Entities.Objects.All, id);
				if (entity != null)
				{
					return entity;
				}
				return FindSingleByValue(Entities.Objects.All, id);
			}
			case "ped":
				return FindByValue(Entities.Peds.All, id);
			default:
				return null;
			}
		}
		catch
		{
			return null;
		}
	}

	private static Entity? FindByValue(IEnumerable<Entity> all, int id)
	{
		foreach (Entity item in all)
		{
			if (item != null && item.Exists && item.Value == id)
			{
				return item;
			}
		}
		return null;
	}

	private static Entity? FindSingleByValue(IEnumerable<Entity> all, int id)
	{
		Entity entity = null;
		foreach (Entity item in all)
		{
			if (!(item == null) && item.Exists && item.Value == id)
			{
				if (entity != null)
				{
					return null;
				}
				entity = item;
			}
		}
		return entity;
	}

	private static Entity? FindById(IEnumerable<Entity> all, int id)
	{
		foreach (Entity item in all)
		{
			if (item != null && item.Exists && item.Id == id)
			{
				return item;
			}
		}
		return null;
	}

	public static string SealWithNonce(byte[] key, object[] args, byte[] nonce)
	{
		if (key == null || key.Length != 32)
		{
			throw new ArgumentException("payload key");
		}
		if (nonce == null || nonce.Length != 12)
		{
			throw new ArgumentException("nonce");
		}
		byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(EncodeArgsForSeal(args)));
		byte[] array = new byte[bytes.Length];
		byte[] array2 = new byte[16];
		using (AesGcm aesGcm = new AesGcm(key))
		{
			aesGcm.Encrypt(nonce, bytes, array, array2);
		}
		byte[] array3 = new byte[12 + array.Length + 16];
		Buffer.BlockCopy(nonce, 0, array3, 0, 12);
		Buffer.BlockCopy(array, 0, array3, 12, array.Length);
		Buffer.BlockCopy(array2, 0, array3, 12 + array.Length, 16);
		return ToBase64Url(array3);
	}

	private static object?[] EncodeArgsForSeal(object[] args)
	{
		if (args == null || args.Length == 0)
		{
			return Array.Empty<object>();
		}
		object[] array = new object[args.Length];
		for (int i = 0; i < args.Length; i++)
		{
			array[i] = EncodeArgForSeal(args[i]);
		}
		return array;
	}

	private static object? EncodeArgForSeal(object arg)
	{
		if (arg is Entity entity)
		{
			if (entity == null || !entity.Exists)
			{
				return null;
			}
			string text = EntityTypeToWire(entity.Type);
			if (text == null)
			{
				return null;
			}
			return new Dictionary<string, object>(2)
			{
				{ "__ne", text },
				{
					"i",
					(entity.Type == EntityType.Object) ? entity.Id : entity.Value
				}
			};
		}
		return arg;
	}

	private static string? EntityTypeToWire(EntityType type)
	{
		return type switch
		{
			EntityType.Player => "player", 
			EntityType.Vehicle => "vehicle", 
			EntityType.Object => "object", 
			EntityType.Ped => "ped", 
			_ => null, 
		};
	}

	private static object? ConvertToken(JToken token)
	{
		if (token == null || token.Type == JTokenType.Null)
		{
			return null;
		}
		switch (token.Type)
		{
		case JTokenType.Boolean:
			return token.Value<bool>();
		case JTokenType.Integer:
		{
			long num = token.Value<long>();
			if (num >= int.MinValue && num <= int.MaxValue)
			{
				return (int)num;
			}
			return num;
		}
		case JTokenType.Float:
			return token.Value<double>();
		case JTokenType.String:
			return token.Value<string>();
		case JTokenType.Array:
		{
			JArray jArray = (JArray)token;
			object[] array = new object[jArray.Count];
			for (int i = 0; i < jArray.Count; i++)
			{
				array[i] = ConvertToken(jArray[i]);
			}
			return array;
		}
		case JTokenType.Object:
		{
			JObject jObject = (JObject)token;
			Dictionary<string, object> dictionary = new Dictionary<string, object>(jObject.Count, StringComparer.Ordinal);
			{
				foreach (JProperty item in jObject.Properties())
				{
					dictionary[item.Name] = ConvertToken(item.Value);
				}
				return dictionary;
			}
		}
		default:
			return token.ToString();
		}
	}

	private static byte[] HkdfSha256(byte[] ikm, byte[] salt, byte[] info, int length)
	{
		if (salt == null || salt.Length == 0)
		{
			salt = new byte[32];
		}
		byte[] key;
		using (HMACSHA256 hMACSHA = new HMACSHA256(salt))
		{
			key = hMACSHA.ComputeHash(ikm);
		}
		byte[] array = new byte[length];
		byte[] array2 = Array.Empty<byte>();
		int num = 0;
		byte b = 1;
		while (num < length)
		{
			using (HMACSHA256 hMACSHA2 = new HMACSHA256(key))
			{
				hMACSHA2.TransformBlock(array2, 0, array2.Length, null, 0);
				hMACSHA2.TransformBlock(info, 0, info.Length, null, 0);
				hMACSHA2.TransformFinalBlock(new byte[1] { b }, 0, 1);
				array2 = hMACSHA2.Hash;
			}
			int num2 = Math.Min(array2.Length, length - num);
			Buffer.BlockCopy(array2, 0, array, num, num2);
			num += num2;
			b++;
		}
		return array;
	}

	public static string ToBase64Url(byte[] bytes)
	{
		return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	public static byte[] FromBase64Url(string blob)
	{
		string text = blob.Replace('-', '+').Replace('_', '/');
		switch (text.Length % 4)
		{
		case 2:
			text += "==";
			break;
		case 3:
			text += "=";
			break;
		}
		return Convert.FromBase64String(text);
	}
}
