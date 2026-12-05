using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Dynamic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;
using System.Xml.Serialization;
using Bootstrapper;
using GTANetworkAPI;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.VisualBasic;
using Newtonsoft.Json;
using RAGE;

namespace GTANetworkInternals;

internal class GameServer
{
	private class MsgPackWrapBase
	{
	}

	private class MsgPackWrap<T> : MsgPackWrapBase
	{
		public MsgPackWrap(T obj)
		{
		}
	}

	private class TriggerData
	{
		public int Kek;
	}

	public static readonly string[] assemblies = new string[18]
	{
		"System.dll", "System.Core.dll", "System.IO.dll", "System.Linq.dll", "System.Console.dll", "System.Runtime.dll", "System.Collections.dll", "System.Runtime.Extensions.dll", "System.Net.WebClient.dll", "System.Private.Uri.dll",
		"mscorlib.dll", "Microsoft.CSharp.dll", "System.Linq.Expressions.dll", "System.Dynamic.Runtime.dll", "System.Private.CoreLib.dll", "System.ComponentModel.Primitives.dll", "System.IO.FileSystem.dll", "Bootstrapper.dll"
	};

	internal static Dictionary<string, string> Assemblies = new Dictionary<string, string>();

	internal static ServerConfig ServerConfig = new ServerConfig();

	internal API PublicAPI = new API();

	internal static Dictionary<string, object> WorldProperties = new Dictionary<string, object>();

	internal static List<Tuple<uint, Vector3, float>> DeletedWorldProps = new List<Tuple<uint, Vector3, float>>();

	internal static List<Resources> RunningResources = new List<Resources>();

	internal static dynamic ExportedFunctions = new ExpandoObject();

	internal static EventHandler EventHandler = new EventHandler();

	internal static CommandHandler CommandHandler = new CommandHandler();

	internal static RemoteEventHandler RemoteEventHandler = new RemoteEventHandler();

	internal static RemoteProcHandler RemoteProcedureHandler = new RemoteProcHandler();

	internal static LocalEventHandler LocalEventHandler = new LocalEventHandler();

	internal static string ErrorCmd = "ERROR: Command not found.";

	internal static Vector3 DefaultSpawnLocation = new Vector3(-427.5189, 1116.453, 326.7827);

	internal static float DefaultSpawnLocationHeading = 340.9196f;

	internal static bool AutoRespawn = true;

	internal static bool AutoConnectSpawn = true;

	internal static bool GlobalChat = true;

	internal static bool GlobalDefaultCommandMessages = true;

	internal static bool GlobalLogBadCommandParams = true;

	internal static bool GlobalLogBadRemoteEventParams = true;

	internal static Resources CurrentMap;

	internal static List<string> IPLs = new List<string>();

	internal static bool Logs = true;

	internal static readonly int MainThreadId = Thread.CurrentThread.ManagedThreadId;

	internal static ThreadLocal<bool> IsMainThread = new ThreadLocal<bool>();

	private static object _comp;

	internal static GameServer ServerInstance { get; set; }

	internal static string ServerFolder => MP.Legacy.PlatformContext.ServerRoot;

	internal static string BridgeFolder => ServerFolder + "dotnet" + Path.DirectorySeparatorChar;

	internal static string RuntimeFolder => AppDomain.CurrentDomain.BaseDirectory;

	internal static Resources Gamemode { get; set; }

	internal static AccessControlList ACL { get; set; }

	internal static bool ACLEnabled { get; set; }

	internal static bool LogChat { get; set; }

	internal GameServer(Settings conf)
	{
		string path = BridgeFolder + "acl.xml";
		bool flag = File.Exists(path);
		if (conf.UseACL && !flag)
		{
			Program.Output("Unable to load acl.xml");
		}
		ACLEnabled = conf.UseACL & flag;
		if (ACLEnabled)
		{
			ACL = new AccessControlList(path);
		}
		Console.WriteLine("ACLEnabled: " + ACLEnabled);
		LogChat = conf.LogChat;
		Logs = conf.Logs;
		ConstantVehicleDataOrganizer.Initialize(BridgeFolder);
		string[] array = assemblies;
		foreach (string text in array)
		{
			Assemblies.Add(text, RuntimeFolder + text);
		}
		AppDomain.CurrentDomain.AssemblyResolve += (object sender, ResolveEventArgs args) =>
		{
			int num = args.Name.IndexOf(",", StringComparison.Ordinal);
			string text2 = args.Name;
			if (num != -1)
			{
				text2 = args.Name.Substring(0, num) + ".dll";
			}
			if (text2.Contains(".dll.dll"))
			{
				text2 = text2.Replace(".dll.dll", ".dll");
			}
			return (!Assemblies.ContainsKey(text2)) ? null : Assembly.LoadFrom(Assemblies[text2]);
		};
	}

