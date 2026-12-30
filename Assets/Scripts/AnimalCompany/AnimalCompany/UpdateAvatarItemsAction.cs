using System;
using System.Collections.Generic;
using AnimalCompany.API;

namespace AnimalCompany
{
	public class UpdateAvatarItemsAction : BaseAction
	{
		private IEnumerable<ApiAvatarItem> _items;

		public UpdateAvatarItemsAction(IEnumerable<ApiAvatarItem> items)
		{
			_items = items;
		}

		public override void Execute(AppState state)
		{
			foreach (ApiAvatarItem item in _items)
			{
				AvatarItemState itemState = state.avatarItems.all.GetOrAddValue(item.id);
				itemState.id.value = item.id;
				itemState.name.value = item.name;
				itemState.type.value = Enum.Parse<ApiAvatarItemType>(item.type);
				itemState.showInShop.value = item.showInShop;
				itemState.hardPrice.value = item.hardPrice;
				itemState.subItems.AssignValues(item.subItems);
				itemState.subItemsFlat.AssignValues(item.subItemsFlat);
			}
		}
	}
}
