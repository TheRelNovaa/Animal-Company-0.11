using System.Collections.Generic;
using System.Linq;
using AnimalCompany.API;
using SpatialSys.ObservableState;
namespace AnimalCompany
{
	public class EquipItemOnDraftAvatarAction : BaseAction
	{
		private AvatarItemState _avatarItemState;

		public EquipItemOnDraftAvatarAction(AvatarItemState avatarItemState)
		{
			_avatarItemState = avatarItemState;
		}

		public override void Execute(AppState state)
		{
			UserAvatarState draftAvatar = state.user.draftAvatar;
			if (_avatarItemState.type.value.IsEquipable())
			{
				EquipItem(draftAvatar, _avatarItemState);
				return;
			}
			HashSet<AvatarItemState> subItems = new HashSet<AvatarItemState>();
			foreach (string subItemID in _avatarItemState.subItemsFlat)
			{
				if (state.avatarItems.all.TryGetValue(subItemID, out AvatarItemState subItem) && subItem.type.value.IsEquipable())
				{
					subItems.Add(subItem);
				}
			}
			if ((_avatarItemState.type.value == ApiAvatarItemType.Animal || _avatarItemState.type.value == ApiAvatarItemType.Character) && !subItems.Any(sub => sub.type.value == ApiAvatarItemType.BodyPart_Tail))
			{
				draftAvatar.tail.value = "";
			}
			foreach (AvatarItemState subItem in subItems)
			{
				if (subItem.type.value.IsEquipable())
				{
					EquipItem(draftAvatar, subItem);
				}
			}
		}

				// The original repeats this code for the item itself and for each of its sub items.
				private static void EquipItem(UserAvatarState draftAvatar, AvatarItemState item)
				{
					ApiAvatarItemType type = item.type.value;
					if (type == ApiAvatarItemType.BodyPart_Eye)
					{
						draftAvatar.eyeLeft.value = item.id.value;
						draftAvatar.eyeRight.value = item.id.value;
					}
					else if (type.IsAccesory())
					{
						foreach (StatePrimitive<string> accessory in draftAvatar.accessories)
						{
							if (App.state.avatarItems.all.TryGetValue(accessory.value, out AvatarItemState accessoryItem) && accessoryItem.type.value == type)
							{
								accessory.value = item.id.value;
								return;
							}
						}
						draftAvatar.accessories.Add().value = item.id.value;
					}
					else
					{
						StatePrimitive<string> partState = draftAvatar.GetStateFromPartType(type);
						if (partState != null)
						{
							partState.value = item.id.value;
						}
					}
				}
	}
}