	internal Player GetClientFromName(string name)
	{
		string nameLower = name.ToLower();
		return EntityManager.Players.GetAll().FirstOrDefault((Player c) => c.Name.ToLower().StartsWith(nameLower));
	}

	internal void Start(IEnumerable<string> filterscripts)
	{
		if (!filterscripts.Any())
		{
			return;
		}
		Program.Output("Loading resources..");
		foreach (string filterscript in filterscripts)
		{
			if (!string.IsNullOrWhiteSpace(filterscript))
			{
				try
				{
					StartResource(filterscript);
				}
				catch (Exception exception)
				{
					Program.Output(exception.Demystify().ToString());
				}
			}
		}
	}

	private static IEnumerable<Script> InstantiateScripts(Assembly targetAssembly, string resourceName)
	{
		IEnumerable<Type> enumerable = from t in targetAssembly.GetTypes()
			where !t.IsInterface && !t.IsAbstract && typeof(Script).IsAssignableFrom(t)
			select t;
		Type[] array = (enumerable as Type[]) ?? enumerable.ToArray();
		if (!array.Any())
		{
			yield break;
		}
		Type[] array2 = array;
		foreach (Type type in array2)
		{
			Program.Output(resourceName + ": instantiating " + type.FullName + "..", System.Drawing.Color.Gray, new string[2]
			{
				resourceName + ":",
				type.FullName
			}, System.Drawing.Color.CadetBlue);
			if (Activator.CreateInstance(type, nonPublic: true) is Script script)
			{
				yield return script;
			}
		}
	}

