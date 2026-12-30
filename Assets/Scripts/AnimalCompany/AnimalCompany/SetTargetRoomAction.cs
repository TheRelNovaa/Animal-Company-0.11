namespace AnimalCompany
{
	public class SetTargetRoomAction : BaseAction
	{
		private string _roomCode;

		private SessionProperties _properties;

		public SetTargetRoomAction(string roomCode, SessionProperties properties)
		{
			_roomCode = roomCode;
			_properties = properties;
		}

		public override void Execute(AppState state)
		{
			state.targetRoom.code.value = _roomCode;
			state.targetRoom.properties.Set(_properties);
		}
	}
}
