using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class ProductState : StateObject
	{
		public StatePrimitive<string> id { get; private set; }

		public StatePrimitive<string> name { get; private set; }

		public StatePrimitive<bool> enabled { get; private set; }

		public StatePrimitive<string> formattedPrice { get; private set; }

		public StatePrimitive<int> rewardSoft { get; private set; }

		public StatePrimitive<int> rewardHard { get; private set; }

		public StatePrimitiveSet<string> rewardAvatarItems { get; private set; }

		public StatePrimitiveSet<string> rewardAvatarItemsFlat { get; private set; }
	}
}
