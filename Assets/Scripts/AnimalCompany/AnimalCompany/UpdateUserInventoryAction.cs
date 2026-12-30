using AnimalCompany.API;

namespace AnimalCompany
{
	public class UpdateUserInventoryAction : BaseAction
	{
		private ApiUserInventory _inventory;

		public UpdateUserInventoryAction(ApiUserInventory inventory)
		{
			_inventory = inventory;
		}

		public override void Execute(AppState state)
		{
			state.user.inventory.FromApiModel(_inventory);
		}
	}
}
