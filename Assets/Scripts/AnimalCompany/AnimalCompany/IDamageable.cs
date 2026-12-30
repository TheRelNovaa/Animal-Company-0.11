using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public interface IDamageable
	{
		void Hit(int damage, Vector3 position, RandomSFX hitSound, RandomSFX killSound, Vector3 force, string hitName, NetworkBehaviourId source);
	}
}
