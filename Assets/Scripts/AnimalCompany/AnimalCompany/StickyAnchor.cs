using System;
using Fusion;

namespace AnimalCompany
{
	public class StickyAnchor : NetworkBehaviour
	{
		public Action<StickyAnchor> onDespawned;

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			base.Despawned(runner, hasState);
			onDespawned?.Invoke(this);
		}

	}
}
