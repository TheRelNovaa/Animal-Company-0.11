using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AnimalCompany.API;
using SpatialSys.CommandLib;

namespace AnimalCompany
{
	public class PollBootstrapCommand : CustomCoroutineCommand
	{
		private const int POLL_INTERVAL_SECONDS = 300;

		public override IEnumerator<Command> ExecuteAsync()
		{
			ApiBootstrapRequest req = new ApiBootstrapRequest();
			while (true)
			{
				yield return Commands.WaitForSeconds(POLL_INTERVAL_SECONDS);
				TaskCommand<AnimalCompanyAPI.ClientBootstrapResponse> bootstrapRequestCmd = Commands.Task("ApiBootstrap", token => App.api.BootstrapAsync(App.apiSession, req, token));
				bootstrapRequestCmd.propagateAbortToParents = false;
				yield return bootstrapRequestCmd;
				if (!bootstrapRequestCmd.isAborted)
				{
					App.ExecuteAction(new ApplyBootstrapStateAction(bootstrapRequestCmd.result).SetSilent());
				}
			}
		}
	}
}
