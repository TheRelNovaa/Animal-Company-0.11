using System.Linq;
using System.Globalization;
using Nakama.TinyJson;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Nakama;
using Oculus.Platform.Models;
using SpatialSys.ObservableState;
using UnityEngine;

namespace AnimalCompany.API
{
	public class AnimalCompanyAPI : MonoBehaviour, IClient
	{
		public enum UpdateType
		{
			None = 0,
			Force = 1,
			Optional = 2
		}

		private struct ClientBootstrapResponseInternal
		{
			public string updateType;

			public string photonAppID;

			public string photonVoiceAppID;

			public string softCurrencyResetTime;

			public string[] termsAcceptanceNeeded;

			public bool eligibleForDailyReward;
		}

		public struct ClientBootstrapResponse
		{
			public UpdateType updateType;

			public string photonAppID;

			public string photonVoiceAppID;

			public DateTime softCurrencyResetTime;

			public string[] termsAcceptanceNeeded;

			public bool eligibleForDailyReward;
		}

		public struct ApiUserInventoryAvatar
		{
			public string[] items;
		}

		public struct GetAvatarsResponse
		{
			public string[] userIDs;

			public ApiUserAvatar[] avatars;
		}

		private struct UpdateAvatarResponseInternal
		{
			public bool succeeded;

			public string errorCode;
		}

		public struct UpdateAvatarResponse
		{
			public enum ErrorCode
			{
				None = 0,
				Unknown = 1,
				UnexpectedClientError = 2,
				UnexpectedApiError = 3,
				ItemsMissing = 4
			}

			public bool succeeded;

			public ErrorCode errorCode;
		}

		private struct ClaimRewardResponseInternal
		{
			public bool succeeded;

			public string errorCode;
		}

		public struct ClaimRewardResponse
		{
			public enum ErrorCode
			{
				None = 0,
				Unknown = 1,
				UnexpectedClientError = 2,
				UnexpectedApiError = 3,
				RewardNotFound = 4,
				RewardNotClaimable = 5,
				RewardTooEarly = 6
			}

			public bool succeeded;

			public ErrorCode errorCode;
		}

		private struct PurchaseAvatarItemsRequest
		{
			public string[] itemIDs;
		}

		private struct PurchaseAvatarItemsResponseInternal
		{
			public bool succeeded;

			public string errorCode;

			public ApiUserWallet wallet;

			public string[] inventoryAvatarItems;
		}

		public struct PurchaseAvatarItemsResponse
		{
			public enum ErrorCode
			{
				None = 0,
				Unknown = 1,
				UnexpectedClientError = 2,
				AlreadyOwned = 3,
				InsufficientFunds = 4,
				ItemNotFound = 5,
				ItemNotPurchaseable = 6
			}

			public bool succeeded;

			public ErrorCode errorCode;

			public ApiUserWallet wallet;

			public string[] inventoryAvatarItems;
		}

		public struct ValidatePurchaseMetaQuestResponse
		{
			public bool valid;

			public string id;
		}

		// Our own backend (the backend folder next to this project). A headset can't reach 127.0.0.1 of the PC,
		// so builds use the PC's address on the home network. start_backend.bat prints the current one.
#if UNITY_EDITOR
		public const string API_ORIGIN_LOCAL = "http://127.0.0.1:7350";
#else
		public const string API_ORIGIN_LOCAL = "http://192.168.4.38:7350";
#endif

		public const string API_TOKEN_LOCAL = "local";

		public const string API_ORIGIN_PROD = "https://animalcompany.us-east1.nakamacloud.io:443";

		public const string API_TOKEN_PROD = "6URuTSlDKKfYbuDW";

		public const string API_ORIGIN_DEV = "http://135.181.246.229:7350";

		public const string API_TOKEN_DEV = "defaultkey";

		public const string ROOT_USER_ID = "00000000-0000-0000-0000-000000000000";

		private static AnimalCompanyAPI _instance;

		private static HttpRequestAdapter _httpRequestAdapter;

		private static IClient _client;

		private static CancellationTokenSource _refreshSessionTokenSource = new CancellationTokenSource();

		public static AnimalCompanyAPI instance => _instance;

		public static ISession session { get; private set; }

		public static ISocket socket { get; private set; }

		public bool AutoRefreshSession => _client.AutoRefreshSession;

		public RetryConfiguration GlobalRetryConfiguration
		{
			get
			{
				return _client.GlobalRetryConfiguration;
			}
			set
			{
				_client.GlobalRetryConfiguration = value;
			}
		}

		public string Host => _client.Host;

		public int Port => _client.Port;

		public string Scheme => _client.Scheme;

		public string ServerKey => _client.ServerKey;

