using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace GTANetworkInternals;

[Serializable]
[XmlRoot("meta")]
public class ResourceInfo
{
	[XmlElement("info")]
	public ResourceMetaInfo Info { get; set; }

	[XmlElement("script")]
	public List<ResourceScript> Scripts { get; set; }

	[XmlElement("file")]
	public List<FilePath> Files { get; set; }

	[XmlElement("assembly")]
	public List<AssemblyReferences> References { get; set; }

	[XmlElement("include")]
	public List<RequiredResource> Includes { get; set; }

	[XmlElement("map")]
	public MapSource Map { get; set; }

	[XmlElement("export")]
	public List<MethodExport> ExportedFunctions { get; set; }

	[XmlElement("acl")]
	public ResourceAcl ResourceACL { get; set; }

	[XmlElement("settings")]
	public ResourceSettingsMeta SettingsMeta { get; set; }

	[XmlElement("config")]
	public List<ResourceConfigFile> ConfigFiles { get; set; }
}
