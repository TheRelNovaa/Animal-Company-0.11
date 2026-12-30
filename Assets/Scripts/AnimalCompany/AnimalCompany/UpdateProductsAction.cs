using System.Collections.Generic;
using AnimalCompany.API;

namespace AnimalCompany
{
	public class UpdateProductsAction : BaseAction
	{
		private IEnumerable<ApiProduct> _products;

		public UpdateProductsAction(IEnumerable<ApiProduct> products)
		{
			_products = products;
		}

		public override void Execute(AppState state)
		{
			foreach (ApiProduct product in _products)
			{
				ProductState productState = state.products.all.GetOrAddValue(product.id);
				productState.id.value = product.id;
				productState.name.value = product.name;
				productState.enabled.value = product.enabled;
				productState.rewardSoft.value = product.rewardSoft;
				productState.rewardHard.value = product.rewardHard;
				productState.rewardAvatarItems.AssignValues(product.rewardAvatarItems);
				productState.rewardAvatarItemsFlat.AssignValues(product.rewardAvatarItemsFlat);
			}
		}
	}
}