		public int Timeout
		{
			get
			{
				return _client.Timeout;
			}
			set
			{
				_client.Timeout = value;
			}
		}

		public Nakama.ILogger Logger
		{
			get
			{
				return _client.Logger;
			}
			set
			{
				_client.Logger = value;
			}
		}

		public event Action<ISession> ReceivedSessionUpdated
		{
						add
			{
				_client.ReceivedSessionUpdated += value;
			}
			remove
			{
				_client.ReceivedSessionUpdated -= value;
			}
		}

		private void Awake()
		{
			if (_instance != null)
			{
				Destroy(gameObject);
				return;
			}
			_instance = this;
			_httpRequestAdapter = HttpRequestAdapter.WithGzip();
			_client = new Client(new Uri(App.state.apiOrigin), App.state.apiToken, _httpRequestAdapter, true);
			_client.Timeout = 30;
			_client.Logger = new NakamaLogger(LogChannel.API);
			Client.DefaultExpiredTimeSpan = TimeSpan.FromMinutes(1.0);
			_client.ReceivedSessionUpdated += HandleSessionUpdated;
			socket = _client.NewSocket(false);
			App.RegisterObserver(HandleClientAgentHeaderChanged, App.state.clientUserAgent);
		}

		private void OnDestroy()
		{
			if (_instance != this)
			{
				return;
			}
			_instance = null;
			_client.ReceivedSessionUpdated -= HandleSessionUpdated;
			_refreshSessionTokenSource?.Cancel();
			App.DeregisterObserver(HandleClientAgentHeaderChanged);
		}

		private void HandleClientAgentHeaderChanged(StateChangedEventArgs args)
		{
			_httpRequestAdapter.ClientAgentHeader = App.state.clientUserAgent;
		}

		private void HandleSessionUpdated(ISession session)
		{
			SetSession(session);
		}

		public static void SetSession(ISession session)
		{
			AnimalCompanyAPI.session = session;
			long expiresIn = session.ExpireTime - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			long refreshExpiresIn = session.RefreshExpireTime - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			if (expiresIn < 0 || refreshExpiresIn < 0)
			{
				expiresIn = 3600;
				refreshExpiresIn = 86400;
			}
			if (Log.IsEnabled(LogLevel.Debug, LogChannel.API))
			{
				Log.Debug(LogChannel.API, string.Format("Session updated: {0}, expires in {1}s, refresh token expires in {2}s", session.UserId, expiresIn, refreshExpiresIn));
			}
			_refreshSessionTokenSource?.Cancel();
			_refreshSessionTokenSource = new CancellationTokenSource();
			RefreshAPISession((int)(expiresIn * 0.95), _refreshSessionTokenSource.Token);
		}

		private static async void RefreshAPISession(int delay, CancellationToken token)
		{
			try
			{
				await Task.Delay(Math.Max(100, delay * 1000), token);
				await _client.SessionRefreshAsync(session, null, null, token);
			}
			catch (Exception exception)
			{
				if (!(exception is TaskCanceledException))
				{
					Log.Error(LogChannel.API, "Failed to manually refresh API session", exception);
				}
			}
		}

