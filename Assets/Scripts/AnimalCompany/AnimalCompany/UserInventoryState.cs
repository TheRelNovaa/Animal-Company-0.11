using AnimalCompany.API;
using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class UserInventoryState : StateObject
	{
		public StatePrimitiveSet<string> avatarItems { get; private set; }

		public void FromApiModel(string[] apiModelRaw)
		{
			avatarItems.AssignValues(apiModelRaw);
		}

		public void FromApiModel(ApiUserInventory apiModel)
		{
			avatarItems.AssignValues(apiModel.avatarItems);
		}
	}
}
