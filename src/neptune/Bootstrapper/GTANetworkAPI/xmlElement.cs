using System;
using System.Globalization;
using System.Xml;

namespace GTANetworkAPI;

public class xmlElement
{
	internal XmlElement _XmlElement;

	public string name;

	public bool hasElementData(string elementName)
	{
		return _XmlElement.HasAttribute(elementName);
	}

	public T getElementData<T>(string elementName)
	{
		if (!_XmlElement.HasAttribute(elementName))
		{
			return default;
		}
		return (T)Convert.ChangeType(_XmlElement.GetAttribute(elementName), typeof(T), CultureInfo.InvariantCulture);
	}
}
