using SpatialSys.ObservableState;

namespace AnimalCompany
{
	public sealed class UserState : StateObject
	{
		public StatePrimitive<string> platformUserID { get; private set; }

		public StatePrimitive<string> userID { get; private set; }

		public StatePrimitive<string> username { get; private set; }

		public StatePrimitive<string> displayName { get; private set; }

		public StatePrimitive<string> profilePictureURL { get; private set; }

		public UserAvatarState avatar { get; private set; }

		public UserAvatarState draftAvatar { get; private set; }

		public UserWalletState wallet { get; private set; }

		public UserInventoryState inventory { get; private set; }

		public StatePrimitive<bool> canClaimDailyReward { get; private set; }

		public StatePrimitive<bool> isDeveloper { get; private set; }
	}
}
