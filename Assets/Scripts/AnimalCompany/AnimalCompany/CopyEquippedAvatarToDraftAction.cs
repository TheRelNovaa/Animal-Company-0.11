namespace AnimalCompany
{
	public class CopyEquippedAvatarToDraftAction : BaseAction
	{
		public override void Execute(AppState state)
		{
			state.user.avatar.CopyTo(state.user.draftAvatar);
		}
	}
}
