namespace AnimalCompany
{
	public class PlayerJoinedRoomAction : BaseAction
	{
		private int _playerID;

		private string _userID;

		public PlayerJoinedRoomAction(int playerID, string userID)
		{
			_playerID = playerID;
			_userID = userID;
		}

		public override void Execute(AppState state)
		{
			state.netSession.players.GetOrAddValue(_playerID).userID.value = _userID;
			if (!string.IsNullOrEmpty(_userID))
			{
				state.netSession.playerUserIDs.Add(_userID);
			}
		}
	}
}
