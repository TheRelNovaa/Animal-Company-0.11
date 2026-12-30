using UnityEngine;

namespace AnimalCompany
{
	public class ChickenView : MobView
	{
		[SerializeField]
		private AudioSource _audioSourceRunning;

		[SerializeField]
		private MeshRenderer _rendererTeeth;

		public void PlayRunningSound(bool play, float volume = 1f)
		{
			if (play)
			{
				if (!_audioSourceRunning.isPlaying)
				{
					_audioSourceRunning.Play();
				}
			}
			else if (_audioSourceRunning.isPlaying)
			{
				_audioSourceRunning.Stop();
			}
			_audioSourceRunning.volume = volume;
		}

		public void SetTeethVisible(bool visible)
		{
			_rendererTeeth.enabled = visible;
		}

		protected override void Update()
		{
			base.Update();
			if (_isInitialized && _isHeadLookAt && controller.targetPlayer != null)
			{
				_headLookAt.position = controller.targetPlayer.transform.position;
			}
		}
	}
}
