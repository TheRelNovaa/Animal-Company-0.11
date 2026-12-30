using UnityEngine;

namespace AnimalCompany
{
	public class PrototypeSlenderAnimationSounds : MonoBehaviour
	{
		public RandomSFX footstepSFX;

		public RandomSFX standupSFX;

		public RandomSFX sitdownSFX;

		public void Footstep()
		{
			SFXManager.PlaySFX(footstepSFX, transform.position, 1f);
		}

		public void Standup()
		{
			SFXManager.PlaySFX(standupSFX, transform.position, 1f);
		}

		public void Sitdown()
		{
			SFXManager.PlaySFX(sitdownSFX, transform.position, 1f);
		}
	}
}
