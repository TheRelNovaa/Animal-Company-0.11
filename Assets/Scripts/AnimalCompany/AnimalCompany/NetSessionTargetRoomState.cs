using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class NetSessionTargetRoomState : StateObject
	{
		public StatePrimitive<string> code { get; private set; }

		public NetSessionPropertiesState properties { get; private set; }
	}
}
