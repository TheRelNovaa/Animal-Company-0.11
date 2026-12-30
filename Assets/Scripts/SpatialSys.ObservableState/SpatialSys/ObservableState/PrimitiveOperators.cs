using UnityEngine;
using System;
using System.Collections.Generic;

namespace SpatialSys.ObservableState
{
	public static class PrimitiveOperators
	{
		public class Operators<T>
		{
			public Func<T, T, T> add;

			public Func<T, T, T> multiply;

			public Func<T, T, bool> equals;
		}

		private static Dictionary<Type, object> _registeredOperators = new Dictionary<Type, object>();

		static PrimitiveOperators()
		{
			Register(new Operators<string> { equals = (a, b) => a == b });
			Register(new Operators<char> { equals = (a, b) => a == b });
			Register(new Operators<bool> { equals = (a, b) => a == b });
			Register(new Operators<byte> { add = (a, b) => (byte)(a + b), multiply = (a, b) => (byte)(a * b), equals = (a, b) => a == b });
			Register(new Operators<sbyte> { add = (a, b) => (sbyte)(a + b), multiply = (a, b) => (sbyte)(a * b), equals = (a, b) => a == b });
			Register(new Operators<short> { add = (a, b) => (short)(a + b), multiply = (a, b) => (short)(a * b), equals = (a, b) => a == b });
			Register(new Operators<int> { add = (a, b) => a + b, multiply = (a, b) => a * b, equals = (a, b) => a == b });
			Register(new Operators<long> { add = (a, b) => a + b, multiply = (a, b) => a * b, equals = (a, b) => a == b });
			Register(new Operators<float> { add = (a, b) => a + b, multiply = (a, b) => a * b, equals = (a, b) => a == b });
			Register(new Operators<double> { add = (a, b) => a + b, multiply = (a, b) => a * b, equals = (a, b) => a == b });
			Register(new Operators<decimal> { add = (a, b) => a + b, multiply = (a, b) => a * b, equals = (a, b) => a == b });
			Register(new Operators<ushort> { add = (a, b) => (ushort)(a + b), multiply = (a, b) => (ushort)(a * b), equals = (a, b) => a == b });
			Register(new Operators<uint> { add = (a, b) => a + b, multiply = (a, b) => a * b, equals = (a, b) => a == b });
			Register(new Operators<ulong> { add = (a, b) => a + b, multiply = (a, b) => a * b, equals = (a, b) => a == b });
			Register(new Operators<Vector2> { add = (a, b) => a + b, multiply = (a, b) => a * b, equals = (a, b) => a == b });
			Register(new Operators<Vector3> { add = (a, b) => a + b, equals = (a, b) => a == b });
			Register(new Operators<Vector4> { add = (a, b) => a + b, equals = (a, b) => a == b });
			Register(new Operators<Quaternion> { add = (a, b) => a * b, equals = (a, b) => a == b });
			Register(new Operators<Color> { add = (a, b) => a + b, equals = (a, b) => a == b });
			Register(new Operators<Color32> { equals = (a, b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a });
			Register(new Operators<Rect> { equals = (a, b) => a == b });
			Register(new Operators<Bounds> { equals = (a, b) => a == b });
		}

		public static void Register<T>(Operators<T> operators)
		{
			_registeredOperators[typeof(T)] = operators;
		}

		public static bool TryGet<T>(out Operators<T> operators)
		{
			if (_registeredOperators.TryGetValue(typeof(T), out object value))
			{
				operators = (Operators<T>)value;
				return true;
			}
			operators = null;
			return false;
		}
	}
}
