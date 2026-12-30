using Fusion;

namespace AnimalCompany
{
	public class SetNetConnectionStatusAction : BaseAction
	{
		private NetworkRunner.States _state;

		private string _message;

		public SetNetConnectionStatusAction(NetworkRunner.States state, string message)
		{
			_state = state;
			_message = message;
		}

		public override void Execute(AppState state)
		{
			state.connectionStatus.state.value = _state;
			state.connectionStatus.message.value = _message;
		}
	}
}
