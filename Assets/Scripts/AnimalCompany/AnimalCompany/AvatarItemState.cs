using AnimalCompany.API;
using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class AvatarItemState : StateObject
	{
		public StatePrimitive<string> id { get; private set; }

		public StatePrimitive<string> name { get; private set; }

		public StatePrimitive<ApiAvatarItemType> type { get; private set; }

		public StatePrimitive<bool> showInShop { get; private set; }

		public StatePrimitive<int> hardPrice { get; private set; }

		public StatePrimitiveSet<string> subItems { get; private set; }

		public StatePrimitiveSet<string> subItemsFlat { get; private set; }
	}
}
