using AnimalCompany.API;

namespace AnimalCompany
{
	public class ClearAccessoryFromDraftAvatarAction : BaseAction
	{
		private ApiAvatarItemType _accessoryType;

		public ClearAccessoryFromDraftAvatarAction(ApiAvatarItemType accessory)
		{
			_accessoryType = accessory;
		}

		public override void Execute(AppState state)
		{
			UserAvatarState draftAvatar = state.user.draftAvatar;
			if (!_accessoryType.IsAccesory())
			{
				return;
			}
			for (int i = 0; i < draftAvatar.accessories.Count; i++)
			{
				if (App.state.avatarItems.all.TryGetValue(draftAvatar.accessories[i].value, out AvatarItemState item) && item.type.value == _accessoryType)
				{
					draftAvatar.accessories.Remove(draftAvatar.accessories[i]);
					break;
				}
			}
		}
	}
}