	private static IEnumerable<Script> CompileScript(Dictionary<string, string> script, string resourceName, ICollection<string> resourceAssemblies, bool vbBasic = false)
	{
		List<SyntaxTree> list = new List<SyntaxTree>();
		try
		{
			List<MetadataReference> list2 = new List<MetadataReference>();
			foreach (KeyValuePair<string, string> assembly in Assemblies)
			{
				if (File.Exists(assembly.Value))
				{
					if (resourceAssemblies.Contains(assembly.Key))
					{
						string text = "resources/" + resourceName + "/";
						Program.Output(resourceName + ": loading referenced assembly " + assembly.Key + " from " + text, System.Drawing.Color.Gray, new string[1] { resourceName + ":" }, System.Drawing.Color.CadetBlue, new string[2] { assembly.Key, text }, System.Drawing.Color.White);
					}
					list2.Add(MetadataReference.CreateFromFile(assembly.Value));
				}
				else
				{
					if (!File.Exists(RuntimeFolder + assembly.Key))
					{
						Program.Output(resourceName + ": failed to load " + assembly.Key + ", assembly not found", System.Drawing.Color.Gray, new string[1] { resourceName + ":" }, System.Drawing.Color.CadetBlue, new string[1] { assembly.Key }, System.Drawing.Color.White);
						return null;
					}
					if (resourceAssemblies.Contains(assembly.Key))
					{
						Program.Output(resourceName + ": loading referenced assembly " + assembly.Key + " from runtime/", System.Drawing.Color.Gray, new string[1] { resourceName + ":" }, System.Drawing.Color.CadetBlue, new string[2] { assembly.Key, "runtime/" }, System.Drawing.Color.White);
					}
					list2.Add(MetadataReference.CreateFromFile(RuntimeFolder + assembly.Key));
				}
			}
			Program.Output(resourceName + ": compiling scripts..", System.Drawing.Color.Gray, resourceName + ":", System.Drawing.Color.CadetBlue);
			list.AddRange(script.Keys.Select((string t) => vbBasic ? VisualBasicSyntaxTree.ParseText(t, null, script[t], Encoding.UTF8) : CSharpSyntaxTree.ParseText(t, null, script[t], Encoding.UTF8)));
			if (vbBasic)
			{
				_comp = VisualBasicCompilation.Create(resourceName, list, list2, new VisualBasicCompilationOptions(OutputKind.DynamicallyLinkedLibrary, null, null, "Script", null, null, OptionStrict.Off, optionInfer: true, optionExplicit: true, optionCompareText: false, null, embedVbCoreRuntime: false, OptimizationLevel.Release, checkOverflow: true, null, null, default, null, Platform.X64));
			}
			else
			{
				_comp = CSharpCompilation.Create(resourceName, list, list2, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, reportSuppressedDiagnostics: false, null, null, null, null, OptimizationLevel.Release, checkOverflow: false, allowUnsafe: false, null, null, default, null, Platform.X64));
			}
			using MemoryStream memoryStream = new MemoryStream();
			using MemoryStream memoryStream2 = new MemoryStream();
			EmitResult emitResult = ((_comp is CSharpCompilation cSharpCompilation) ? cSharpCompilation.Emit(memoryStream, memoryStream2) : ((VisualBasicCompilation)_comp).Emit(memoryStream, memoryStream2));
			if (emitResult.Success)
			{
				memoryStream.Seek(0L, SeekOrigin.Begin);
				memoryStream2.Seek(0L, SeekOrigin.Begin);
				return InstantiateScripts(Assembly.Load(memoryStream.ToArray(), memoryStream2.ToArray()), resourceName);
			}
			foreach (Diagnostic item in emitResult.Diagnostics.Where((Diagnostic diagnostic) => diagnostic.IsWarningAsError || diagnostic.Severity == DiagnosticSeverity.Error))
			{
				Program.Output("\n" + item.Id + ": " + item.GetMessage());
				Program.Output($"       -> {item.Location.SourceTree.FilePath}:{item.Location.GetMappedLineSpan().Span.Start.Line}");
			}
			Program.Output("\n");
		}
		catch (FileNotFoundException ex)
		{
			Program.Output(resourceName + ": " + ex.Message, System.Drawing.Color.Red, resourceName + ":", System.Drawing.Color.CadetBlue);
			return null;
		}
		catch (NullReferenceException)
		{
			return null;
		}
		catch (Exception ex3)
		{
			Program.Output("Error while compiling assembly!");
			Program.Output(ex3.Message);
			Program.Output(ex3.GetType()?.ToString() + " " + ex3.Demystify().StackTrace, ConsoleColor.Gray);
			return null;
		}
		return null;
	}

	private static void ReadServerConfig()
	{
		string path = BridgeFolder + ".." + Path.DirectorySeparatorChar + "conf.json";
		if (!File.Exists(path) || File.ReadAllText(path).Length == 0)
		{
			return;
		}
		string value;
		using (FileStream stream = File.OpenRead(path))
		{
			using StreamReader streamReader = new StreamReader(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
			value = streamReader.ReadToEnd();
		}
		ServerConfig = JsonConvert.DeserializeObject<ServerConfig>(value);
	}

	private static void Main()
	{
		IsMainThread.Value = true;
		EventHandler.Reload();
		AppDomain.CurrentDomain.FirstChanceException += (object sender, FirstChanceExceptionEventArgs eventArgs) =>
		{
			try
			{
				if (!eventArgs.Exception.Message.Contains("Bootstrapper.XmlSerializers.dll"))
				{
					Console.WriteLine(eventArgs.Exception.Message);
					NAPI.Log.Exception(eventArgs.Exception.Demystify().ToString());
					EventHandler.Parse(Event.FirstChanceException, eventArgs.Exception);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine(ex.Message);
			}
		};
		AppDomain.CurrentDomain.UnhandledException += (object sender, UnhandledExceptionEventArgs eventArgs) =>
		{
			try
			{
				Exception ex = eventArgs.ExceptionObject as Exception;
				Console.WriteLine(ex.Message);
				EventHandler.Parse(Event.UnhandledException, ex);
			}
			catch (Exception ex2)
			{
				Console.WriteLine(ex2.Message);
			}
		};
	}

	internal static void InitializeBootstrapper()
	{
		Program.Output($"Initializing Bootstrapper.dll ({Assembly.GetExecutingAssembly().GetName().Version})..");
		Program.Output($"-> SERVER STARTED AT {DateTime.Now}");
		ReadServerConfig();
		EventInternalClass.Initialize();
		TaskMngr.Initialize();
		Settings settings = Settings.ReadSettings(BridgeFolder + "settings.xml");
		if (!Directory.Exists(BridgeFolder + "resources"))
		{
			Program.Output("ERROR: Necessary \"resources\" folder does not exist!");
			return;
		}
		ServerInstance = new GameServer(settings);
		ServerInstance.Start(settings.Resources.Select((Settings.SettingsResFilepath r) => r.Path).ToArray());
		Program.Output("Started! Waiting for connections..", ConsoleColor.Green);
	}

	public void LoadMap(Resources res, XmlGroup map, uint dimension)
	{
		res.MapEntities = new List<NetHandle>();
		xmlElement elementByType = map.getElementByType("world");
		if (elementByType != null)
		{
			if (elementByType.hasElementData("time"))
			{
				TimeSpan elementData = elementByType.getElementData<TimeSpan>("time");
				NAPI.World.SetTime(elementData.Hours, elementData.Minutes, elementData.Seconds);
			}
			if (elementByType.hasElementData("weather"))
			{
				NAPI.World.SetWeather((Weather)elementByType.getElementData<int>("weather"));
			}
		}
		foreach (xmlElement item in map.getElementsByType("prop"))
		{
			GTANetworkAPI.Object obj = ((!item.hasElementData("quatX")) ? NAPI.Object.CreateObject(item.getElementData<int>("model"), new Vector3(item.getElementData<float>("posX"), item.getElementData<float>("posY"), item.getElementData<float>("posZ")), new Vector3(item.getElementData<float>("rotX"), item.getElementData<float>("rotY"), item.getElementData<float>("rotZ")), byte.MaxValue, dimension) : NAPI.Object.CreateObject(item.getElementData<int>("model"), new Vector3(item.getElementData<float>("posX"), item.getElementData<float>("posY"), item.getElementData<float>("posZ")), new Quaternion(item.getElementData<float>("quatX"), item.getElementData<float>("quatY"), item.getElementData<float>("quatZ"), item.getElementData<float>("quatW")), dimension));
			res.MapEntities.Add(obj);
		}
		foreach (xmlElement item2 in map.getElementsByType("vehicle"))
		{
			string numberPlate = (item2.hasElementData("numberPlate") ? item2.getElementData<string>("numberPlate") : string.Empty);
			byte alpha = (item2.hasElementData("alpha") ? item2.getElementData<byte>("alpha") : byte.MaxValue);
			bool locked = item2.hasElementData("locked") && item2.getElementData<bool>("locked");
			bool engine = item2.hasElementData("engine") && item2.getElementData<bool>("engine");
			Vehicle vehicle = NAPI.Vehicle.CreateVehicle(item2.getElementData<int>("model"), new Vector3(item2.getElementData<float>("posX"), item2.getElementData<float>("posY"), item2.getElementData<float>("posZ")), item2.getElementData<float>("rotZ"), item2.getElementData<int>("color1"), item2.getElementData<int>("color2"), numberPlate, alpha, locked, engine, dimension);
			res.MapEntities.Add(vehicle);
		}
		foreach (xmlElement item3 in map.getElementsByType("pickup"))
		{
			Pickup pickup = NAPI.Pickup.CreatePickup((PickupHash)item3.getElementData<int>("model"), new Vector3(item3.getElementData<float>("posX"), item3.getElementData<float>("posY"), item3.getElementData<float>("posZ")), new Vector3(item3.getElementData<float>("rotX"), item3.getElementData<float>("rotY"), item3.getElementData<float>("rotZ")), item3.getElementData<int>("amount"), item3.getElementData<uint>("respawn"), dimension);
			res.MapEntities.Add(pickup);
		}
		foreach (xmlElement item4 in map.getElementsByType("marker"))
		{
			Marker marker = NAPI.Marker.CreateMarker(item4.getElementData<int>("model"), new Vector3(item4.getElementData<float>("posX"), item4.getElementData<float>("posY"), item4.getElementData<float>("posZ")), new Vector3(item4.getElementData<float>("dirX"), item4.getElementData<float>("dirY"), item4.getElementData<float>("dirZ")), new Vector3(item4.getElementData<float>("rotX"), item4.getElementData<float>("rotY"), item4.getElementData<float>("rotZ")), item4.getElementData<float>("scaleZ"), new GTANetworkAPI.Color(item4.getElementData<int>("red"), item4.getElementData<int>("green"), item4.getElementData<int>("blue")), item4.getElementData<bool>("bobupanddown"), dimension);
			res.MapEntities.Add(marker);
		}
		foreach (xmlElement item5 in map.getElementsByType("blip"))
		{
			Blip blip = NAPI.Blip.CreateBlip(new Vector3(item5.getElementData<float>("posX"), item5.getElementData<float>("posY"), item5.getElementData<float>("posZ")), dimension);
			if (item5.hasElementData("sprite"))
			{
				NAPI.Blip.SetBlipSprite(blip, item5.getElementData<int>("sprite"));
			}
			if (item5.hasElementData("color"))
			{
				NAPI.Blip.SetBlipColor(blip, item5.getElementData<int>("color"));
			}
			if (item5.hasElementData("scale"))
			{
				NAPI.Blip.SetBlipScale(blip, item5.getElementData<float>("scale"));
			}
			if (item5.hasElementData("shortRange"))
			{
				NAPI.Blip.SetBlipShortRange(blip, item5.getElementData<bool>("shortRange"));
			}
			res.MapEntities.Add(blip);
		}
		foreach (xmlElement item6 in map.getElementsByType("ped"))
		{
			Ped ped = NAPI.Ped.CreatePed((PedHash)item6.getElementData<int>("model"), new Vector3(item6.getElementData<float>("posX"), item6.getElementData<float>("posY"), item6.getElementData<float>("posZ")), item6.getElementData<float>("heading"), dimension);
			res.MapEntities.Add(ped);
		}
		foreach (xmlElement item7 in map.getElementsByType("textlabel"))
		{
			int font = (item7.hasElementData("font") ? item7.getElementData<int>("font") : 0);
			int r = (item7.hasElementData("r") ? item7.getElementData<int>("r") : 255);
			int g = (item7.hasElementData("g") ? item7.getElementData<int>("g") : 255);
			int b = (item7.hasElementData("b") ? item7.getElementData<int>("b") : 255);
			bool entitySeethrough = item7.hasElementData("seethrough") && item7.getElementData<bool>("seethrough");
			TextLabel textLabel = NAPI.TextLabel.CreateTextLabel(item7.getElementData<string>("text"), new Vector3(item7.getElementData<float>("posX"), item7.getElementData<float>("posY"), item7.getElementData<float>("posZ")), item7.getElementData<float>("range"), item7.getElementData<float>("size"), font, new GTANetworkAPI.Color(r, g, b), entitySeethrough, dimension);
			res.MapEntities.Add(textLabel);
		}
		foreach (xmlElement item8 in map.getElementsByType("ipl"))
		{
			NAPI.World.RequestIpl(item8.getElementData<string>("name"));
		}
		foreach (xmlElement item9 in map.getElementsByType("removeipl"))
		{
			NAPI.World.RemoveIpl(item9.getElementData<string>("name"));
		}
	}

	public static Dictionary<string, CustomSetting> LoadSettings(List<MetaSetting> sets)
	{
		Dictionary<string, CustomSetting> dictionary = new Dictionary<string, CustomSetting>();
		if (sets == null)
		{
			return dictionary;
		}
		foreach (MetaSetting set in sets)
		{
			dictionary.Set(set.Name, new CustomSetting
			{
				Value = set.Value,
				DefaultValue = set.DefaultValue,
				Description = set.Description
			});
		}
		return dictionary;
	}

	public bool StartResource(string resourceName, string parent = null)
	{
		try
		{
			Program.Output("-> Starting " + resourceName + " resource..", System.Drawing.Color.White, "->", System.Drawing.Color.Yellow, resourceName, System.Drawing.Color.DodgerBlue);
			if (!Directory.Exists(BridgeFolder + "resources" + Path.DirectorySeparatorChar + resourceName))
			{
				Program.Output("-> Error starting " + resourceName + ", resource not found.", System.Drawing.Color.Yellow, resourceName, System.Drawing.Color.White);
				return false;
			}
			string text = BridgeFolder + "resources" + Path.DirectorySeparatorChar + resourceName + Path.DirectorySeparatorChar;
			if (!File.Exists(text + "meta.xml"))
			{
				Program.Output("-> Error starting " + resourceName + ", meta.xml has not been found.", System.Drawing.Color.Yellow, resourceName, System.Drawing.Color.White);
				return false;
			}
			XmlSerializer xmlSerializer = new XmlSerializer(typeof(ResourceInfo));
			ResourceInfo resourceInfo;
			using (FileStream stream = File.OpenRead(text + "meta.xml"))
			{
				resourceInfo = (ResourceInfo)xmlSerializer.Deserialize(stream);
			}
			Resources ourResource = new Resources
			{
				MetaData = resourceInfo,
				DirectoryName = resourceName,
				Engines = new List<ScriptingEngine>()
			};
			ResourceMetaInfo info = ourResource.MetaData.Info;
			if (info != null && info.Type == ResourceType.gamemode)
			{
				Program.Output(resourceName + ": setting as Gamemode resource", System.Drawing.Color.Gray, new string[2]
				{
					resourceName + ":",
					"Gamemode"
				}, System.Drawing.Color.CadetBlue);
				if (Gamemode != null)
				{
					StopResource(Gamemode.DirectoryName);
				}
				Gamemode = ourResource;
			}
			if (resourceInfo.ResourceACL != null && ACLEnabled)
			{
				ACLRoot resourceAcl = AccessControlList.ParseXml("resources" + Path.DirectorySeparatorChar + resourceName + Path.DirectorySeparatorChar + resourceInfo.ResourceACL.Path);
				ACL.MergeACL(resourceAcl);
			}
			if (resourceInfo.Includes.Any())
			{
				Program.Output($"{resourceName}: starting resource includes.. found {resourceInfo.Includes.Count} include(s)", System.Drawing.Color.White, resourceName + ":", System.Drawing.Color.CadetBlue);
				foreach (RequiredResource include in resourceInfo.Includes)
				{
					if (!string.IsNullOrWhiteSpace(include.Resource) && !(include.Resource == parent))
					{
						StartResource(include.Resource, resourceName);
					}
				}
			}
			if (resourceInfo.SettingsMeta != null)
			{
				if (string.IsNullOrEmpty(resourceInfo.SettingsMeta.Path))
				{
					ourResource.Settings = LoadSettings(resourceInfo.SettingsMeta.Settings);
				}
				else
				{
					XmlSerializer xmlSerializer2 = new XmlSerializer(typeof(ResourceSettingsFile));
					ResourceSettingsFile resourceSettingsFile;
					using (FileStream stream2 = File.Open(resourceInfo.SettingsMeta.Path, FileMode.Open))
					{
						resourceSettingsFile = xmlSerializer2.Deserialize(stream2) as ResourceSettingsFile;
					}
					if (resourceSettingsFile != null)
					{
						ourResource.Settings = LoadSettings(resourceSettingsFile.Settings);
					}
				}
			}
			if (resourceInfo.Scripts.Any())
			{
				Dictionary<string, string> dictionary = new Dictionary<string, string>();
				Dictionary<string, string> dictionary2 = new Dictionary<string, string>();
				Program.Output($"{resourceName}: loading scripts.. found {resourceInfo.Scripts.Count} script(s)", System.Drawing.Color.Gray, resourceName + ":", System.Drawing.Color.CadetBlue);
				foreach (ResourceScript script in resourceInfo.Scripts)
				{
					if (script.Path.EndsWith(".dll"))
					{
						Assembly targetAssembly;
						if (resourceInfo.Info.Shadowcopy)
						{
							string path = text + script.Path.Replace(".dll", ".pdb");
							byte[] rawAssembly = File.ReadAllBytes(text + script.Path);
							targetAssembly = (File.Exists(path) ? Assembly.Load(rawAssembly, File.ReadAllBytes(path)) : Assembly.Load(rawAssembly));
						}
						else
						{
							targetAssembly = Assembly.LoadFrom(text + script.Path);
						}
						IEnumerable<Script> source = InstantiateScripts(targetAssembly, resourceName);
						ourResource.Engines.AddRange(source.Select((Script sss) => new ScriptingEngine(sss, sss.GetType().Name, ourResource)));
					}
					if (script.Path.EndsWith(".cs"))
					{
						string key = File.ReadAllText(text + script.Path);
						dictionary.Add(key, script.Path);
					}
					if (script.Path.EndsWith(".vb"))
					{
						string key2 = File.ReadAllText(text + script.Path);
						dictionary2.Add(key2, script.Path);
					}
				}
				if (dictionary.Count > 0 && dictionary2.Count > 0)
				{
					Program.Output($"{resourceName}: loading {dictionary.Count} CSharp script(s) and {dictionary2.Count} VBasic script(s)", System.Drawing.Color.Gray, resourceName + ":", System.Drawing.Color.CadetBlue);
				}
				if (resourceInfo.References.Any())
				{
					Program.Output($"{resourceName}: reading referenced assemblies.. found {resourceInfo.References.Count} reference(s)", System.Drawing.Color.Gray, resourceName + ":", System.Drawing.Color.CadetBlue);
					foreach (AssemblyReferences reference in resourceInfo.References)
					{
						string key3 = reference.Name.Split("/").Last();
						if (!Assemblies.ContainsKey(key3))
						{
							Assemblies.Add(key3, text + reference.Name);
						}
					}
				}
				if (dictionary.Count > 0)
				{
					IEnumerable<Script> source2 = CompileScript(dictionary, resourceName, resourceInfo.References.Select((AssemblyReferences x) => x.Name).ToList());
					ourResource.Engines.AddRange(source2.Select((Script script) => new ScriptingEngine(script, script.GetType().Name, ourResource)));
				}
				if (dictionary2.Count > 0)
				{
					IEnumerable<Script> source3 = CompileScript(dictionary2, resourceName, resourceInfo.References.Select((AssemblyReferences x) => x.Name).ToList(), vbBasic: true);
					ourResource.Engines.AddRange(source3.Select((Script script) => new ScriptingEngine(script, script.GetType().Name, ourResource)));
				}
			}
			EventHandler.Register(ourResource);
			CommandHandler.Register(ourResource);
			RemoteEventHandler.Register(ourResource);
			RemoteProcedureHandler.Register(ourResource);
			if (!string.IsNullOrWhiteSpace(ourResource.MetaData.Map?.Path))
			{
				Program.Output(resourceName + ": loading resource map '" + ourResource.MetaData.Map?.Path + "'..", System.Drawing.Color.Gray, resourceName + ":", System.Drawing.Color.CadetBlue);
				ourResource.Map = new XmlGroup();
				ourResource.Map.Load("resources\\" + ourResource.DirectoryName + "\\" + ourResource.MetaData.Map.Path);
				LoadMap(ourResource, ourResource.Map, ourResource.MetaData.Map.Dimension);
				switch (ourResource.MetaData.Info.Type)
				{
				case ResourceType.gamemode:
					if (CurrentMap != null)
					{
						StopResource(CurrentMap.DirectoryName);
					}
					EventHandler.Parse(Event.MapChange, ourResource.DirectoryName, ourResource.Map);
					break;
				case ResourceType.map:
				{
					if (string.IsNullOrWhiteSpace(ourResource.MetaData.Info.Gamemodes))
					{
						break;
					}
					string gamemodes = ourResource.MetaData.Info.Gamemodes;
					if ((gamemodes == null || gamemodes.Split(',').Length != 1) && Gamemode == null)
					{
						break;
					}
					string gamemodes2 = ourResource.MetaData.Info.Gamemodes;
					if (gamemodes2 != null && gamemodes2.Split(',').Length == 1 && (Gamemode == null || !ourResource.MetaData.Info.Gamemodes.Split(',').Contains(Gamemode.DirectoryName)))
					{
						if (CurrentMap != null)
						{
							StopResource(CurrentMap.DirectoryName);
						}
						string gamemodes3 = ourResource.MetaData.Info.Gamemodes;
						StartResource((gamemodes3 != null) ? gamemodes3.Split(',')[0] : null);
						CurrentMap = ourResource;
						EventHandler.Parse(Event.MapChange, ourResource.DirectoryName, ourResource.Map);
					}
					else if (Gamemode != null && ourResource.MetaData.Info.Gamemodes.Split(',').Contains(Gamemode.DirectoryName))
					{
						Program.Output(resourceName + ": starting map " + ourResource.DirectoryName + "..");
						if (CurrentMap != null)
						{
							StopResource(CurrentMap.DirectoryName);
						}
						CurrentMap = ourResource;
						EventHandler.Parse(Event.MapChange, ourResource.DirectoryName, ourResource.Map);
					}
					break;
				}
				}
			}
			if (ourResource.MetaData.ExportedFunctions.Any())
			{
				Program.Output($"{resourceName}: loading exported functions.. found {ourResource.MetaData.ExportedFunctions.Count} exported function(s)", System.Drawing.Color.Gray, resourceName + ":", System.Drawing.Color.CadetBlue);
				IDictionary<string, object> dictionary3 = ExportedFunctions as IDictionary<string, object>;
				dynamic val = new ExpandoObject();
				IDictionary<string, object> resPoolDict = val as IDictionary<string, object>;
				foreach (MethodExport func in ourResource.MetaData.ExportedFunctions)
				{
					ScriptingEngine engine = (string.IsNullOrEmpty(func.Path) ? ourResource.Engines.SingleOrDefault() : ourResource.Engines.FirstOrDefault((ScriptingEngine en) => en.Filename == func.Path));
					if (engine == null)
					{
						continue;
					}
					if (string.IsNullOrWhiteSpace(func.EventName))
					{
						ExportedFunctionDelegate value = (object[] parameters) => engine.InvokeMethod(func.Name, parameters);
						resPoolDict.Add(func.Name, value);
						continue;
					}
					EventInfo eventInfo = engine.CompiledScript.GetType().GetEvent(func.EventName);
					if (eventInfo == null)
					{
						Program.Output("WARNING: Exported event " + func.EventName + " has not been found!");
						Program.Output("Available events:");
						Program.Output(string.Join(", ", from ev in engine.CompiledScript.GetType().GetEvents()
							select ev.Name));
						continue;
					}
					Console.WriteLine(func.EventName);
					resPoolDict.Add(func.EventName, null);
					ExportedEvent handler = (dynamic[] parameters) =>
					{
						if (resPoolDict[func.EventName] is ExportedEvent exportedEvent)
						{
							exportedEvent(parameters);
						}
					};
					eventInfo.AddEventHandler(engine.CompiledScript, handler);
				}
				dictionary3.Add(ourResource.DirectoryName, val);
			}
			ourResource.Engines.ForEach((ScriptingEngine r) =>
			{
				EventHandler.ParseEx(Event.ResourceStart, r);
			});
			RunningResources.Add(ourResource);
			EventHandler.Parse(Event.ResourceStartEx, ourResource.DirectoryName);
			Program.Output("-> Resource " + ourResource.DirectoryName + " started!", System.Drawing.Color.White, "->", System.Drawing.Color.LimeGreen, resourceName, System.Drawing.Color.DodgerBlue);
			return true;
		}
		catch (ArgumentNullException ex)
		{
			Program.Output("-> Error starting " + resourceName + " due compilation error(s).", System.Drawing.Color.White, "->", System.Drawing.Color.Red, resourceName, System.Drawing.Color.DodgerBlue);
			Program.Output("Exception message: " + ex.Message, ConsoleColor.Gray);
			return false;
		}
		catch (FileNotFoundException ex2)
		{
			Program.Output("-> Error starting " + resourceName + ", resource(s) not found: " + ex2.FileName.Split(",")[0], System.Drawing.Color.White, "->", System.Drawing.Color.Red, resourceName, System.Drawing.Color.DodgerBlue);
			Program.Output("WARNING: Some assemblies are not fully loaded from memory at runtime, you may have to copy your assembly into 'runtime\\' folder.", System.Drawing.Color.Yellow, "'runtime'", System.Drawing.Color.White);
			return false;
		}
		catch (ReflectionTypeLoadException ex3)
		{
			Program.Output("-> Error starting " + resourceName + " due to missing assemblies." + Environment.NewLine, System.Drawing.Color.White, "->", System.Drawing.Color.Red, resourceName, System.Drawing.Color.DodgerBlue);
			Program.Output("Exception message: " + ex3.Message, ConsoleColor.Gray);
			Exception[] loaderExceptions = ex3.LoaderExceptions;
			for (int num = 0; num < loaderExceptions.Length; num++)
			{
				Program.Output(loaderExceptions[num].Demystify().ToString(), ConsoleColor.Gray);
			}
			return false;
		}
		catch (Exception ex4)
		{
			Program.Output("-> Error starting '" + resourceName + "'", System.Drawing.Color.White, "->", System.Drawing.Color.Red);
			Program.Output(ex4?.ToString() + Environment.NewLine, ConsoleColor.Gray);
			return false;
		}
	}

	public bool StopResource(string resourceName, Resources[] resourceParent = null)
	{
		Resources resources = RunningResources.FirstOrDefault((Resources r) => r.DirectoryName == resourceName);
		if (resources == null)
		{
			return false;
		}
		Program.Output("-> Stopping " + resourceName + " resource", System.Drawing.Color.Yellow, "->", System.Drawing.Color.White, resourceName, System.Drawing.Color.DodgerBlue);
		RunningResources.Remove(resources);
		resources.Engines.ForEach((ScriptingEngine en) =>
		{
			EventHandler.ParseEx(Event.ResourceStop, en);
		});
		EventHandler.Parse(Event.ResourceStopEx, resources.DirectoryName);
		if (Gamemode == resources)
		{
			if (CurrentMap != null && CurrentMap != resources)
			{
				StopResource(CurrentMap.DirectoryName);
				CurrentMap = null;
			}
			Gamemode = null;
		}
		resources.MapEntities?.ForEach((NetHandle entity) =>
		{
			NAPI.Entity.DeleteEntity(entity);
		});
		if (CurrentMap == resources)
		{
			CurrentMap = null;
		}
		if (ExportedFunctions is IDictionary<string, object> dictionary && dictionary.ContainsKey(resources.DirectoryName))
		{
			dictionary.Remove(resources.DirectoryName);
		}
		CommandHandler.Unregister(resources.DirectoryName);
		RemoteEventHandler.Unregister(resources.DirectoryName);
		RemoteProcedureHandler.Unregister(resources.DirectoryName);
		EventHandler.Unregister(resources.DirectoryName);
		Program.Output("-> Stopped " + resourceName + "!", System.Drawing.Color.White, "->", System.Drawing.Color.LimeGreen, resourceName, System.Drawing.Color.DodgerBlue);
		return true;
	}

	public static ResourceInfo GetStoppedResourceInfo(string resourceName)
	{
		if (!Directory.Exists("resources" + Path.DirectorySeparatorChar + resourceName))
		{
			throw new FileNotFoundException("Resource does not exist.");
		}
		string text = "resources" + Path.DirectorySeparatorChar + resourceName + Path.DirectorySeparatorChar;
		if (!File.Exists(text + "meta.xml"))
		{
			throw new FileNotFoundException("meta.xml has not been found.");
		}
		XmlSerializer xmlSerializer = new XmlSerializer(typeof(ResourceInfo));
		using FileStream stream = File.OpenRead(text + "meta.xml");
		return (ResourceInfo)xmlSerializer.Deserialize(stream);
	}

	public ResourceInfo GetResourceInfo(string resourceName)
	{
		Resources resources;
		if ((resources = RunningResources.FirstOrDefault((Resources r) => r.DirectoryName == resourceName)) == null)
		{
			return GetStoppedResourceInfo(resourceName);
		}
		return resources.MetaData;
	}
}
