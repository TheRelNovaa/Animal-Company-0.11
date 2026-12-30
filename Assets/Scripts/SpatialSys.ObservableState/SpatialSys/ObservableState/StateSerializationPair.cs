using System;
using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public abstract class StateSerializationPair
	{
		public Func<object, JSONNode> objectSerializer { get; protected set; }

		public Func<JSONNode, object> objectDeserializer { get; protected set; }
	}
	public class StateSerializationPair<T> : StateSerializationPair
	{
		public Func<T, JSONNode> serializer { get; private set; }

		public Func<JSONNode, T> deserializer { get; private set; }

		public StateSerializationPair(Func<T, JSONNode> serializer, Func<JSONNode, T> deserializer)
		{
			this.serializer = serializer;
			this.deserializer = deserializer;
			objectSerializer = (object x) => serializer((T)x);
			objectDeserializer = (JSONNode x) => deserializer(x);
		}
	}
}
