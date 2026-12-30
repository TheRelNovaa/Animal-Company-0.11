using System;

namespace SpatialSys.ObservableState
{
	[Serializable]
	public class StateSerializationException : Exception
	{
		public StateSerializationException()
		{
		}

		public StateSerializationException(string message) : base(message)
		{
		}

		public StateSerializationException(string message, Exception inner) : base(message, inner)
		{
		}
	}
}
