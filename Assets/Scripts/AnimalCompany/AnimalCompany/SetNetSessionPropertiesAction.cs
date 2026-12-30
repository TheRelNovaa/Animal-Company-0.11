namespace AnimalCompany
{
	public class SetNetSessionPropertiesAction : BaseAction
	{
		private SessionProperties _properties;

		public SetNetSessionPropertiesAction(SessionProperties props)
		{
			_properties = props;
		}

		public override void Execute(AppState state)
		{
			state.netSession.properties.Set(_properties);
		}
	}
}
