using UnityEngine;
using System;
using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public sealed class AppState : StateRoot
	{
		public StatePrimitive<bool> startupCompleted { get; private set; }

		public StatePrimitive<AppPlatform> platform { get; private set; }

		public StatePrimitive<string> clientVersion { get; private set; }

		public StatePrimitive<string> clientVersionSHA { get; private set; }

		public StatePrimitive<string> clientUserAgent { get; private set; }

		public StatePrimitive<string> apiOrigin { get; private set; }

		public StatePrimitive<string> apiToken { get; private set; }

		public StatePrimitive<bool> apiSocketConnected { get; private set; }

		public StatePrimitive<DateTime> softCurrencyResetTime { get; private set; }

		public DebugState debug { get; private set; }

		public StatePrimitive<bool> isLoggedIn { get; private set; }

		public UserState user { get; private set; }

		public ProductsState products { get; private set; }

		public AvatarItemsState avatarItems { get; private set; }

		public StateDictionary<string, UserAvatarState> userAvatars { get; private set; }

		public NetSessionState netSession { get; private set; }

		public NetConnectionStatus connectionStatus { get; private set; }

		public NetSessionTargetRoomState targetRoom { get; private set; }

		public AppState()
			: base(new NoOpObservationContext(), new NoOpTypeIDManifest())
		{
		}

		public AppState(IStateObservationContext context, IStateTypeIDManifest typeIDManifest)
			: base(context, typeIDManifest)
		{
		}

		protected override void PostInitialize()
		{
			clientUserAgent.RegisterDerivedState(args =>
			{
				if (clientVersion.value == null)
				{
					clientUserAgent.value = null;
					return;
				}
				clientUserAgent.value = API.APIHelper.ToAPIPlatform(platform).ToString() + (Application.isEditor ? "-Editor" : null) + " " + clientVersion.value + "_" + clientVersionSHA.value;
			}, clientVersion, clientVersionSHA, platform);
		}

		public override void Reset(bool recursively = true)
		{
			base.Reset(recursively);
		}
	}
}
