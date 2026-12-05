using System;
using System.Collections;
using System.Collections.Generic;
using System.Xml;

namespace GTANetworkAPI;

public class XmlGroup
{
	internal XmlDocument _mapDocument;

	internal void Load(string path)
	{
		_mapDocument = new XmlDocument();
		_mapDocument.Load(path);
	}

	internal void Load(XmlNode node)
	{
		_mapDocument = new XmlDocument();
		_mapDocument.ImportNode(node, deep: false);
	}

	public XmlGroup getSubgroup(string groupName)
	{
		XmlNode xmlNode = _mapDocument.SelectSingleNode(groupName);
		if (xmlNode == null)
		{
			return null;
		}
		XmlGroup xmlGroup = new XmlGroup();
		xmlGroup.Load(xmlNode);
		return xmlGroup;
	}

	public bool hasAnyElementOfType(string typeName)
	{
		return _mapDocument.GetElementsByTagName(typeName).Count > 0;
	}

	public int getNumberOfElementsOfType(string typeName)
	{
		return _mapDocument.GetElementsByTagName(typeName).Count;
	}

	public IEnumerable<xmlElement> getElementsByType(string typeName)
	{
		XmlNodeList elementsByTagName = _mapDocument.GetElementsByTagName(typeName);
		foreach (object? item in elementsByTagName)
		{
			xmlElement xmlElement2 = new xmlElement
			{
				_XmlElement = (XmlElement)item
			};
			xmlElement2.name = xmlElement2._XmlElement.Name;
			yield return xmlElement2;
		}
	}

	public xmlElement getElementByType(string typeName)
	{
		IEnumerator enumerator = _mapDocument.GetElementsByTagName(typeName).GetEnumerator();
		try
		{
			if (enumerator.MoveNext())
			{
				object current = enumerator.Current;
				xmlElement xmlElement2 = new xmlElement
				{
					_XmlElement = (XmlElement)current
				};
				xmlElement2.name = xmlElement2._XmlElement.Name;
				return xmlElement2;
			}
		}
		finally
		{
			IDisposable disposable = enumerator as IDisposable;
			if (disposable != null)
			{
				disposable.Dispose();
			}
		}
		return null;
	}
}
