using UnityEngine;
using System.Linq;
using System.Collections.Generic;

namespace AnimalCompany
{
	public static class AvatarItemUtil
	{
		public static bool TryGetParentItem(AvatarItemState item, out AvatarItemState parentItem)
		{
			parentItem = null;
			foreach (AvatarItemState candidate in App.state.avatarItems.all.Values)
			{
				if (candidate.subItemsFlat.Contains(item.id.value) && (parentItem == null || parentItem.subItemsFlat.Count < candidate.subItemsFlat.Count))
				{
					parentItem = candidate;
				}
			}
			return parentItem != null;
		}

		public static HashSet<AvatarItemState> GetItemsToPurchaseForDraftAvatar()
		{
			HashSet<AvatarItemState> items = new HashSet<AvatarItemState>();
			foreach (string itemID in App.state.user.draftAvatar.itemIDs)
			{
				if (!App.state.avatarItems.all.TryGetValue(itemID, out AvatarItemState item))
				{
					Debug.LogError("Item not in All Items, but on Draft Avatar: " + itemID + ". Will be ignored.");
					continue;
				}
				AvatarItemState itemToPurchase = TryGetParentItem(item, out AvatarItemState parentItem) ? parentItem : item;
				if (!IsItemOwned(itemToPurchase.id.value))
				{
					items.Add(itemToPurchase);
				}
			}
			return items;
		}

		public static bool ValidateCart(HashSet<AvatarItemState> cartItems)
		{
			foreach (AvatarItemState cartItem in cartItems)
			{
				if (IsItemUnownedProduct(cartItem.id.value))
				{
					return false;
				}
			}
			return true;
		}

		public static bool IsItemOwned(string itemID)
		{
			if (App.state.avatarItems.all.TryGetValue(itemID, out AvatarItemState item) && TryGetParentItem(item, out AvatarItemState parentItem))
			{
				return App.state.user.inventory.avatarItems.Contains(parentItem.id.value);
			}
			return App.state.user.inventory.avatarItems.Contains(itemID);
		}

		public static bool IsItemUnownedProduct(string itemID)
		{
			foreach (ProductState product in App.state.products.all.Values)
			{
				if (product.rewardAvatarItems.Contains(itemID) && !App.state.user.inventory.avatarItems.Contains(itemID))
				{
					return true;
				}
			}
			return false;
		}
	}
}
