using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany
{
	[CreateAssetMenu(fileName = "RandomSFX", menuName = "RandomSFX")]
	public class RandomSFX : ScriptableObject
	{
		public List<AudioClip> audioClips = new List<AudioClip>();

		public float volume = 1f;

		public Vector2 pitchRange = new Vector2(0.95f, 1.05f);

		public AudioRolloffMode rolloffMode;

		public float falloffDistance = 30f;

		public AudioClip GetRandomClip()
		{
			if (audioClips.Count == 0)
			{
				return null;
			}
			return audioClips[UnityEngine.Random.Range(0, audioClips.Count)];
		}

		public void Play(Vector3 position, float volume, SFXPlayMode playMode = SFXPlayMode.LocalAndRemote)
		{
			switch (playMode)
			{
				case SFXPlayMode.LocalOnly:
					SFXManager.PlaySFX(this, position, volume);
					break;
				case SFXPlayMode.LocalAndRemote:
					SFXManager.PlaySFXAsRPC(this, position, volume);
					break;
			}
		}
	}
}
