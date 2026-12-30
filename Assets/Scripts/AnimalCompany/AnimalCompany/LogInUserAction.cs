using UnityEngine;
namespace AnimalCompany
{
	public class LogInUserAction : BaseAction
	{
		private AuthCommands.LoginResult _loginResult;

		public LogInUserAction(AuthCommands.LoginResult loginResult)
		{
			_loginResult = loginResult;
		}

		public override void Execute(AppState state)
		{
			new UpdateUserAccountAction(_loginResult.account).Execute(state);
			state.user.avatar.FromApiModel(_loginResult.avatar, _loginResult.account.User.Id);
			state.user.draftAvatar.FromApiModel(_loginResult.avatar, _loginResult.account.User.Id);
			new UpdateUserInventoryAction(_loginResult.inventory).Execute(state);
			if (Application.isEditor)
			{
				state.user.isDeveloper.value = true;
			}
			if (state.user.isDeveloper && state.debug.remoteLogLevel.value < LogLevel.Debug)
			{
				state.debug.remoteLogLevel.value = LogLevel.Debug;
			}
			else
			{
				float value = UnityEngine.Random.value;
				if (value < 0.01f && state.debug.remoteLogLevel.value < LogLevel.Info)
				{
					state.debug.remoteLogLevel.value = LogLevel.Info;
				}
				else if (value < 0.005f && state.debug.remoteLogLevel.value < LogLevel.Debug)
				{
					state.debug.remoteLogLevel.value = LogLevel.Debug;
				}
			}
			state.isLoggedIn.value = true;
		}
	}
}
