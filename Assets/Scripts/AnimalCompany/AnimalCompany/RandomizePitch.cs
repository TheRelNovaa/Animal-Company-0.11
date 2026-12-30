using AnimalCompany.GameGen;
using UnityEngine;

namespace AnimalCompany
{
	[RequireComponent(typeof(AudioSource))]
	public class RandomizePitch : MonoBehaviour, ITileRandomizer
	{
		public Vector2 pitch;

		public void Render()
		{
			AudioSource audioSource = GetComponent<AudioSource>();
			if (audioSource == null)
			{
				Debug.LogWarning("RandomizePitch: No audio source component found on " + gameObject.name);
				return;
			}
			audioSource.pitch = UnityEngine.Random.Range(pitch.x, pitch.y);
		}
	}
}
