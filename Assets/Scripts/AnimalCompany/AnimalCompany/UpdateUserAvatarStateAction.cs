using AnimalCompany.API;

namespace AnimalCompany
{
	public class UpdateUserAvatarStateAction : BaseAction
	{
		private ApiUserAvatar _avatar;

		public UpdateUserAvatarStateAction(ApiUserAvatar avatar)
		{
			_avatar = avatar;
		}

		public override void Execute(AppState state)
		{
			state.user.avatar.FromApiModel(_avatar, state.user.userID.value);
			state.user.avatar.CopyTo(state.user.draftAvatar);
		}
	}
}
