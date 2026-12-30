using System;
using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public interface IStateSerialization
	{
		bool HasSerializerForType<T>();

		StateSerializationPair<T> RegisterType<T>(Func<T, JSONNode> serializer, Func<JSONNode, T> deserializer);

		Func<T, JSONNode> GetPrimitiveToJSONConverter<T>();

		Func<JSONNode, T> GetPrimitiveFromJSONConverter<T>();

		JSONNode PrimitiveToJSON<T>(T value);

		T PrimitiveFromJSON<T>(JSONNode json);

		Func<object, JSONNode> GetPrimitiveToJSONConverter(Type type);

		Func<JSONNode, object> GetPrimitiveFromJSONConverter(Type type);

		JSONNode PrimitiveToJSON(Type type, object value);

		object PrimitiveFromJSON(Type type, JSONNode json);
	}
}
