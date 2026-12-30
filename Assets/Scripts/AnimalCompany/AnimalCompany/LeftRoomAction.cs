namespace AnimalCompany
{
	public class LeftRoomAction : BaseAction
	{
		public override void Execute(AppState state)
		{
			state.netSession.Reset();
		}
	}
}
