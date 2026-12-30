namespace AnimalCompany
{
	public class InitializeAppAction : BaseAction
	{
		private AppPlatform _platform;

		private string _clientVersion;

		private string _clientVersionSHA;

		private string _apiOrigin;

		private string _apiToken;

		public InitializeAppAction(AppPlatform platform, string clientVersion, string clientVersionSHA, string apiOrigin, string apiToken)
		{
			_platform = platform;
			_clientVersion = clientVersion;
			_clientVersionSHA = clientVersionSHA;
			_apiOrigin = apiOrigin;
			_apiToken = apiToken;
		}

		public override void Execute(AppState state)
		{
			state.platform.value = _platform;
			state.clientVersion.value = _clientVersion;
			state.clientVersionSHA.value = _clientVersionSHA;
			state.apiOrigin.value = _apiOrigin;
			state.apiToken.value = _apiToken;
		}
	}
}
