using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class UserWalletState : StateObject
	{
		public StatePrimitive<int> softCurrency { get; private set; }

		public StatePrimitive<int> hardCurrency { get; private set; }
	}
}
