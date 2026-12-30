using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class NetSessionState : StateObject
	{
		public StatePrimitive<bool> isConnected { get; private set; }

		public StatePrimitive<string> roomCode { get; private set; }

		public StatePrimitive<int> playerCount { get; private set; }

		public NetSessionPropertiesState properties { get; private set; }

		public StatePrimitiveSet<string> playerUserIDs { get; private set; }

		public StateDictionary<int, NetSessionPlayerState> players { get; private set; }

		protected override void PostInitialize()
		{
			isConnected.RegisterDerivedState(args => isConnected.value = !string.IsNullOrEmpty(roomCode.value), roomCode);
		}
	}
}
