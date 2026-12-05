using System;
using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Chars;
using NeptuneEvo.Fractions.SupplyRequests;

namespace NeptuneEvo.Fractions;

public class ContainerBoxesSpawner
{
	private Vector3 _position;

	private Vector3 _rotation;

	private int _remaining;

	private readonly uint _model;

	private readonly float _boxHeight;

	private readonly Stack<GTANetworkAPI.Object> _boxes = new Stack<GTANetworkAPI.Object>();

	public ContainerBoxesSpawner(Vector3 position, Vector3 containerRotation, int countBox)
	{
		_position = position - new Vector3(0f, 0f, 1f);
		_rotation = containerRotation;
		_remaining = Math.Max(0, countBox);
		_model = NeptuneEvo.Chars.Repository.ItemsInfo[MaterialSupplyRules.Crate(ContainerSpawn.GlobalVariables.MaterialType)].Model;
		_boxHeight = ((ContainerSpawn.GlobalVariables.MaterialType == "medical") ? 0.37373564f : ((ContainerSpawn.GlobalVariables.MaterialType == "technical") ? 0.32950503f : 0.3012014f));
		int num = Math.Min(12, _remaining);
		try
		{
			for (int i = 0; i < num; i++)
			{
				_boxes.Push(NAPI.Object.CreateObject(_model, GetBoxPosition(i), _rotation));
			}
		}
		catch
		{
			RemoveAllBoxes();
			throw;
		}
	}

	public bool TryConsumeBox()
	{
		if (_remaining == 0)
		{
			return false;
		}
		_remaining--;
		if (_boxes.Count == 0)
		{
			return true;
		}
		if (_remaining >= _boxes.Count)
		{
			return true;
		}
		GTANetworkAPI.Object obj = _boxes.Pop();
		try
		{
			if (obj != null && obj.Exists)
			{
				NAPI.Entity.DeleteEntity(obj);
			}
		}
		catch
		{
		}
		return true;
	}

	public void ReturnBox()
	{
		_remaining++;
		if (_boxes.Count < Math.Min(12, _remaining))
		{
			_boxes.Push(NAPI.Object.CreateObject(_model, GetBoxPosition(_boxes.Count), _rotation));
		}
	}

	private Vector3 GetBoxPosition(int index)
	{
		float num = (float)(1 - index / 4) * 0.8f;
		double num2 = (double)_rotation.Z * Math.PI / 180.0;
		return _position + new Vector3((double)num * Math.Cos(num2), (double)num * Math.Sin(num2), (float)(index % 4) * _boxHeight);
	}

	public void RemoveBox()
	{
		TryConsumeBox();
	}

	public void RemoveAllBoxes()
	{
		_remaining = 0;
		while (_boxes.Count > 0)
		{
			GTANetworkAPI.Object obj = _boxes.Pop();
			try
			{
				if (obj != null && obj.Exists)
				{
					NAPI.Entity.DeleteEntity(obj);
				}
			}
			catch
			{
			}
		}
	}

	public int GetRemainingBoxesCount()
	{
		return _remaining;
	}
}
