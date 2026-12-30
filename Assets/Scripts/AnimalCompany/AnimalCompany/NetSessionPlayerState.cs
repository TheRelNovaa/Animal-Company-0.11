using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class NetSessionPlayerState : StateObject, IStateDictionaryKeyedObject<int>
	{
		public int playerID { get; private set; }

		public StatePrimitive<string> userID { get; private set; }

		public void OnKeyAssigned(int key)
		{
			playerID = key;
		}
	}
}
