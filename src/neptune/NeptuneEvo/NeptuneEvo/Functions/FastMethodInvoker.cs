using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace NeptuneEvo.Functions;

internal class FastMethodInvoker
{
	public Delegate GetMethodInvoker(MethodInfo methodInfo)
	{
		if (!methodInfo.IsStatic)
		{
			return GetNonStaticMethodInvoker(methodInfo);
		}
		return GetStaticMethodInvoker(methodInfo);
	}

	private FastInvokeHandlerStatic GetStaticMethodInvoker(MethodInfo methodInfo)
	{
		DynamicMethod dynamicMethod = new DynamicMethod(string.Empty, typeof(object), new Type[1] { typeof(object[]) }, methodInfo.DeclaringType.Module);
		ILGenerator iLGenerator = dynamicMethod.GetILGenerator();
		IEnumerable<Type> enumerable = from p in methodInfo.GetParameters()
			select p.ParameterType;
		int num = 0;
		foreach (Type item in enumerable)
		{
			iLGenerator.Emit(OpCodes.Ldarg_0);
			EmitInt(num++, iLGenerator);
			iLGenerator.Emit(OpCodes.Ldelem_Ref);
			EmitCast(item, iLGenerator);
		}
		iLGenerator.EmitCall(OpCodes.Call, methodInfo, null);
		if (methodInfo.ReturnType == typeof(void))
		{
			iLGenerator.Emit(OpCodes.Ldnull);
		}
		else if (methodInfo.ReturnType.IsValueType)
		{
			iLGenerator.Emit(OpCodes.Box, methodInfo.ReturnType);
		}
		iLGenerator.Emit(OpCodes.Ret);
		return (FastInvokeHandlerStatic)dynamicMethod.CreateDelegate(typeof(FastInvokeHandlerStatic));
	}

	private FastInvokeHandler GetNonStaticMethodInvoker(MethodInfo methodInfo)
	{
		DynamicMethod dynamicMethod = new DynamicMethod(string.Empty, typeof(object), new Type[2]
		{
			typeof(object),
			typeof(object[])
		}, methodInfo.DeclaringType.Module);
		ILGenerator iLGenerator = dynamicMethod.GetILGenerator();
		IEnumerable<Type> enumerable = from p in methodInfo.GetParameters()
			select p.ParameterType;
		iLGenerator.Emit(OpCodes.Ldarg_0);
		int num = 0;
		foreach (Type item in enumerable)
		{
			iLGenerator.Emit(OpCodes.Ldarg_1);
			EmitInt(num++, iLGenerator);
			iLGenerator.Emit(OpCodes.Ldelem_Ref);
			EmitCast(item, iLGenerator);
		}
		iLGenerator.EmitCall(OpCodes.Call, methodInfo, null);
		if (methodInfo.ReturnType == typeof(void))
		{
			iLGenerator.Emit(OpCodes.Ldnull);
		}
		else if (methodInfo.ReturnType.IsValueType)
		{
			iLGenerator.Emit(OpCodes.Box, methodInfo.ReturnType);
		}
		iLGenerator.Emit(OpCodes.Ret);
		return (FastInvokeHandler)dynamicMethod.CreateDelegate(typeof(FastInvokeHandler));
	}

	private void EmitCast(Type toType, ILGenerator gen)
	{
		gen.Emit(toType.IsValueType ? OpCodes.Unbox_Any : OpCodes.Castclass, toType);
	}

	private void EmitInt(int i, ILGenerator gen)
	{
		if (i > 8)
		{
			gen.Emit(OpCodes.Ldc_I4_S, (byte)i);
			return;
		}
		gen.Emit(i switch
		{
			0 => OpCodes.Ldc_I4_0, 
			1 => OpCodes.Ldc_I4_1, 
			2 => OpCodes.Ldc_I4_2, 
			3 => OpCodes.Ldc_I4_3, 
			4 => OpCodes.Ldc_I4_4, 
			5 => OpCodes.Ldc_I4_5, 
			6 => OpCodes.Ldc_I4_6, 
			7 => OpCodes.Ldc_I4_7, 
			8 => OpCodes.Ldc_I4_8, 
			_ => throw new Exception(), 
		});
	}
}
