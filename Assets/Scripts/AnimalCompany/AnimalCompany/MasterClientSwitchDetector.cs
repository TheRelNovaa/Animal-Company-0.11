using Fusion;

namespace AnimalCompany
{
	public class MasterClientSwitchDetector : NetworkBehaviour, IStateAuthorityChanged
	{
		private static MasterClientSwitchDetector _instance;

		public static PlayerRef CurrentMasterClient => default;

		public override void Spawned()
		{
			base.Spawned();
			_instance = this;
		}

		public void StateAuthorityChanged()
		{
			if (Object != null && Object.IsValid)
			{
				NetworkManager.onMasterClientSwitched?.Invoke(Object.StateAuthority);
			}
		}

	}
}
