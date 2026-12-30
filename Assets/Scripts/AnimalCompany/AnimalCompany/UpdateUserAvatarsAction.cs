using AnimalCompany.API;

namespace AnimalCompany
{
	public class UpdateUserAvatarsAction : BaseAction
	{
		private AnimalCompanyAPI.GetAvatarsResponse _response;

		public UpdateUserAvatarsAction(AnimalCompanyAPI.GetAvatarsResponse response)
		{
			_response = response;
		}

		public override void Execute(AppState state)
		{
			for (int i = 0; i < _response.avatars.Length; i++)
			{
				string userID = _response.userIDs[i];
				state.userAvatars.GetOrAddValue(userID).FromApiModel(_response.avatars[i], userID);
			}
		}
	}
}
