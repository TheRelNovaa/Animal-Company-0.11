using Fusion;
using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class NetConnectionStatus : StateObject
	{
		public StatePrimitive<NetworkRunner.States> state { get; private set; }

		public StatePrimitive<string> message { get; private set; }
	}
}
