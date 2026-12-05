using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using MaxMind.GeoIP2;
using MaxMind.GeoIP2.Responses;
using Redage.SDK;

namespace NeptuneEvo.Utils;

public static class VpnCheck
{
	private enum GeoLocationDbKind
	{
		None,
		Country,
		City
	}

	public enum VpnScore
	{
		None,
		Maybe,
		Vpn,
		Warp,
		Unknown
	}

	private static readonly nLog Log = new nLog("Utils.VpnCheck");

	private static DatabaseReader? _reader;

	private static readonly object _readerLock = new object();

	private static bool _loggedMissingAsnDb;

	private static readonly ConcurrentDictionary<string, byte> _unknownLookupIps = new ConcurrentDictionary<string, byte>();

	private static DatabaseReader? _geoLocationReader;

	private static GeoLocationDbKind _geoLocationDbKind = GeoLocationDbKind.None;

	private static readonly object _geoLocationLock = new object();

	private static bool _loggedMissingGeoLocationDb;

	private static bool _loggedGeoLocationOpenOk;

	private static readonly string[] GeoCityFileNames = new string[2] { "GeoLite2-City.mmdb", "GeoIP2-City.mmdb" };

	private static readonly string[] GeoCountryFileNames = new string[2] { "GeoLite2-Country.mmdb", "GeoIP2-Country.mmdb" };

	public static string NormalizeIpForLookup(string ip)
	{
		if (string.IsNullOrWhiteSpace(ip))
		{
			return "";
		}
		ip = ip.Trim();
		int num = ip.IndexOf('%');
		if (num >= 0)
		{
			ip = ip.Substring(0, num).Trim();
		}
		if (!IPAddress.TryParse(ip, out IPAddress address))
		{
			return ip;
		}
		if (address.AddressFamily == AddressFamily.InterNetworkV6 && address.IsIPv4MappedToIPv6)
		{
			return address.MapToIPv4().ToString();
		}
		return address.ToString();
	}

	private static List<string> GeoDataDirectories()
	{
		List<string> list = new List<string>();
		HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		Add(Path.Combine(AppDomain.CurrentDomain.BaseDirectory ?? "", "Data"));
		try
		{
			string location = typeof(VpnCheck).Assembly.Location;
			if (!string.IsNullOrEmpty(location))
			{
				string directoryName = Path.GetDirectoryName(location);
				if (!string.IsNullOrEmpty(directoryName))
				{
					Add(Path.Combine(directoryName, "Data"));
				}
			}
		}
		catch
		{
		}
		Add(Path.Combine(Directory.GetCurrentDirectory(), "Data"));
		return list;
		void Add(string? path)
		{
			if (!string.IsNullOrWhiteSpace(path))
			{
				string fullPath = Path.GetFullPath(path);
				if (set.Add(fullPath))
				{
					list.Add(fullPath);
				}
			}
		}
	}

	private static string? FindGeoMmdbPath(string[] fileNames)
	{
		foreach (string item in GeoDataDirectories())
		{
			if (!Directory.Exists(item))
			{
				continue;
			}
			foreach (string path in fileNames)
			{
				string text = Path.Combine(item, path);
				if (File.Exists(text))
				{
					return text;
				}
			}
		}
		return null;
	}

	private static string? PickLocalizedName(IReadOnlyDictionary<string, string>? names)
	{
		if (names == null || names.Count == 0)
		{
			return null;
		}
		if (names.TryGetValue("en", out string value) && !string.IsNullOrWhiteSpace(value))
		{
			return value.Trim();
		}
		foreach (KeyValuePair<string, string> name in names)
		{
			if (!string.IsNullOrWhiteSpace(name.Value))
			{
				return name.Value.Trim();
			}
		}
		return null;
	}

	private static bool TryCityLookup(DatabaseReader? reader, string ip, out CityResponse? response)
	{
		response = null;
		if (reader == null || string.IsNullOrEmpty(ip))
		{
			return false;
		}
		if (_unknownLookupIps.ContainsKey(ip))
		{
			return false;
		}
		if (reader.TryCity(ip, out CityResponse response2) && response2 != null)
		{
			response = response2;
			return true;
		}
		_unknownLookupIps.TryAdd(ip, 0);
		return false;
	}

	private static bool TryCountryLookup(DatabaseReader? reader, string ip, out CountryResponse? response)
	{
		response = null;
		if (reader == null || string.IsNullOrEmpty(ip))
		{
			return false;
		}
		if (_unknownLookupIps.ContainsKey(ip))
		{
			return false;
		}
		if (reader.TryCountry(ip, out CountryResponse response2) && response2 != null)
		{
			response = response2;
			return true;
		}
		_unknownLookupIps.TryAdd(ip, 0);
		return false;
	}

