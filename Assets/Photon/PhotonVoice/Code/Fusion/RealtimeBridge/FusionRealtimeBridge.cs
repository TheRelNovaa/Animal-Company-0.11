namespace Photon.Voice.Fusion.Bridge
{
    using global::Fusion;
    using PhotonAppSettings = global::Fusion.Photon.Realtime.PhotonAppSettings;

    // Fusion 2.1 uses Photon Realtime v5, Photon Voice 2 uses v4. Both define the same type names,
    // so this assembly reads the v5 values and passes them on as plain types.
    public static class FusionRealtimeBridge
    {
        public struct Settings
        {
            public string AppIdVoice, AppIdVideo, AppVersion, FixedRegion, Server, ProxyServer, BestRegionSummaryFromStorage;
            public bool UseNameServer, EnableProtocolFallback;
            public int Port, Protocol, AuthMode, NetworkLogging;
        }

        public struct Auth
        {
            public string UserId, AuthGetParameters;
            public int AuthType;
            public object AuthPostData;
        }

        public static Settings GetSettings()
        {
            var s = PhotonAppSettings.Global.AppSettings;
            return new Settings
            {
                AppIdVoice = s.AppIdVoice,
                AppIdVideo = s.AppIdVideo,
                AppVersion = s.AppVersion,
                FixedRegion = s.FixedRegion,
                Server = s.Server,
                ProxyServer = s.ProxyServer,
                BestRegionSummaryFromStorage = s.BestRegionSummaryFromStorage,
                UseNameServer = s.UseNameServer,
                EnableProtocolFallback = s.EnableProtocolFallback,
                Port = s.Port,
                Protocol = (int)s.Protocol,
                AuthMode = (int)s.AuthMode,
                NetworkLogging = (int)s.NetworkLogging
            };
        }

        public static bool TryGetAuth(NetworkRunner runner, out Auth auth)
        {
            auth = default;
            var a = runner.AuthenticationValues;
            if (a == null)
            {
                return false;
            }
            auth = new Auth { UserId = a.UserId, AuthGetParameters = a.AuthGetParameters, AuthType = (int)a.AuthType, AuthPostData = a.AuthPostData };
            return true;
        }

        // For game code that also references Realtime v4 and so can't name the v5 types itself.
        public static void SetCustomAuth(ref StartGameArgs args, string key, string value)
        {
            var authValues = new global::Photon.Realtime.AuthenticationValues { AuthType = global::Photon.Realtime.CustomAuthenticationType.Custom };
            authValues.AddAuthParameter(key, value);
            args.AuthValues = authValues;
        }

        // No login check by Photon, the player only gets a user id.
        public static void SetUserId(ref StartGameArgs args, string userId)
        {
            args.AuthValues = new global::Photon.Realtime.AuthenticationValues(userId);
        }

        public static void SetMatchmakingMode(ref StartGameArgs args, int mode)
        {
            args.MatchmakingMode = (global::Photon.Realtime.MatchmakingMode)mode;
        }
    }
}
