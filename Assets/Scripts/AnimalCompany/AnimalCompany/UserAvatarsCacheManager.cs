using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AnimalCompany.API;
using SpatialSys.CommandLib;
using SpatialSys.ObservableState;
using UnityEngine;

namespace AnimalCompany
{
	public class UserAvatarsCacheManager : MonoBehaviour
	{
		private const int CACHE_CLEAR_MINUTES = 15;

		private static UserAvatarsCacheManager _instance;

		private CommandHandle _fetchCmdHandle = CommandHandle.Default;

		private HashSet<string> _usersToRefresh = new HashSet<string>();

		private void Awake()
		{
			if (_instance != null)
			{
				Destroy(this);
				return;
			}
			_instance = this;
			App.RegisterObserverForSelf(HandlePlayerJoined, App.state.netSession.isConnected, App.state.netSession.playerUserIDs);
		}

		private void OnDestroy()
		{
			if (_instance == this)
			{
				App.DeregisterObserver(HandlePlayerJoined);
				_fetchCmdHandle.Cancel();
			}
		}

		private void HandlePlayerJoined(StateChangedEventArgs args)
		{
			if (_fetchCmdHandle.hasFinalized)
			{
				_fetchCmdHandle = App.ScheduleCommand(Commands.Coroutine(FetchPlayerAvatarData));
			}
		}

		private IEnumerator<Command> FetchPlayerAvatarData()
		{
			string[] usersToFetch = App.state.netSession.playerUserIDs
				.Where(userID => userID != App.state.user.userID.value && !App.state.userAvatars.TryGetValue(userID, out UserAvatarState _))
				.Concat(_usersToRefresh)
				.ToArray();
			if (usersToFetch.Length == 0)
			{
				yield break;
			}
			if (usersToFetch.Length > 20)
			{
				usersToFetch = usersToFetch.Take(20).ToArray();
			}
			TaskCommand<AnimalCompanyAPI.GetAvatarsResponse> fetchCommand = Commands.Task(t => App.api.GetAvatarsAsync(App.apiSession, usersToFetch, t));
			yield return fetchCommand;
			App.ExecuteActionOrDelay(new UpdateUserAvatarsAction(fetchCommand.result));
			_usersToRefresh.ExceptWith(fetchCommand.result.userIDs);
			string[] missingUserIDs = usersToFetch.Except(fetchCommand.result.userIDs).ToArray();
			if (missingUserIDs.Length != 0)
			{
				App.ExecuteActionOrDelay(new UpdateUserAvatarsAction(new AnimalCompanyAPI.GetAvatarsResponse
				{
					userIDs = missingUserIDs,
					avatars = new ApiUserAvatar[missingUserIDs.Length]
				}));
			}
			string[] expiredUserIDs = App.state.userAvatars
				.Where(kvp => !App.state.netSession.playerUserIDs.Contains(kvp.Key) && kvp.Value.dataUpdatedAt.value < DateTime.Now.AddMinutes(-CACHE_CLEAR_MINUTES))
				.Select(kvp => kvp.Key)
				.ToArray();
			if (expiredUserIDs.Length != 0)
			{
				App.ExecuteActionOrDelay(new RemoveUserAvatarCacheAction(expiredUserIDs));
			}
			yield return Commands.WaitForSeconds(10f);
			if (ShouldFetch())
			{
				_fetchCmdHandle = App.ExecuteCommand(Commands.Coroutine(FetchPlayerAvatarData));
			}
		}

		private bool ShouldFetch()
		{
			return _usersToRefresh.Count > 0 || App.state.netSession.playerUserIDs.Any(userID => !App.state.userAvatars.ContainsKey(userID) && userID != App.state.user.userID);
		}

		public static void RefetchUserAvatar(string userID)
		{
			if (_instance == null || string.IsNullOrEmpty(userID))
			{
				return;
			}
			_instance._usersToRefresh.Add(userID);
			if (_instance._fetchCmdHandle.hasFinalized && _instance.ShouldFetch())
			{
				_instance._fetchCmdHandle = App.ExecuteCommand(Commands.Coroutine(_instance.FetchPlayerAvatarData));
			}
		}
	}
}
