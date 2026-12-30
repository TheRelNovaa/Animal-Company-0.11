using UnityEngine;

namespace AnimalCompany
{
	public class PlayerAudioView : MonoBehaviour
	{
		[SerializeField]
		private AudioClip[] _audioClipsFootStep;

		[SerializeField]
		private AudioSource _audioSourceFootStepLeft;

		[SerializeField]
		private AudioSource _audioSourceFootStepRight;

		private static readonly Vector2 HAND_STEP_SOUND_MIN_MAX = new Vector2(0f, 0.7f);

		public int handStepClipCount => _audioClipsFootStep.Length;

		public void PlayHandstepSound(HandSide handSide, int clipIndex, float intensity01)
		{
			AudioSource audioSource = handSide == HandSide.Left ? _audioSourceFootStepLeft : _audioSourceFootStepRight;
			audioSource.clip = _audioClipsFootStep[UnityEngine.Random.Range(0, _audioClipsFootStep.Length)];
			audioSource.volume = Mathf.Lerp(HAND_STEP_SOUND_MIN_MAX.x, HAND_STEP_SOUND_MIN_MAX.y, intensity01);
			audioSource.Play();
		}
	}
}