	private static bool TryAsnLookup(DatabaseReader? reader, string ip, out AsnResponse? response)
	{
		response = null;
		if (reader == null || string.IsNullOrEmpty(ip))
		{
			return false;
		}
		if (_unknownLookupIps.ContainsKey(ip))
		{
			return false;
		}
		if (reader.TryAsn(ip, out AsnResponse response2) && response2 != null)
		{
			response = response2;
			return true;
		}
		_unknownLookupIps.TryAdd(ip, 0);
		return false;
	}

	private static DatabaseReader? GetGeoLocationReader(out GeoLocationDbKind kind)
	{
		kind = GeoLocationDbKind.None;
		if (_geoLocationReader != null)
		{
			kind = _geoLocationDbKind;
			return _geoLocationReader;
		}
		lock (_geoLocationLock)
		{
			if (_geoLocationReader != null)
			{
				kind = _geoLocationDbKind;
				return _geoLocationReader;
			}
			string text = FindGeoMmdbPath(GeoCityFileNames);
			if (!string.IsNullOrEmpty(text))
			{
				_geoLocationDbKind = GeoLocationDbKind.City;
				_geoLocationReader = new DatabaseReader(text);
				kind = _geoLocationDbKind;
				if (!_loggedGeoLocationOpenOk)
				{
					_loggedGeoLocationOpenOk = true;
					Log.Write("GeoIP City MMDB: " + (_geoLocationReader.Metadata?.DatabaseType ?? "?") + " (" + text + ")");
				}
				return _geoLocationReader;
			}
			string text2 = FindGeoMmdbPath(GeoCountryFileNames);
			if (!string.IsNullOrEmpty(text2))
			{
				_geoLocationDbKind = GeoLocationDbKind.Country;
				_geoLocationReader = new DatabaseReader(text2);
				kind = _geoLocationDbKind;
				if (!_loggedGeoLocationOpenOk)
				{
					_loggedGeoLocationOpenOk = true;
					Log.Write("GeoIP Country MMDB: " + (_geoLocationReader.Metadata?.DatabaseType ?? "?") + " (" + text2 + ")");
				}
				return _geoLocationReader;
			}
			if (!_loggedMissingGeoLocationDb)
			{
				_loggedMissingGeoLocationDb = true;
				string text3 = string.Join("; ", GeoDataDirectories());
				Log.Write("MMDB геолокации не найдены. Искали City/Country в папках Data: " + text3);
			}
			return null;
		}
	}

	public static async Task<string> GetCountryCityLabelAsync(string ip)
	{
		ip = NormalizeIpForLookup(ip);
		if (string.IsNullOrEmpty(ip))
		{
			return "—";
		}
		if (IsPrivateIp(ip))
		{
			return "Локальная сеть";
		}
		TaskCompletionSource<string> labelTcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
		if (Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			string result = "—";
			try
			{
				DatabaseReader geoLocationReader = GetGeoLocationReader(out var kind);
				if (geoLocationReader != null)
				{
					switch (kind)
					{
					case GeoLocationDbKind.City:
					{
						if (TryCityLookup(geoLocationReader, ip, out CityResponse response2))
						{
							string text2 = PickLocalizedName(response2?.Country?.Names);
							string text3 = PickLocalizedName(response2?.City?.Names);
							if (!string.IsNullOrEmpty(text2) || !string.IsNullOrEmpty(text3))
							{
								result = ((!string.IsNullOrEmpty(text3)) ? ((!string.IsNullOrEmpty(text2)) ? (text2 + ", " + text3) : (text3 ?? "—")) : (text2 ?? "—"));
							}
						}
						break;
					}
					case GeoLocationDbKind.Country:
					{
						if (TryCountryLookup(geoLocationReader, ip, out CountryResponse response))
						{
							string text = PickLocalizedName(response?.Country?.Names);
							if (!string.IsNullOrEmpty(text))
							{
								result = text;
							}
						}
						break;
					}
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("GetCountryCityLabelAsync Exception: " + ex.Message);
			}
			labelTcs.TrySetResult(result);
		}, null, default, 30000, TaskQueueWorkPolicy.SingleFlightJoin, "GetCountryCityLabelAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\VpnCheck.cs", 219) != TaskQueueAdmitResult.Accepted)
		{
			labelTcs.TrySetResult("—");
		}
		return await labelTcs.Task.ConfigureAwait(continueOnCapturedContext: false);
	}

