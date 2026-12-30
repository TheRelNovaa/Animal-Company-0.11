using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class AutoDestroyItem : NetworkBehaviour
	{
		[SerializeField]
		private float _timeToDestroy;

		[Networked]
		private TickTimer life { get; set; }

		public override void Spawned()
		{
			base.Spawned();
			if (HasStateAuthority)
			{
				life = TickTimer.CreateFromSeconds(Runner, _timeToDestroy);
			}
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (HasStateAuthority && life.Expired(Runner))
			{
				Runner.Despawn(Object);
			}
		}

	}
}
