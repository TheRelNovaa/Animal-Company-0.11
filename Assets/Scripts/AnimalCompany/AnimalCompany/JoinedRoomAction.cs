using System.Collections.Generic;

namespace AnimalCompany
{
	public class JoinedRoomAction : BaseAction
	{
		private string _roomCode;

		private Dictionary<int, string> _players;

		public JoinedRoomAction(string roomCode, Dictionary<int, string> players)
		{
			_roomCode = roomCode;
			_players = players;
		}

		public override void Execute(AppState state)
		{
			state.netSession.roomCode.value = _roomCode;
			foreach (KeyValuePair<int, string> player in _players)
			{
				new PlayerJoinedRoomAction(player.Key, player.Value).Execute(state);
			}
		}
	}
}
