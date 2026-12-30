namespace AnimalCompany
{
	public class RemoveUserAvatarCacheAction : BaseAction
	{
		private string[] _userIDs;

		public RemoveUserAvatarCacheAction(string[] userIDs)
		{
			_userIDs = userIDs;
		}

		public override void Execute(AppState state)
		{
			foreach (string userID in _userIDs)
			{
				state.userAvatars.Remove(userID);
			}
		}
	}
}
