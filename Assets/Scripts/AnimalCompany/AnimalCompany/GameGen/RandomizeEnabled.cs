using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class RandomizeEnabled : MonoBehaviour, ITileRandomizer
	{
		[Range(0f, 1f)]
		[Tooltip("1 = 100%")]
		public float chance;

		public void Render()
		{
			gameObject.SetActive(UnityEngine.Random.value < chance);
		}
	}
}
