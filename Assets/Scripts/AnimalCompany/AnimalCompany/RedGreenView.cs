using UnityEngine;

namespace AnimalCompany
{
	public class RedGreenView : MobView
	{
		private static readonly int PROP_IS_GREEN = Shader.PropertyToID("_IsGreen");

		private static readonly int PROP_IS_EVIL = Shader.PropertyToID("_IsEvil");

		[SerializeField]
		[ColorUsage(false, true)]
		private Color _greenColor = new Color(0f, 1.5f, 0f, 1f);

		[ColorUsage(false, true)]
		[SerializeField]
		private Color _redColor = new Color(5f, 0f, 0f, 1f);

		[SerializeField]
		private Light _light;

		[SerializeField]
		private MeshRenderer _lightMeshRenderer;

		[Header("Audio_Monster")]
		[SerializeField]
		private AudioSource _audioSourceAnticipation;

		[SerializeField]
		private AudioSource _audioSourceBackToStand;

		[SerializeField]
		private AudioSource _audioSourceRunning;

		[SerializeField]
		private AudioSource _audioSourceWalking;

		[SerializeField]
		private AudioSource _audioSourceSaw;

		[Header("Audio_Lights")]
		[SerializeField]
		private AudioSource _audioSourceLightGreen;

		[SerializeField]
		private AudioSource _audioSourceLightGreenLoop;

		[SerializeField]
		private AudioSource _audioSourceLightRed;

		[Header("Saws")]
		[SerializeField]
		private Transform[] _sawTransforms;

		private bool _isSawRotating;

		private float[] _sawRotationSpeeds = new float[] { 4170f, 840f, 1330f, 3610f, 650f, 710f, 1270f, 3970f };

		public void PlayAnticipationSound()
		{
			if (_audioSourceAnticipation.isPlaying)
			{
				_audioSourceAnticipation.Stop();
			}
			_audioSourceAnticipation.Play();
		}

		public void PlayBackToStandSound()
		{
			if (_audioSourceBackToStand.isPlaying)
			{
				_audioSourceBackToStand.Stop();
			}
			_audioSourceBackToStand.Play();
		}

		public void PlayRunningSound(bool play)
		{
			bool isPlaying = _audioSourceRunning.isPlaying;
			if (play && !isPlaying)
			{
				_audioSourceRunning.Play();
			}
			else if (!play && isPlaying)
			{
				_audioSourceRunning.Stop();
			}
		}

		public void PlayWalkingSound(bool play)
		{
			bool isPlaying = _audioSourceWalking.isPlaying;
			if (play && !isPlaying)
			{
				_audioSourceWalking.Play();
			}
			else if (!play && isPlaying)
			{
				_audioSourceWalking.Stop();
			}
		}

		private void PlaySawSound(bool play)
		{
			bool isPlaying = _audioSourceSaw.isPlaying;
			if (play && !isPlaying)
			{
				_audioSourceSaw.Play();
			}
			else if (!play && isPlaying)
			{
				_audioSourceSaw.Stop();
			}
		}

		public void SetSawRotation(bool rotate)
		{
			_isSawRotating = rotate;
			PlaySawSound(rotate);
		}

		public void SetLightColor(bool isGreen)
		{
			_light.color = isGreen ? _greenColor : _redColor;
			_lightMeshRenderer.material.SetFloat(PROP_IS_GREEN, isGreen ? 1f : 0f);
			if (isGreen)
			{
				_audioSourceLightGreen.Play();
				_audioSourceLightGreenLoop.Play();
			}
			else
			{
				_audioSourceLightRed.Play();
				_audioSourceLightGreenLoop.Stop();
			}
		}

		public void SetLightEvil(bool isEvil)
		{
			_lightMeshRenderer.material.SetFloat(PROP_IS_EVIL, isEvil ? 1f : 0f);
		}

		protected override void Update()
		{
			if (!_isSawRotating)
			{
				return;
			}
			for (int i = 0; i < _sawTransforms.Length; i++)
			{
				_sawTransforms[i].Rotate(Vector3.up, _sawRotationSpeeds[i] * Time.deltaTime);
			}
		}
	}
}
