using UnityEngine;

namespace AnimalCompany
{
	[ExecuteAlways]
	public class EnvironmentVolumeManager : MonoBehaviour
	{
		private static readonly int PROP_SPOOKINESS_GLOBAL = Shader.PropertyToID("_SpookinessGlobal");

		public static EnvironmentVolumeManager instance;

		public Light mainDirectionalLight;

		private const float LERP_SPEED = 0.333f;

		private static float _lerpSlider;

		private float _currentSpookiness;

		public EnvironmentVolumeProfile currentProfile { get; private set; }

		private void Awake()
		{
			RenderSettings.skybox = new Material(RenderSettings.skybox);
		}

		private void OnEnable()
		{
			if (instance == null)
			{
				instance = this;
			}
			else
			{
				Destroy(this);
			}
		}

		public static void SetEnvironmentProfile(EnvironmentVolumeProfile profile)
		{
			if (instance != null)
			{
				instance.currentProfile = profile;
				_lerpSlider = 0f;
			}
		}

		private void Update()
		{
			if (currentProfile == null || _lerpSlider >= 1f)
			{
				return;
			}
			_lerpSlider += Time.deltaTime * LERP_SPEED;
			if (_lerpSlider >= 1f)
			{
				_lerpSlider = 1f;
			}
			RenderSettings.subtractiveShadowColor = Color.Lerp(RenderSettings.subtractiveShadowColor, currentProfile.realtimeShadowColor, _lerpSlider);
			RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, currentProfile.ambientColor, _lerpSlider);
			RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, currentProfile.fogColor, _lerpSlider);
			RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, currentProfile.fogDensity, _lerpSlider);
			RenderSettings.skybox.SetColor("_Tint", Color.Lerp(RenderSettings.skybox.GetColor("_Tint"), currentProfile.skyboxColor, _lerpSlider));
			if (mainDirectionalLight != null)
			{
				mainDirectionalLight.color = Color.Lerp(mainDirectionalLight.color, currentProfile.directionalLightColor, _lerpSlider);
				mainDirectionalLight.intensity = Mathf.Lerp(mainDirectionalLight.intensity, currentProfile.directionalLightIntensity, _lerpSlider);
			}
			_currentSpookiness = Mathf.LerpUnclamped(_currentSpookiness, currentProfile.spookiness, _lerpSlider);
			Shader.SetGlobalFloat(PROP_SPOOKINESS_GLOBAL, _currentSpookiness);
		}
	}
}
