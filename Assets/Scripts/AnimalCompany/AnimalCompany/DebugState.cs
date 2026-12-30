using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public class DebugState : StateObject
	{
		public const string PLAYER_PREFS_LOCAL_LOG_LEVEL = "DebugLocalLogLevel";

		public const string PLAYER_PREFS_REMOTE_LOG_LEVEL = "DebugRemoteLogLevel";

		public StatePrimitive<LogLevel> logLevel { get; private set; }

		public StatePrimitive<LogChannel> logChannelFlags { get; private set; }

		public StatePrimitive<LogLevel> remoteLogLevel { get; private set; }

		public StatePrimitive<LogChannel> remoteLogChannelFlags { get; private set; }
	}
}