	public static bool IsCloudflareWarp(int asn)
	{
		return asn == 13335;
	}

	public static bool IsWellKnownVPN(int asn)
	{
		return VpnAsnData.WellKnownVpnAsn.Contains(asn);
	}

	public static bool IsMaybeVPN(int asn)
	{
		return VpnAsnData.VpnAsn.Contains(asn);
	}

	public static bool IsUnknownNetwork(int asn)
	{
		return !VpnAsnData.WhitelistAsn.Contains(asn);
	}

	public static VpnScore Classify(int asn)
	{
		if (IsCloudflareWarp(asn))
		{
			return VpnScore.Warp;
		}
		if (IsWellKnownVPN(asn))
		{
			return VpnScore.Vpn;
		}
		if (IsMaybeVPN(asn))
		{
			return VpnScore.Maybe;
		}
		if (IsUnknownNetwork(asn))
		{
			return VpnScore.Unknown;
		}
		return VpnScore.None;
	}

	public static bool IsSafeToHardBanIp(int asn)
	{
		return Classify(asn) == VpnScore.None;
	}

	public static bool IsPrivateIp(string ip)
	{
		if (string.IsNullOrEmpty(ip))
		{
			return true;
		}
		if (!IPAddress.TryParse(ip, out IPAddress address))
		{
			return false;
		}
		if (IPAddress.IsLoopback(address))
		{
			return true;
		}
		if (address.AddressFamily == AddressFamily.InterNetwork)
		{
			byte[] addressBytes = address.GetAddressBytes();
			if (addressBytes[0] == 10)
			{
				return true;
			}
			if (addressBytes[0] == 172 && addressBytes[1] >= 16 && addressBytes[1] <= 31)
			{
				return true;
			}
			if (addressBytes[0] == 192 && addressBytes[1] == 168)
			{
				return true;
			}
			return false;
		}
		if (address.AddressFamily == AddressFamily.InterNetworkV6)
		{
			byte[] addressBytes2 = address.GetAddressBytes();
			if ((addressBytes2[0] & 0xFE) == 252)
			{
				return true;
			}
			if (addressBytes2[0] == 254 && (addressBytes2[1] & 0xC0) == 128)
			{
				return true;
			}
			return false;
		}
		return false;
	}

	public static bool IsVPN(int asn)
	{
		VpnScore vpnScore = Classify(asn);
		if (vpnScore != VpnScore.Warp && vpnScore != VpnScore.Vpn)
		{
			return vpnScore == VpnScore.Maybe;
		}
		return true;
	}

	private static DatabaseReader? GetReader()
	{
		if (_reader != null)
		{
			return _reader;
		}
		lock (_readerLock)
		{
			if (_reader != null)
			{
				return _reader;
			}
			string text = Path.Combine(AppDomain.CurrentDomain.BaseDirectory ?? "", "Data", "GeoLite2-ASN.mmdb");
			if (!File.Exists(text))
			{
				if (!_loggedMissingAsnDb)
				{
					_loggedMissingAsnDb = true;
					Log.Write("GeoLite2-ASN.mmdb не найден: " + text);
				}
				return null;
			}
			_reader = new DatabaseReader(text);
			return _reader;
		}
	}

	public static async Task<int?> GetAsnForIpAsync(string ip)
	{
		if (string.IsNullOrEmpty(ip))
		{
			return null;
		}
		if (IsPrivateIp(ip))
		{
			return null;
		}
		TaskCompletionSource<int?> asnTcs = new TaskCompletionSource<int?>(TaskCreationOptions.RunContinuationsAsynchronously);
		if (Trigger.SetBulkTask(async (CancellationToken ct) =>
		{
			int? result = null;
			try
			{
				DatabaseReader reader = GetReader();
				if (reader != null && TryAsnLookup(reader, ip, out AsnResponse response))
				{
					long? num = response?.AutonomousSystemNumber;
					result = (num.HasValue ? new int?((int)num.Value) : ((int?)null));
				}
			}
			catch (Exception ex)
			{
				Log.Write("GetAsnForIpAsync Exception: " + ex.Message);
			}
			asnTcs.TrySetResult(result);
		}, null, default, 30000, TaskQueueWorkPolicy.SingleFlightJoin, "GetAsnForIpAsync", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Utils\\VpnCheck.cs", 364) != TaskQueueAdmitResult.Accepted)
		{
			asnTcs.TrySetResult(null);
		}
		return await asnTcs.Task.ConfigureAwait(continueOnCapturedContext: false);
	}
}
