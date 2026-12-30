using System.Reflection;
using System.Globalization;
using UnityEngine;
using System;
using System.Collections.Generic;
using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public class StateSerialization : IStateSerialization
	{
		private Dictionary<Type, StateSerializationPair> _serializationPairs = new Dictionary<Type, StateSerializationPair>();

		private void RegisterDefaultSerializationPairs()
		{
			RegisterType<string>(value => value == null ? (JSONNode)JSONNull.CreateOrGet() : new JSONString(value.ToString()), json => json == null || json.IsNull ? null : json.Value);
			RegisterType<char>(value => new JSONString(value.ToString()), json => json.Value[0]);
			RegisterType<bool>(value => new JSONBool(value), json => json.AsBool);
			RegisterType<short>(value => new JSONNumber(value.ToString(CultureInfo.InvariantCulture)), json => (short)json.AsInt);
			RegisterType<int>(value => new JSONNumber(value.ToString(CultureInfo.InvariantCulture)), json => json.AsInt);
			RegisterType<long>(value => new JSONNumber(value.ToString(CultureInfo.InvariantCulture)), json => json.AsInt);
			RegisterType<ushort>(value => new JSONNumber(value.ToString(CultureInfo.InvariantCulture)), json => json.AsUShort);
			RegisterType<uint>(value => new JSONNumber(value.ToString(CultureInfo.InvariantCulture)), json => json.AsUInt);
			RegisterType<ulong>(value => new JSONNumber(value.ToString(CultureInfo.InvariantCulture)), json => (ulong)json.AsInt);
			RegisterType<byte>(value => new JSONNumber(value.ToString(CultureInfo.InvariantCulture)), json => json.AsByte);
			RegisterType<sbyte>(value => new JSONNumber(value.ToString(CultureInfo.InvariantCulture)), json => json.AsSByte);
			RegisterType<float>(value => new JSONNumber(value.ToString(CultureInfo.InvariantCulture)), json => json.AsFloat);
			RegisterType<double>(value => new JSONNumber(value.ToString(CultureInfo.InvariantCulture)), json => json.AsDouble);
			RegisterType<decimal>(value => new JSONNumber(value.ToString(CultureInfo.InvariantCulture)), json => (decimal)json.AsDouble);
			RegisterType<DateTime>(value => new JSONString(value.ToString("o")), json => DateTime.Parse(json.Value, null, DateTimeStyles.RoundtripKind));
			RegisterType<Vector2>(vector =>
			{
				JSONArray array = new JSONArray();
				array.Add(new JSONNumber(vector.x));
				array.Add(new JSONNumber(vector.y));
				return array;
			}, json =>
			{
				JSONArray array = json.AsArray;
				return new Vector2(array[0].AsFloat, array[1].AsFloat);
			});
			StateSerializationPair<Vector3> vector3Pair = RegisterType<Vector3>(vector =>
			{
				JSONArray array = new JSONArray();
				array.Add(new JSONNumber(vector.x));
				array.Add(new JSONNumber(vector.y));
				array.Add(new JSONNumber(vector.z));
				return array;
			}, json =>
			{
				JSONArray array = json.AsArray;
				return new Vector3(array[0].AsFloat, array[1].AsFloat, array[2].AsFloat);
			});
			RegisterType<Vector4>(vector =>
			{
				JSONArray array = new JSONArray();
				array.Add(new JSONNumber(vector.x));
				array.Add(new JSONNumber(vector.y));
				array.Add(new JSONNumber(vector.z));
				array.Add(new JSONNumber(vector.w));
				return array;
			}, json =>
			{
				JSONArray array = json.AsArray;
				return new Vector4(array[0].AsFloat, array[1].AsFloat, array[2].AsFloat, array[3].AsFloat);
			});
			RegisterType<Quaternion>(quaternion =>
			{
				JSONArray array = new JSONArray();
				array.Add(new JSONNumber(quaternion.x));
				array.Add(new JSONNumber(quaternion.y));
				array.Add(new JSONNumber(quaternion.z));
				array.Add(new JSONNumber(quaternion.w));
				return array;
			}, json =>
			{
				JSONArray array = json.AsArray;
				return new Quaternion(array[0].AsFloat, array[1].AsFloat, array[2].AsFloat, array[3].AsFloat);
			});
			RegisterType<Color>(color =>
			{
				JSONArray array = new JSONArray();
				array.Add(new JSONNumber(color.r));
				array.Add(new JSONNumber(color.g));
				array.Add(new JSONNumber(color.b));
				array.Add(new JSONNumber(color.a));
				return array;
			}, json =>
			{
				JSONArray array = json.AsArray;
				return new Color(array[0].AsFloat, array[1].AsFloat, array[2].AsFloat, array[3].AsFloat);
			});
			RegisterType<Color32>(color =>
			{
				JSONArray array = new JSONArray();
				array.Add(new JSONNumber(color.r));
				array.Add(new JSONNumber(color.g));
				array.Add(new JSONNumber(color.b));
				array.Add(new JSONNumber(color.a));
				return array;
			}, json =>
			{
				JSONArray array = json.AsArray;
				return new Color32((byte)array[0].AsInt, (byte)array[1].AsInt, (byte)array[2].AsInt, (byte)array[3].AsInt);
			});
			RegisterType<Rect>(rect =>
			{
				JSONArray array = new JSONArray();
				array.Add(new JSONNumber(rect.x));
				array.Add(new JSONNumber(rect.y));
				array.Add(new JSONNumber(rect.width));
				array.Add(new JSONNumber(rect.height));
				return array;
			}, json =>
			{
				JSONArray array = json.AsArray;
				return new Rect(array[0].AsFloat, array[1].AsFloat, array[2].AsFloat, array[3].AsFloat);
			});
			RegisterType<Bounds>(bounds =>
			{
				JSONObject result = new JSONObject();
				result["center"] = vector3Pair.serializer(bounds.center);
				result["size"] = vector3Pair.serializer(bounds.size);
				return result;
			}, json =>
			{
				JSONObject source = json.AsObject;
				return new Bounds(vector3Pair.deserializer(source["center"]), vector3Pair.deserializer(source["size"]));
			});
		}

		public bool HasSerializerForType<T>()
		{
			return _serializationPairs.ContainsKey(typeof(T));
		}

		public StateSerializationPair<T> RegisterType<T>(Func<T, JSONNode> serializer, Func<JSONNode, T> deserializer)
		{
			StateSerializationPair<T> pair = new StateSerializationPair<T>(serializer, deserializer);
			_serializationPairs.Add(typeof(T), pair);
			return pair;
		}

		public Func<T, JSONNode> GetPrimitiveToJSONConverter<T>()
		{
			return GetSerializationPair<T>().serializer;
		}

		public Func<JSONNode, T> GetPrimitiveFromJSONConverter<T>()
		{
			return GetSerializationPair<T>().deserializer;
		}

		public JSONNode PrimitiveToJSON<T>(T value)
		{
			return GetSerializationPair<T>().serializer(value);
		}

		public T PrimitiveFromJSON<T>(JSONNode json)
		{
			return GetSerializationPair<T>().deserializer(json);
		}

		private StateSerializationPair<T> GetSerializationPair<T>()
		{
			Type type = typeof(T);
			if (_serializationPairs.TryGetValue(type, out StateSerializationPair pair))
			{
				return (StateSerializationPair<T>)pair;
			}
			if (!type.IsEnum)
			{
				throw new StateSerializationException("StateSerialization: Unhandled type '" + type.FullName + "'");
			}
			StateSerializationPair underlying = _serializationPairs[Enum.GetUnderlyingType(type)];
			Func<object, JSONNode> serializer = underlying.objectSerializer;
			Func<JSONNode, object> deserializer = underlying.objectDeserializer;
			return RegisterType<T>(value => serializer(value), json => (T)deserializer(json));
		}

		public Func<object, JSONNode> GetPrimitiveToJSONConverter(Type type)
		{
			return GetObjectSerializationPair(type).objectSerializer;
		}

		public Func<JSONNode, object> GetPrimitiveFromJSONConverter(Type type)
		{
			return GetObjectSerializationPair(type).objectDeserializer;
		}

		public JSONNode PrimitiveToJSON(Type type, object value)
		{
			return GetObjectSerializationPair(type).objectSerializer(value);
		}

		public object PrimitiveFromJSON(Type type, JSONNode json)
		{
			return GetObjectSerializationPair(type).objectDeserializer(json);
		}

		private StateSerializationPair GetObjectSerializationPair(Type type)
		{
			if (_serializationPairs.TryGetValue(type, out StateSerializationPair pair))
			{
				return pair;
			}
			if (!type.IsEnum)
			{
				throw new StateSerializationException("StateSerialization: Unhandled type '" + type.FullName + "'");
			}
			return (StateSerializationPair)typeof(StateSerialization).GetMethod("GetSerializationPair", BindingFlags.Instance | BindingFlags.NonPublic).MakeGenericMethod(type).Invoke(this, new object[0]);
		}

		public StateSerialization()
		{
			RegisterDefaultSerializationPairs();
		}
	}
}
