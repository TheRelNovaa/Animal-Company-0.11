using Oculus.Platform.Models;

namespace AnimalCompany
{
	public class UpdateMetaQuestAddOnsAction : BaseAction
	{
		private ProductList _products;

		public UpdateMetaQuestAddOnsAction(ProductList products)
		{
			_products = products;
		}

		public override void Execute(AppState state)
		{
			foreach (Product product in _products)
			{
				if (state.products.all.TryGetValue(product.Sku, out ProductState productState))
				{
					productState.formattedPrice.value = product.FormattedPrice;
				}
			}
		}
	}
}
