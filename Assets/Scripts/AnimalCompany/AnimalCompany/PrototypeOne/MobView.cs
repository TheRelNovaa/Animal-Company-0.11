using UnityEngine;

namespace AnimalCompany.PrototypeOne
{
	public class MobView : MonoBehaviour
	{
		private static readonly int ANIM_BOOL_ISWALK = Animator.StringToHash("isWalk");

		private static readonly int ANIM_FLOAT_SPEED = Animator.StringToHash("speed");

		[SerializeField]
		private Animator _animator;

		[SerializeField]
		private AudioSource _audioSourceNotice;

		[SerializeField]
		private AudioSource _audioSourceWalk;

		[SerializeField]
		private AudioClip _audioNotice;

		[SerializeField]
		private AudioClip _audioWalk;

		[SerializeField]
		private AudioClip _audioRun;

		public bool isWalking => _animator.GetBool(ANIM_BOOL_ISWALK);

		public void SetWalk(bool isWalking)
		{
			_animator.SetBool(ANIM_BOOL_ISWALK, isWalking);
		}

		public void SetWalkSpeed(float speed)
		{
			_animator.SetFloat(ANIM_FLOAT_SPEED, speed);
		}

		public void PlaySoundNotice()
		{
			if (!_audioSourceNotice.isPlaying)
			{
				_audioSourceNotice.PlayOneShot(_audioNotice);
			}
		}

		public void PlaySoundWalk()
		{
			PlaySound(_audioWalk);
		}

		public void PlaySoundRun()
		{
			PlaySound(_audioRun);
		}

		public void PlaySound(AudioClip clip)
		{
			if (_audioSourceWalk.clip != clip && _audioSourceWalk.isPlaying)
			{
				_audioSourceWalk.Stop();
			}
			if (!_audioSourceWalk.isPlaying)
			{
				_audioSourceWalk.PlayOneShot(clip);
			}
		}

		public bool IsSoundRunPlaying()
		{
			return (bool)_audioSourceWalk.clip == _audioSourceWalk.isPlaying;
		}

		public void StopSoundWalk()
		{
			_audioSourceWalk.Stop();
		}
	}
}