		public Task<ClientBootstrapResponse> BootstrapAsync(ISession session, ApiBootstrapRequest bootstrapRequest, CancellationToken canceller = default(CancellationToken))
		{
			return _client.RpcAsync(session, "clientBootstrap", bootstrapRequest.ToJson(), null, canceller).ContinueWith(task =>
			{
				if (task.IsFaulted)
				{
					throw task.Exception;
				}
				try
				{
					ClientBootstrapResponseInternal response = task.Result.Payload.FromJson<ClientBootstrapResponseInternal>();
					DateTime softCurrencyResetTime = new DateTime(2024, 10, 3, 15, 0, 0, DateTimeKind.Utc);
					if (!DateTime.TryParseExact(response.softCurrencyResetTime, "yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out softCurrencyResetTime))
					{
						Log.Error(LogChannel.API, "BootstrapAsync: Failed to parse softCurrencyResetTime", new Dictionary<string, object> { { "str", response.softCurrencyResetTime } });
					}
					return new ClientBootstrapResponse
					{
						updateType = Enum.Parse<UpdateType>(response.updateType),
						photonAppID = response.photonAppID,
						photonVoiceAppID = response.photonVoiceAppID,
						softCurrencyResetTime = softCurrencyResetTime,
						termsAcceptanceNeeded = response.termsAcceptanceNeeded,
						eligibleForDailyReward = response.eligibleForDailyReward
					};
				}
				catch (Exception exception)
				{
					throw new Exception("Failed to parse clientBootstrap response", exception);
				}
			});
		}

		public async Task<ApiUserInventory> GetInventoryAsync(ISession session, CancellationToken canceller = default(CancellationToken))
		{
			IApiStorageObjects result = await _client.ReadStorageObjectsAsync(session, new IApiReadStorageObjectId[]
			{
				new StorageObjectId { Collection = "user_inventory", Key = "avatar", UserId = session.UserId }
			});
			try
			{
				foreach (IApiStorageObject storageObject in result.Objects)
				{
					return new ApiUserInventory { avatarItems = storageObject.Value.FromJson<ApiUserInventoryAvatar>().items };
				}
			}
			catch (Exception exception)
			{
				Log.Error(LogChannel.API, "GetInventoryAsync: Failed to parse ApiUserInventory", exception);
				throw exception;
			}
			Log.Error(LogChannel.API, "GetInventoryAsync: Failed to find inventory for user");
			return default;
		}

		public async Task<GetAvatarsResponse> GetAvatarsAsync(ISession session, string[] userIDs, CancellationToken canceller = default(CancellationToken))
		{
			IApiReadStorageObjectId[] ids = new IApiReadStorageObjectId[userIDs.Length];
			for (int i = 0; i < userIDs.Length; i++)
			{
				ids[i] = new StorageObjectId { Collection = "user_avatar", Key = "0", UserId = userIDs[i] };
			}
			IApiStorageObjects result = await _client.ReadStorageObjectsAsync(session, ids);
			List<string> resultUserIDs = new List<string>();
			List<ApiUserAvatar> avatars = new List<ApiUserAvatar>();
			try
			{
				foreach (IApiStorageObject storageObject in result.Objects)
				{
					resultUserIDs.Add(storageObject.UserId);
					avatars.Add(storageObject.Value.FromJson<ApiUserAvatar>());
				}
			}
			catch (Exception exception)
			{
				Log.Error(LogChannel.API, "GetAvatarsAsync: Failed to parse ApiUserAvatar", exception);
			}
			return new GetAvatarsResponse { userIDs = resultUserIDs.ToArray(), avatars = avatars.ToArray() };
		}

		public Task<UpdateAvatarResponse> UpdateAvatarAsync(ISession session, ApiUserAvatar avatar, CancellationToken canceller = default(CancellationToken))
		{
			return _client.RpcAsync(session, "avatar.update", avatar.ToJson(), null, canceller).ContinueWith(task =>
			{
				if (task.IsFaulted)
				{
					Log.Error(LogChannel.API, "UpdateAvatarAsync: Failed to update avatar", task.Exception);
					return new UpdateAvatarResponse { errorCode = UpdateAvatarResponse.ErrorCode.UnexpectedApiError };
				}
				try
				{
					UpdateAvatarResponseInternal response = task.Result.Payload.FromJson<UpdateAvatarResponseInternal>();
					return new UpdateAvatarResponse
					{
						succeeded = response.succeeded,
						errorCode = Enum.TryParse(response.errorCode, out UpdateAvatarResponse.ErrorCode errorCode) ? errorCode : UpdateAvatarResponse.ErrorCode.Unknown
					};
				}
				catch (Exception exception)
				{
					Log.Error(LogChannel.API, "UpdateAvatarAsync: Failed to parse response", exception);
					return new UpdateAvatarResponse { errorCode = UpdateAvatarResponse.ErrorCode.UnexpectedClientError };
				}
			});
		}

		public Task<IApiRpc> UpdateWalletSoftCurrencyAsync(ISession session, int amount, CancellationToken canceller = default(CancellationToken))
		{
			return _client.RpcAsync(session, "updateWalletSoftCurrency", new Dictionary<string, int> { { "amount", amount } }.ToJson(), null, canceller);
		}

		public Task<ClaimRewardResponse> ClaimRewardAsync(ISession session, string rewardID, CancellationToken canceller = default(CancellationToken))
		{
			return _client.RpcAsync(session, "reward.claim", new Dictionary<string, string> { { "rewardID", rewardID } }.ToJson(), null, canceller).ContinueWith(task =>
			{
				if (task.IsFaulted)
				{
					Log.Error(LogChannel.API, "ClaimRewardAsync: Failed to claim reward", task.Exception);
					return new ClaimRewardResponse { errorCode = ClaimRewardResponse.ErrorCode.UnexpectedApiError };
				}
				try
				{
					ClaimRewardResponseInternal response = task.Result.Payload.FromJson<ClaimRewardResponseInternal>();
					return new ClaimRewardResponse
					{
						succeeded = response.succeeded,
						errorCode = Enum.TryParse(response.errorCode, out ClaimRewardResponse.ErrorCode errorCode) ? errorCode : ClaimRewardResponse.ErrorCode.Unknown
					};
				}
				catch (Exception exception)
				{
					Log.Error(LogChannel.API, "ClaimRewardAsync: Failed to parse response", exception);
					return new ClaimRewardResponse { errorCode = ClaimRewardResponse.ErrorCode.UnexpectedClientError };
				}
			});
		}

		public async Task<ApiProduct[]> GetProductsAsync(ISession session, CancellationToken canceller = default(CancellationToken))
		{
			IApiStorageObjectList result = await _client.ListStorageObjectsAsync(session, "econ_products", 50);
			List<ApiProduct> products = new List<ApiProduct>();
			try
			{
				foreach (IApiStorageObject storageObject in result.Objects)
				{
					products.Add(storageObject.Value.FromJson<ApiProduct>());
				}
			}
			catch (Exception exception)
			{
				Log.Error(LogChannel.API, "GetProductsAsync: Failed to parse ApiProduct", exception);
			}
			return products.ToArray();
		}

		public async Task<ApiAvatarItem[]> GetAvatarItemsAsync(ISession session, CancellationToken canceller = default(CancellationToken))
		{
			List<ApiAvatarItem> items = new List<ApiAvatarItem>();
			IApiStorageObjectList result = await _client.ListStorageObjectsAsync(session, "econ_avatar_items", 50);
			try
			{
				foreach (IApiStorageObject storageObject in result.Objects)
				{
					items.Add(storageObject.Value.FromJson<ApiAvatarItem>());
				}
			}
			catch (Exception exception)
			{
				Log.Error(LogChannel.API, "GetAvatarItemsAsync: Failed to parse ApiAvatarItem", exception);
			}
			return items.ToArray();
		}

		public async Task<IEnumerable<ApiAvatarItem>> GetAvatarItemsAsync(ISession session, string[] itemIDs, CancellationToken canceller = default(CancellationToken))
		{
			IApiReadStorageObjectId[] ids = new IApiReadStorageObjectId[itemIDs.Length];
			for (int i = 0; i < itemIDs.Length; i++)
			{
				ids[i] = new StorageObjectId { Collection = "avatar_items", Key = itemIDs[i], UserId = ROOT_USER_ID };
			}
			IApiStorageObjects result = await _client.ReadStorageObjectsAsync(session, ids);
			List<ApiAvatarItem> items = new List<ApiAvatarItem>();
			try
			{
				foreach (IApiStorageObject storageObject in result.Objects)
				{
					items.Add(storageObject.Value.FromJson<ApiAvatarItem>());
				}
			}
			catch (Exception exception)
			{
				Log.Error(LogChannel.API, "GetAvatarItemsAsync: Failed to parse ApiAvatarItem", exception);
			}
			return items;
		}

		public async Task<PurchaseAvatarItemsResponse> PurchaseAvatarItemsAsync(ISession session, string[] itemIDs, CancellationToken canceller = default(CancellationToken))
		{
			return await _client.RpcAsync(session, "purchase.avatarItems", new PurchaseAvatarItemsRequest { itemIDs = itemIDs }.ToJson(), null, canceller).ContinueWith(task =>
			{
				if (task.IsFaulted)
				{
					Log.Error(LogChannel.API, "PurchaseAvatarItemsAsync: Failed to purchase avatar items", task.Exception);
					return new PurchaseAvatarItemsResponse { errorCode = PurchaseAvatarItemsResponse.ErrorCode.Unknown };
				}
				try
				{
					PurchaseAvatarItemsResponseInternal response = task.Result.Payload.FromJson<PurchaseAvatarItemsResponseInternal>();
					return new PurchaseAvatarItemsResponse
					{
						succeeded = response.succeeded,
						errorCode = Enum.TryParse(response.errorCode, out PurchaseAvatarItemsResponse.ErrorCode errorCode) ? errorCode : PurchaseAvatarItemsResponse.ErrorCode.Unknown,
						wallet = response.wallet,
						inventoryAvatarItems = response.inventoryAvatarItems
					};
				}
				catch (Exception exception)
				{
					Log.Error(LogChannel.API, "PurchaseAvatarItemsAsync: Failed to parse response", exception);
					return new PurchaseAvatarItemsResponse { errorCode = PurchaseAvatarItemsResponse.ErrorCode.UnexpectedClientError };
				}
			});
		}

		public Task<ValidatePurchaseMetaQuestResponse> ValidatePurchaseMetaQuestAsync(ISession session, string metaQuestUserID, Purchase purchase, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			Dictionary<string, object> payload = new Dictionary<string, object>
			{
				{ "id", purchase.ID },
				{ "user_id", metaQuestUserID },
				{ "product_id", purchase.Sku },
				{ "grant_time", ((DateTimeOffset)purchase.GrantTime).ToUnixTimeSeconds() },
				{ "expiry", ((DateTimeOffset)purchase.ExpirationTime).ToUnixTimeSeconds() }
			};
			return _client.RpcAsync(session, "purchase.validateMetaQuest", payload.ToJson(), null, canceller).ContinueWith(task =>
			{
				if (task.IsFaulted)
				{
					Log.Error(LogChannel.API, "ValidatePurchaseMetaQuestAsync: Failed to validate purchase", task.Exception);
					return default(ValidatePurchaseMetaQuestResponse);
				}
				try
				{
					return task.Result.Payload.FromJson<ValidatePurchaseMetaQuestResponse>();
				}
				catch (Exception exception)
				{
					Log.Error(LogChannel.API, "ValidatePurchaseMetaQuestAsync: Failed to parse response", exception);
					return default(ValidatePurchaseMetaQuestResponse);
				}
			});
		}

		public Task AddFriendsAsync(ISession session, IEnumerable<string> ids, IEnumerable<string> usernames = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.AddFriendsAsync(session, ids, usernames, retryConfiguration, canceller);
		}

		public Task AddGroupUsersAsync(ISession session, string groupId, IEnumerable<string> ids, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.AddGroupUsersAsync(session, groupId, ids, retryConfiguration, canceller);
		}

		public Task<ISession> AuthenticateAppleAsync(string token, string username = null, bool create = true, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.AuthenticateAppleAsync(token, username, create, vars, retryConfiguration, canceller);
		}

		public Task<ISession> AuthenticateCustomAsync(string id, string username = null, bool create = true, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.AuthenticateCustomAsync(id, username, create, vars, retryConfiguration, canceller);
		}

		public Task<ISession> AuthenticateDeviceAsync(string id, string username = null, bool create = true, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.AuthenticateDeviceAsync(id, username, create, vars, retryConfiguration, canceller);
		}

		public Task<ISession> AuthenticateEmailAsync(string email, string password, string username = null, bool create = true, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.AuthenticateEmailAsync(email, password, username, create, vars, retryConfiguration, canceller);
		}

		public Task<ISession> AuthenticateFacebookAsync(string token, string username = null, bool create = true, bool import = true, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.AuthenticateFacebookAsync(token, username, create, import, vars, retryConfiguration, canceller);
		}

		public Task<ISession> AuthenticateGameCenterAsync(string bundleId, string playerId, string publicKeyUrl, string salt, string signature, string timestamp, string username = null, bool create = true, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.AuthenticateGameCenterAsync(bundleId, playerId, publicKeyUrl, salt, signature, timestamp, username, create, vars, retryConfiguration, canceller);
		}

		public Task<ISession> AuthenticateGoogleAsync(string token, string username = null, bool create = true, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.AuthenticateGoogleAsync(token, username, create, vars, retryConfiguration, canceller);
		}

		public Task<ISession> AuthenticateSteamAsync(string token, string username = null, bool create = true, bool import = true, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.AuthenticateSteamAsync(token, username, create, import, vars, retryConfiguration, canceller);
		}

		public Task BanGroupUsersAsync(ISession session, string groupId, IEnumerable<string> ids, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.BanGroupUsersAsync(session, groupId, ids, retryConfiguration, canceller);
		}

		public Task BlockFriendsAsync(ISession session, IEnumerable<string> ids, IEnumerable<string> usernames = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.BlockFriendsAsync(session, ids, usernames, retryConfiguration, canceller);
		}

		public Task<IApiGroup> CreateGroupAsync(ISession session, string name, string description = "", string avatarUrl = null, string langTag = null, bool open = true, int maxCount = 100, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.CreateGroupAsync(session, name, description, avatarUrl, langTag, open, maxCount, retryConfiguration, canceller);
		}

		public Task DeleteAccountAsync(ISession session, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.DeleteAccountAsync(session, retryConfiguration, canceller);
		}

		public Task DeleteFriendsAsync(ISession session, IEnumerable<string> ids, IEnumerable<string> usernames = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.DeleteFriendsAsync(session, ids, usernames, retryConfiguration, canceller);
		}

		public Task DeleteGroupAsync(ISession session, string groupId, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.DeleteGroupAsync(session, groupId, retryConfiguration, canceller);
		}

		public Task DeleteLeaderboardRecordAsync(ISession session, string leaderboardId, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.DeleteLeaderboardRecordAsync(session, leaderboardId, retryConfiguration, canceller);
		}

		public Task DeleteNotificationsAsync(ISession session, IEnumerable<string> ids, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.DeleteNotificationsAsync(session, ids, retryConfiguration, canceller);
		}

		public Task DeleteStorageObjectsAsync(ISession session, StorageObjectId[] ids, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.DeleteStorageObjectsAsync(session, ids, retryConfiguration, canceller);
		}

		public Task DeleteTournamentRecordAsync(ISession session, string tournamentId, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.DeleteTournamentRecordAsync(session, tournamentId, retryConfiguration, canceller);
		}

		public Task DemoteGroupUsersAsync(ISession session, string groupId, IEnumerable<string> userIds, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.DemoteGroupUsersAsync(session, groupId, userIds, retryConfiguration, canceller);
		}

		public Task EventAsync(ISession session, string name, Dictionary<string, string> properties, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.EventAsync(session, name, properties, retryConfiguration, canceller);
		}

		public Task<IApiAccount> GetAccountAsync(ISession session, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.GetAccountAsync(session, retryConfiguration, canceller);
		}

		public Task<IApiValidatedSubscription> GetSubscriptionAsync(ISession session, string productId, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.GetSubscriptionAsync(session, productId, retryConfiguration, canceller);
		}

		public Task<IApiUsers> GetUsersAsync(ISession session, IEnumerable<string> ids, IEnumerable<string> usernames = null, IEnumerable<string> facebookIds = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.GetUsersAsync(session, ids, usernames, facebookIds, retryConfiguration, canceller);
		}

		public Task ImportFacebookFriendsAsync(ISession session, string token, bool? reset = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ImportFacebookFriendsAsync(session, token, reset, retryConfiguration, canceller);
		}

		public Task ImportSteamFriendsAsync(ISession session, string token, bool? reset = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ImportSteamFriendsAsync(session, token, reset, retryConfiguration, canceller);
		}

		public Task JoinGroupAsync(ISession session, string groupId, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.JoinGroupAsync(session, groupId, retryConfiguration, canceller);
		}

		public Task JoinTournamentAsync(ISession session, string tournamentId, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.JoinTournamentAsync(session, tournamentId, retryConfiguration, canceller);
		}

		public Task KickGroupUsersAsync(ISession session, string groupId, IEnumerable<string> ids, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.KickGroupUsersAsync(session, groupId, ids, retryConfiguration, canceller);
		}

		public Task LeaveGroupAsync(ISession session, string groupId, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.LeaveGroupAsync(session, groupId, retryConfiguration, canceller);
		}

		public Task LinkAppleAsync(ISession session, string token, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.LinkAppleAsync(session, token, retryConfiguration, canceller);
		}

		public Task LinkCustomAsync(ISession session, string id, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.LinkCustomAsync(session, id, retryConfiguration, canceller);
		}

		public Task LinkDeviceAsync(ISession session, string id, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.LinkDeviceAsync(session, id, retryConfiguration, canceller);
		}

		public Task LinkEmailAsync(ISession session, string email, string password, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.LinkEmailAsync(session, email, password, retryConfiguration, canceller);
		}

		public Task LinkFacebookAsync(ISession session, string token, bool? import = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.LinkFacebookAsync(session, token, import, retryConfiguration, canceller);
		}

		public Task LinkGameCenterAsync(ISession session, string bundleId, string playerId, string publicKeyUrl, string salt, string signature, string timestamp, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.LinkGameCenterAsync(session, bundleId, playerId, publicKeyUrl, salt, signature, timestamp, retryConfiguration, canceller);
		}

		public Task LinkGoogleAsync(ISession session, string token, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.LinkGoogleAsync(session, token, retryConfiguration, canceller);
		}

		public Task LinkSteamAsync(ISession session, string token, bool import, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.LinkSteamAsync(session, token, import, retryConfiguration, canceller);
		}

		public Task<IApiChannelMessageList> ListChannelMessagesAsync(ISession session, IChannel channel, int limit = 1, bool forward = true, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListChannelMessagesAsync(session, channel, limit, forward, cursor, retryConfiguration, canceller);
		}

		public Task<IApiChannelMessageList> ListChannelMessagesAsync(ISession session, string channelId, int limit = 1, bool forward = true, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListChannelMessagesAsync(session, channelId, limit, forward, cursor, retryConfiguration, canceller);
		}

		public Task<IApiFriendList> ListFriendsAsync(ISession session, int? state = null, int limit = 1, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListFriendsAsync(session, state, limit, cursor, retryConfiguration, canceller);
		}

		public Task<IApiGroupUserList> ListGroupUsersAsync(ISession session, string groupId, int? state = null, int limit = 1, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListGroupUsersAsync(session, groupId, state, limit, cursor, retryConfiguration, canceller);
		}

		public Task<IApiGroupList> ListGroupsAsync(ISession session, string name = null, int limit = 1, string cursor = null, string langTag = null, int? members = null, bool? open = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListGroupsAsync(session, name, limit, cursor, langTag, members, open, retryConfiguration, canceller);
		}

		public Task<IApiLeaderboardRecordList> ListLeaderboardRecordsAsync(ISession session, string leaderboardId, IEnumerable<string> ownerIds = null, long? expiry = null, int limit = 1, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListLeaderboardRecordsAsync(session, leaderboardId, ownerIds, expiry, limit, cursor, retryConfiguration, canceller);
		}

		public Task<IApiLeaderboardRecordList> ListLeaderboardRecordsAroundOwnerAsync(ISession session, string leaderboardId, string ownerId, long? expiry = null, int limit = 1, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListLeaderboardRecordsAroundOwnerAsync(session, leaderboardId, ownerId, expiry, limit, cursor, retryConfiguration, canceller);
		}

		public Task<IApiMatchList> ListMatchesAsync(ISession session, int min, int max, int limit, bool authoritative, string label, string query, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListMatchesAsync(session, min, max, limit, authoritative, label, query, retryConfiguration, canceller);
		}

		public Task<IApiNotificationList> ListNotificationsAsync(ISession session, int limit = 1, string cacheableCursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListNotificationsAsync(session, limit, cacheableCursor, retryConfiguration, canceller);
		}

		[Obsolete("ListStorageObjects is obsolete, please use ListStorageObjectsAsync instead.", false)]
		public Task<IApiStorageObjectList> ListStorageObjects(ISession session, string collection, int limit = 1, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListStorageObjects(session, collection, limit, cursor, retryConfiguration, canceller);
		}

		public Task<IApiStorageObjectList> ListStorageObjectsAsync(ISession session, string collection, int limit = 1, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListStorageObjectsAsync(session, collection, limit, cursor, retryConfiguration, canceller);
		}

		public Task<IApiSubscriptionList> ListSubscriptionsAsync(ISession session, int limit, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListSubscriptionsAsync(session, limit, cursor, retryConfiguration, canceller);
		}

		public Task<IApiTournamentRecordList> ListTournamentRecordsAroundOwnerAsync(ISession session, string tournamentId, string ownerId, long? expiry = null, int limit = 1, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListTournamentRecordsAroundOwnerAsync(session, tournamentId, ownerId, expiry, limit, cursor, retryConfiguration, canceller);
		}

		public Task<IApiTournamentRecordList> ListTournamentRecordsAsync(ISession session, string tournamentId, IEnumerable<string> ownerIds = null, long? expiry = null, int limit = 1, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListTournamentRecordsAsync(session, tournamentId, ownerIds, expiry, limit, cursor, retryConfiguration, canceller);
		}

		public Task<IApiTournamentList> ListTournamentsAsync(ISession session, int categoryStart, int categoryEnd, int? startTime = null, int? endTime = null, int limit = 1, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListTournamentsAsync(session, categoryStart, categoryEnd, startTime, endTime, limit, cursor, retryConfiguration, canceller);
		}

		public Task<IApiUserGroupList> ListUserGroupsAsync(ISession session, int? state = null, int limit = 1, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListUserGroupsAsync(session, state, limit, cursor, retryConfiguration, canceller);
		}

		public Task<IApiUserGroupList> ListUserGroupsAsync(ISession session, string userId, int? state = null, int limit = 1, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListUserGroupsAsync(session, userId, state, limit, cursor, retryConfiguration, canceller);
		}

		public Task<IApiStorageObjectList> ListUsersStorageObjectsAsync(ISession session, string collection, string userId, int limit = 1, string cursor = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ListUsersStorageObjectsAsync(session, collection, userId, limit, cursor, retryConfiguration, canceller);
		}

		public Task PromoteGroupUsersAsync(ISession session, string groupId, IEnumerable<string> ids, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.PromoteGroupUsersAsync(session, groupId, ids, retryConfiguration, canceller);
		}

		public Task<IApiStorageObjects> ReadStorageObjectsAsync(ISession session, IApiReadStorageObjectId[] ids, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ReadStorageObjectsAsync(session, ids, retryConfiguration, canceller);
		}

		public Task<IApiRpc> RpcAsync(ISession session, string id, string payload, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.RpcAsync(session, id, payload, retryConfiguration, canceller);
		}

		public Task<IApiRpc> RpcAsync(ISession session, string id, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.RpcAsync(session, id, retryConfiguration, canceller);
		}

		public Task<IApiRpc> RpcAsync(string httpKey, string id, string payload, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.RpcAsync(httpKey, id, payload, retryConfiguration, canceller);
		}

		public Task<IApiRpc> RpcAsync(string httpKey, string id, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.RpcAsync(httpKey, id, retryConfiguration, canceller);
		}

		public Task SessionLogoutAsync(ISession session, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.SessionLogoutAsync(session, retryConfiguration, canceller);
		}

		public Task SessionLogoutAsync(string authToken, string refreshToken, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.SessionLogoutAsync(authToken, refreshToken, retryConfiguration, canceller);
		}

		public Task<ISession> SessionRefreshAsync(ISession session, Dictionary<string, string> vars = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.SessionRefreshAsync(session, vars, retryConfiguration, canceller);
		}

		public Task UnlinkAppleAsync(ISession session, string token, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.UnlinkAppleAsync(session, token, retryConfiguration, canceller);
		}

		public Task UnlinkCustomAsync(ISession session, string id, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.UnlinkCustomAsync(session, id, retryConfiguration, canceller);
		}

		public Task UnlinkDeviceAsync(ISession session, string id, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.UnlinkDeviceAsync(session, id, retryConfiguration, canceller);
		}

		public Task UnlinkEmailAsync(ISession session, string email, string password, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.UnlinkEmailAsync(session, email, password, retryConfiguration, canceller);
		}

		public Task UnlinkFacebookAsync(ISession session, string token, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.UnlinkFacebookAsync(session, token, retryConfiguration, canceller);
		}

		public Task UnlinkGameCenterAsync(ISession session, string bundleId, string playerId, string publicKeyUrl, string salt, string signature, string timestamp, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.UnlinkGameCenterAsync(session, bundleId, playerId, publicKeyUrl, salt, signature, timestamp, retryConfiguration, canceller);
		}

		public Task UnlinkGoogleAsync(ISession session, string token, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.UnlinkGoogleAsync(session, token, retryConfiguration, canceller);
		}

		public Task UnlinkSteamAsync(ISession session, string token, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.UnlinkSteamAsync(session, token, retryConfiguration, canceller);
		}

		public Task UpdateAccountAsync(ISession session, string username, string displayName = null, string avatarUrl = null, string langTag = null, string location = null, string timezone = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.UpdateAccountAsync(session, username, displayName, avatarUrl, langTag, location, timezone, retryConfiguration, canceller);
		}

		public Task UpdateGroupAsync(ISession session, string groupId, string name, bool open, string description = null, string avatarUrl = null, string langTag = null, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.UpdateGroupAsync(session, groupId, name, open, description, avatarUrl, langTag, retryConfiguration, canceller);
		}

		public Task<IApiValidatePurchaseResponse> ValidatePurchaseAppleAsync(ISession session, string receipt, bool persist = true, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ValidatePurchaseAppleAsync(session, receipt, persist, retryConfiguration, canceller);
		}

		public Task<IApiValidatePurchaseResponse> ValidatePurchaseFacebookInstantAsync(ISession session, string signedRequest, bool persist = true, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ValidatePurchaseFacebookInstantAsync(session, signedRequest, persist, retryConfiguration, canceller);
		}

		public Task<IApiValidatePurchaseResponse> ValidatePurchaseGoogleAsync(ISession session, string receipt, bool persist = true, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ValidatePurchaseGoogleAsync(session, receipt, persist, retryConfiguration, canceller);
		}

		public Task<IApiValidatePurchaseResponse> ValidatePurchaseHuaweiAsync(ISession session, string receipt, string signature, bool persist = true, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ValidatePurchaseHuaweiAsync(session, receipt, signature, persist, retryConfiguration, canceller);
		}

		public Task<IApiValidateSubscriptionResponse> ValidateSubscriptionAppleAsync(ISession session, string receipt, bool persist = true, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ValidateSubscriptionAppleAsync(session, receipt, persist, retryConfiguration, canceller);
		}

		public Task<IApiValidateSubscriptionResponse> ValidateSubscriptionGoogleAsync(ISession session, string receipt, bool persist = true, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.ValidateSubscriptionGoogleAsync(session, receipt, persist, retryConfiguration, canceller);
		}

		public Task<IApiLeaderboardRecord> WriteLeaderboardRecordAsync(ISession session, string leaderboardId, long score, long subScore = 0L, string metadata = null, ApiOperator apiOperator = ApiOperator.NO_OVERRIDE, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.WriteLeaderboardRecordAsync(session, leaderboardId, score, subScore, metadata, apiOperator, retryConfiguration, canceller);
		}

		public Task<IApiStorageObjectAcks> WriteStorageObjectsAsync(ISession session, IApiWriteStorageObject[] objects, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.WriteStorageObjectsAsync(session, objects, retryConfiguration, canceller);
		}

		public Task<IApiLeaderboardRecord> WriteTournamentRecordAsync(ISession session, string tournamentId, long score, long subScore = 0L, string metadata = null, ApiOperator apiOperator = ApiOperator.NO_OVERRIDE, RetryConfiguration retryConfiguration = null, CancellationToken canceller = default(CancellationToken))
		{
			return _client.WriteTournamentRecordAsync(session, tournamentId, score, subScore, metadata, apiOperator, retryConfiguration, canceller);
		}
	}
}
