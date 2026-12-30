namespace AnimalCompany
{
	public class PlayerLeftRoomAction : BaseAction
	{
		private int _playerID;

		public PlayerLeftRoomAction(int playerID)
		{
			_playerID = playerID;
		}

		public override void Execute(AppState state)
		{
			if (state.netSession.players.TryGetValue(_playerID, out NetSessionPlayerState player))
			{
				state.netSession.players.Remove(_playerID);
				state.netSession.playerUserIDs.Remove(player.userID.value);
			}
		}
	}
}
