using UnityEngine;

namespace AnimalCompany
{
	public class AnglerView : MobView
	{
		private static readonly int PROP_EMISSION_COLOR = Shader.PropertyToID("_EmissionColor");

		[SerializeField]
		[ColorUsage(false, true)]
		private Color GLOW_ON_COLOR = new Color(3.2f, 9.6f, 16f, 1f);

		[SerializeField]
		[ColorUsage(false, true)]
		private Color GLOW_OFF_COLOR = new Color(1.6f, 4.8f, 8f, 1f);

		[Header("Render")]
		[SerializeField]
		private Light _escaLight;

		[SerializeField]
		private Renderer _renderer;

		[SerializeField]
		private DynamicBoneControl _dynamicBoneControl;

		[Header("Sound")]
		[SerializeField]
		private AudioSource _audioSourceFoundLight;

		[SerializeField]
		private AudioSource _audioSourceAnticipation;

		[SerializeField]
		private AudioSource _audioSourceRunning;

		[Header("Animation")]
		[SerializeField]
		private Transform _boneRoot;

		[SerializeField]
		private float _rootAnimSpeed = 1.5f;

		[SerializeField]
		private Vector2 _rootAnimRange = new Vector2(0.2f, 0.2f);

		[SerializeField]
		private float _rootAnimYOffset = 0.75f;

		private Vector3 _boneRootInitialPositionLS;

		[SerializeField]
		[Space(5f)]
		private Vector2 _rootAnimRotRange = new Vector2(7f, 5f);

		[SerializeField]
		private Vector2 _rootAnimRotSpeedOffset = new Vector2(0.3f, 0.4f);

		[SerializeField]
		private float _rootAnimRotOffset = 12f;

		private Vector3 _boneRootInitialRotation;

		public override void SetAnticipation()
		{
			base.SetAnticipation();
			_audioSourceAnticipation.Play();
		}

		public void PlayFoundLightSound()
		{
			_audioSourceFoundLight.Play();
		}

		public void PlayRunningSound(bool play, float volume = 1f)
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
			_audioSourceRunning.volume = volume;
		}

		public void SetGlow(bool glow, bool forceZero = false)
		{
			_renderer.material.SetColor(PROP_EMISSION_COLOR, glow ? GLOW_ON_COLOR : GLOW_OFF_COLOR);
			_escaLight.enabled = glow;
			if (glow && forceZero)
			{
				_escaLight.intensity = 0f;
			}
		}

		public void SetAnimSpeed(bool isRunning)
		{
			_rootAnimSpeed = isRunning ? 3.5f : 1.5f;
		}

		protected override void Awake()
		{
			base.Awake();
			_boneRootInitialPositionLS = _boneRoot.localPosition;
			_boneRootInitialRotation = _boneRoot.localRotation.eulerAngles;
		}

		protected override void Update()
		{
			base.Update();
			_dynamicBoneControl.isUpdate = _renderer.enabled;
		}

		private void LateUpdate()
		{
			float t = Time.time * _rootAnimSpeed;
			_boneRoot.localPosition = _boneRootInitialPositionLS + new Vector3(
				Mathf.Cos(t) * _rootAnimRange.x,
				Mathf.Cos(t * 2f + _rootAnimYOffset * Mathf.PI) * _rootAnimRange.y,
				0f);
			_boneRoot.localRotation = Quaternion.Euler(_boneRootInitialRotation + new Vector3(
				Mathf.Cos(t * 2f + _rootAnimRotSpeedOffset.x * Mathf.PI) * _rootAnimRotRange.x + _rootAnimRotOffset,
				Mathf.Cos(t + _rootAnimRotSpeedOffset.y * Mathf.PI) * _rootAnimRotRange.y,
				0f));
		}
	}
}
