namespace AnimalCompany
{
	public class ApplyLogSettingsAction : BaseAction
	{
		private LogLevel _logLevel;

		private LogChannel _logChannelFlags;

		private LogLevel _remoteLogLevel;

		private LogChannel _remoteLogChannelFlags;

		public ApplyLogSettingsAction(LogLevel logLevel, LogChannel logChannelFlags, LogLevel remoteLogLevel, LogChannel remoteLogChannelFlags)
		{
			_logLevel = logLevel;
			_logChannelFlags = logChannelFlags;
			_remoteLogLevel = remoteLogLevel;
			_remoteLogChannelFlags = remoteLogChannelFlags;
		}

		public override void Execute(AppState state)
		{
			state.debug.logLevel.value = _logLevel;
			state.debug.logChannelFlags.value = _logChannelFlags;
			state.debug.remoteLogLevel.value = _remoteLogLevel;
			state.debug.remoteLogChannelFlags.value = _remoteLogChannelFlags;
		}
	}
}
