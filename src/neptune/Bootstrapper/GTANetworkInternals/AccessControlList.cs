using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using GTANetworkAPI;

namespace GTANetworkInternals;

internal class AccessControlList
{
	public enum ObjectType
	{
		resource,
		user
	}

	public enum RightType
	{
		general,
		command,
		function
	}

	private string _filepath;

	private ACLRoot _mainAcl;

	private static List<string> _loggedInClients;

	public AccessControlList(string path)
	{
		_loggedInClients = new List<string>();
		_filepath = path;
		LoadACL();
	}

	public static ACLRoot ParseXml(string path)
	{
		XmlSerializer xmlSerializer = new XmlSerializer(typeof(ACLRoot));
		using FileStream stream = File.OpenRead(path);
		return (ACLRoot)xmlSerializer.Deserialize(stream);
	}

	public static void SaveXml(string path, ACLRoot root)
	{
		XmlSerializer xmlSerializer = new XmlSerializer(typeof(ACLRoot));
		using FileStream stream = new FileStream(path, FileMode.Truncate);
		xmlSerializer.Serialize(stream, root);
	}

	public void MergeACL(ACLRoot resourceAcl)
	{
		if (resourceAcl.Groups != null)
		{
			foreach (ACLGroup group in resourceAcl.Groups)
			{
				if (_mainAcl.Groups.Any((ACLGroup grp) => grp.Name == group.Name))
				{
					ACLGroup aCLGroup = _mainAcl.Groups.First((ACLGroup grp) => grp.Name == group.Name);
					foreach (ACLRightsList right in group.ACLRights)
					{
						if (aCLGroup.ACLRights.All((ACLRightsList r) => r.Name != right.Name))
						{
							aCLGroup.ACLRights.Add(right);
						}
					}
				}
				else
				{
					_mainAcl.Groups.Add(group);
				}
			}
		}
		if (resourceAcl.RightLists == null)
		{
			return;
		}
		foreach (ACLRightsList rights in resourceAcl.RightLists)
		{
			if (_mainAcl.RightLists.Any((ACLRightsList r) => r.Name == rights.Name))
			{
				ACLRightsList aCLRightsList = _mainAcl.RightLists.First((ACLRightsList r) => r.Name == rights.Name);
				foreach (ACLRight right2 in rights.Rights)
				{
					if (aCLRightsList.Rights.All((ACLRight r) => r.Name != right2.Name))
					{
						aCLRightsList.Rights.Add(right2);
					}
				}
			}
			else
			{
				_mainAcl.RightLists.Add(rights);
			}
		}
	}

	public void LoadACL()
	{
		_mainAcl = ParseXml(_filepath);
		foreach (ACLGroup group in _mainAcl.Groups)
		{
			foreach (ACLObject @object in group.Objects)
			{
				if (!string.IsNullOrWhiteSpace(@object.Password))
				{
					string password = @object.Password;
					if (password == null || password.Length != 64)
					{
						@object.Password = NAPI.Util.GetHashSha256(@object.Password);
					}
				}
			}
		}
		SaveXml(_filepath, _mainAcl);
	}

	private ACLGroup FindObjectGroup(string objName, ObjectType objType)
	{
		ACLGroup aCLGroup = _mainAcl.Groups.FirstOrDefault((ACLGroup aclGroup) => aclGroup.Objects.Any((ACLObject o) => o.Name == objType.ToString() + "." + objName));
		if (aCLGroup == null)
		{
			return _mainAcl.Groups.FirstOrDefault((ACLGroup aclGroup) => aclGroup.Objects.Any((ACLObject o) => o.Name == objType.ToString() + ".*"));
		}
		return aCLGroup;
	}

	private ACLObject FindObjectByName(string objName, ObjectType type)
	{
		foreach (ACLGroup group in _mainAcl.Groups)
		{
			foreach (ACLObject @object in group.Objects)
			{
				if (@object.Name == type.ToString() + "." + objName)
				{
					return @object;
				}
			}
		}
		return null;
	}

	private bool DoesGroupHavePermissions(ACLGroup grp, string right, RightType type)
	{
		if (grp == null)
		{
			return false;
		}
		if (!DoesRightExist(right, type))
		{
			return true;
		}
		List<ACLRightsList> list = grp.ACLRights.Select((ACLRightsList g) => _mainAcl.RightLists.FirstOrDefault((ACLRightsList r) => r.Name == g.Name)).ToList();
		list.Add(_mainAcl.RightLists.FirstOrDefault((ACLRightsList r) => r.Name == _mainAcl.Groups.FirstOrDefault((ACLGroup g) => g.Objects.Any((ACLObject o) => o.Name == "user.*"))?.ACLRights[0].Name));
		if (!list.Any((ACLRightsList rightsList) => rightsList.Rights.Any((ACLRight r) => r.Name == type.ToString() + "." + right)))
		{
			return true;
		}
		return list.Any((ACLRightsList rightsList) => rightsList.Rights.Any((ACLRight r) => r.Name == type.ToString() + "." + right && r.Access));
	}

	private bool DoesRightExist(string right, RightType type)
	{
		return _mainAcl.RightLists.Any((ACLRightsList grp) => grp.Rights.Any((ACLRight r) => r.Name == type.ToString() + "." + right));
	}

	public bool DoesResourceHaveAccessToFunction(string callingResource, string function)
	{
		ACLGroup grp = FindObjectGroup(callingResource, ObjectType.resource);
		return DoesGroupHavePermissions(grp, function, RightType.function);
	}

	public bool DoesUserHaveAccessToCommand(Player client, string command)
	{
		if (!DoesRightExist(command.ToLower(), RightType.command))
		{
			return true;
		}
		ACLGroup grp = FindObjectGroup(client.Name, ObjectType.user);
		if (DoesGroupHavePermissions(grp, command.ToLower(), RightType.command))
		{
			return IsPlayerLoggedIn(client);
		}
		return false;
	}

	public LoginResult TryLoginPlayer(Player player, string password)
	{
		if (_loggedInClients.Contains(player.Name))
		{
			return LoginResult.AlreadyLoggedIn;
		}
		ACLObject aCLObject = FindObjectByName(player.Name, ObjectType.user);
		if (aCLObject == null)
		{
			return LoginResult.NoAccountFound;
		}
		if (string.IsNullOrWhiteSpace(aCLObject.Password))
		{
			_loggedInClients.Add(player.Name);
			return LoginResult.LoginSuccessfulNoPassword;
		}
		int num = ((!(aCLObject.Password == NAPI.Util.GetHashSha256(password))) ? 1 : 3);
		if (num == 3)
		{
			_loggedInClients.Add(player.Name);
		}
		return (LoginResult)num;
	}

	public bool IsPlayerLoggedIn(Player player)
	{
		return _loggedInClients.Contains(player.Name);
	}

	public string GetPlayerGroup(Player player)
	{
		return FindObjectGroup(player.Name, ObjectType.user)?.Name;
	}

	public void LogOutClient(Player player)
	{
		_loggedInClients.Remove(player.Name);
	}
}
