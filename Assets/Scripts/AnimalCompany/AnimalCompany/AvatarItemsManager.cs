using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using AnimalCompany.API;
using SpatialSys.CommandLib;
using UnityEngine;

namespace AnimalCompany
{
	public class AvatarItemsManager : MonoBehaviour
	{
		private class FetchItemsCommand : CustomCoroutineCommand
		{
			public override IEnumerator<Command> ExecuteAsync()
			{
				int delay = 50;
				while (!hasFinalized)
				{
					TaskCommand<ApiAvatarItem[]> getItemsCmd = Commands.Task(token => App.api.GetAvatarItemsAsync(App.apiSession, token));
					yield return getItemsCmd;
					if (getItemsCmd.result != null && getItemsCmd.result.Length != 0)
					{
						App.ExecuteAction(new UpdateAvatarItemsAction(getItemsCmd.result));
						yield break;
					}
					yield return Commands.WaitForSeconds(delay);
					delay += 10;
				}
			}
		}

		private CommandHandle _fetchCommandHandle = CommandHandle.Default;

		private void Awake()
		{
			_fetchCommandHandle = App.ScheduleCommand(new FetchItemsCommand());
		}

		private void OnDestroy()
		{
			_fetchCommandHandle.Cancel();
		}
	}
}
