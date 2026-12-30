using UnityEngine;

namespace AnimalCompany
{
	[CreateAssetMenu(fileName = "EnvironmentVolumeProfile", menuName = "EnvironmentVolumeProfile")]
	public class EnvironmentVolumeProfile : ScriptableObject
	{
		[Header("Environment")]
		public Color realtimeShadowColor = new Color(0.42f, 0.478f, 0.627f, 1f);

		public Color ambientColor = new Color(0.52f, 0.678f, 0.98f, 1f);

		public Color skyboxColor = Color.white;

		[Space]
		[Header("Fog")]
		public Color fogColor = new Color(0.52f, 0.678f, 0.98f, 1f);

		public float fogDensity = 0.01f;

		[Space]
		[Header("Directional Light")]
		public Color directionalLightColor = Color.white;

		public float directionalLightIntensity = 1f;

		[Range(0f, 1f)]
		[Space]
		[Header("Spookiness")]
		public float spookiness;

		[Header("Audio")]
		[Tooltip("Only non-custom presets work right now.")]
		[Space]
		public AudioReverbPreset reverbPreset;

		[Space]
		[Header("Physics")]
		public bool useCustomGravity;

		public Vector3 customGravity = new Vector3(0f, -1f, 0f);
	}
}
