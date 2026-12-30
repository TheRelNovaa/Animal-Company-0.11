using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class RandomizeLight : MonoBehaviour, ITileRandomizer
	{
		public Vector2 intensity = Vector2.one;

		public void Render()
		{
			Light light = GetComponent<Light>();
			if (light == null)
			{
				Debug.LogWarning("RandomizeLight: No light component found on " + gameObject.name);
				return;
			}
			light.intensity = UnityEngine.Random.Range(intensity.x, intensity.y);
		}
	}
}
