using System;
using System.Globalization;
using System.Reflection;
using GTANetworkAPI;
using NeptuneEvo.CustomEvents.Data;
using NeptuneEvo.Functions;
using NeptuneEvo.Handles;
using NeptuneEvo.Utils;
using Redage.SDK;

namespace NeptuneEvo.CustomEvents.Methods;

public class EventParser
{
	private nLog _logger = new nLog("EventParser");

	public CustomEventAttributeData? MethodData;

	public ParameterInfo[]? Parameters;

	public string? LogicalName;

	public void Execute(Player player, params object?[] args)
	{
		try
		{
			if (MethodData == null || Parameters == null)
			{
				return;
			}
			object[] array = Array.Empty<object>();
			switch (Parameters.Length)
			{
			case 1:
				array = new object[1] { player };
				break;
			case 2:
				if (Parameters[1].ParameterType == typeof(object[]))
				{
					array = new object[2] { player, args };
				}
				break;
			}
			if (array.Length == 0)
			{
				array = new object[Parameters.Length];
				array[0] = player;
				for (int i = 0; i < Parameters.Length - 1; i++)
				{
					try
					{
						if (i >= args.Length)
						{
							Type parameterType = Parameters[i + 1].ParameterType;
							array[i + 1] = (parameterType.IsValueType ? Activator.CreateInstance(parameterType) : null);
							continue;
						}
						if (args[i] == null)
						{
							Type parameterType2 = Parameters[i + 1].ParameterType;
							array[i + 1] = (parameterType2.IsValueType ? Activator.CreateInstance(parameterType2) : null);
							continue;
						}
						Type parameterType3 = Parameters[i + 1].ParameterType;
						if (parameterType3 == typeof(uint))
						{
							if (args[i] is int num && num >= 0)
							{
								array[i + 1] = (uint)num;
								continue;
							}
							if (args[i] is ExtPlayer extPlayer)
							{
								array[i + 1] = (uint)extPlayer.Value;
								continue;
							}
							if (args[i] is Player player2)
							{
								array[i + 1] = (uint)player2.Value;
								continue;
							}
							if (args[i] is long num2)
							{
								array[i + 1] = Repository.SafeConvert(num2, 0u);
								continue;
							}
							if (args[i] is uint num3)
							{
								array[i + 1] = num3;
								continue;
							}
							if (args[i] is Vector3)
							{
								array[i + 1] = 0u;
								continue;
							}
							object obj = args[i];
							if (obj != null)
							{
								array[i + 1] = Repository.SafeConvert(obj, 0u);
							}
							continue;
						}
						if (parameterType3 == typeof(int))
						{
							if (args[i] is int num4)
							{
								array[i + 1] = num4;
								continue;
							}
							if (args[i] is ExtPlayer extPlayer2)
							{
								array[i + 1] = extPlayer2.Value;
								continue;
							}
							if (args[i] is Player player3)
							{
								array[i + 1] = player3.Value;
								continue;
							}
							if (args[i] is long num5)
							{
								array[i + 1] = Repository.SafeConvert(num5, 0);
								continue;
							}
							if (args[i] is uint num6)
							{
								array[i + 1] = Repository.SafeConvert(num6, 0);
								continue;
							}
							if (args[i] is Vector3)
							{
								array[i + 1] = 0;
								continue;
							}
							object obj2 = args[i];
							if (obj2 != null)
							{
								array[i + 1] = Repository.SafeConvert(obj2, 0);
							}
							continue;
						}
						if (parameterType3 == typeof(bool))
						{
							if (args[i] is bool flag)
							{
								array[i + 1] = flag;
							}
							else
							{
								array[i + 1] = Repository.SafeConvertToBoolean(args[i]);
							}
							continue;
						}
						if (parameterType3 == typeof(string))
						{
							array[i + 1] = args[i]?.ToString();
							continue;
						}
						if (parameterType3 == typeof(ExtVehicle))
						{
							if (args[i] is ExtVehicle extVehicle)
							{
								array[i + 1] = extVehicle;
							}
							else if (args[i] is Vehicle vehicle)
							{
								array[i + 1] = ExtVehicle.FromVehicle(vehicle);
							}
							else
							{
								array[i + 1] = null;
							}
							continue;
						}
						if (parameterType3 == typeof(ExtPlayer))
						{
							if (args[i] is ExtPlayer extPlayer3)
							{
								array[i + 1] = extPlayer3;
							}
							else if (args[i] is Player player4)
							{
								array[i + 1] = ExtPlayer.FromPlayer(player4);
							}
							else if (args[i] is Entity entity)
							{
								array[i + 1] = ExtPlayer.FromEntity(entity);
							}
							else
							{
								array[i + 1] = null;
							}
							continue;
						}
						if (parameterType3 == typeof(ExtObject))
						{
							if (args[i] is ExtObject extObject)
							{
								array[i + 1] = extObject;
							}
							else if (args[i] is GTANetworkAPI.Object obj3)
							{
								array[i + 1] = ExtObject.FromObject(obj3);
							}
							else
							{
								array[i + 1] = null;
							}
							continue;
						}
						object obj4 = args[i];
						if (obj4 != null && parameterType3.IsAssignableFrom(obj4.GetType()))
						{
							array[i + 1] = obj4;
							continue;
						}
						object obj5 = args[i];
						if (obj5 != null)
						{
							if (parameterType3 == typeof(int))
							{
								array[i + 1] = Repository.SafeConvert(obj5, 0);
							}
							else if (parameterType3 == typeof(uint))
							{
								array[i + 1] = Repository.SafeConvert(obj5, 0u);
							}
							else if (parameterType3 == typeof(long))
							{
								array[i + 1] = Repository.SafeConvert(obj5, 0L);
							}
							else if (parameterType3 == typeof(float))
							{
								array[i + 1] = Repository.SafeConvert(obj5, 0f);
							}
							else if (parameterType3 == typeof(double))
							{
								array[i + 1] = Repository.SafeConvert(obj5, 0.0);
							}
							else if (parameterType3 == typeof(bool))
							{
								array[i + 1] = Repository.SafeConvert(obj5, defaultValue: false);
							}
							else if (parameterType3 == typeof(byte))
							{
								array[i + 1] = Repository.SafeConvert(obj5, (byte)0);
							}
							else if (parameterType3 == typeof(string))
							{
								array[i + 1] = Repository.SafeConvert<string>(obj5);
							}
							else if (obj5 is IConvertible)
							{
								array[i + 1] = Convert.ChangeType(obj5, parameterType3, CultureInfo.InvariantCulture);
							}
							else
							{
								array[i + 1] = null;
							}
						}
						else
						{
							array[i + 1] = null;
						}
					}
					catch (Exception)
					{
						Type parameterType4 = Parameters[i + 1].ParameterType;
						array[i + 1] = (parameterType4.IsValueType ? Activator.CreateInstance(parameterType4) : null);
					}
				}
			}
			if (MethodData.FastInvokeHandler is FastInvokeHandler fastInvokeHandler)
			{
				if (MethodData.Instance != null)
				{
					object[] array2 = new object[array.Length];
					Array.Copy(array, array2, array.Length);
					fastInvokeHandler(MethodData.Instance, array2);
				}
			}
			else if (MethodData.FastInvokeHandler is FastInvokeHandlerStatic fastInvokeHandlerStatic)
			{
				object[] array3 = new object[array.Length];
				Array.Copy(array, array3, array.Length);
				fastInvokeHandlerStatic(array3);
			}
		}
		catch (Exception ex2)
		{
			_logger.Write("ExecuteEvent [" + MethodData?.Method?.Name + "]: " + ex2.ToString());
		}
	}
}
