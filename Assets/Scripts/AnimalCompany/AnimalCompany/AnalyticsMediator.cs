using SpatialSys.ObservableState;
using UnityEngine;

namespace AnimalCompany
{
	public class AnalyticsMediator : MonoBehaviour
	{
		private void Awake()
		{
			string version = App.state.clientVersion.value;
			Analytics.Register("AppVersionShort", version.Substring(0, version.LastIndexOf('.')));
			App.RegisterObserver(HandleAnalyticsAppStateChanged, App.state.user.username);
		}

		private void OnDestroy()
		{
			App.DeregisterObserver(HandleAnalyticsAppStateChanged);
		}

		private void HandleAnalyticsAppStateChanged(StateChangedEventArgs args)
		{
			Analytics.Register("OculusID", App.state.user.username.value);
		}
	}
}
