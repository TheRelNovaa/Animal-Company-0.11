using UnityEngine;

namespace AnimalCompany
{
	public class BomberView : MobView
	{
		private static readonly int PROP_EMISSION_COLOR = Shader.PropertyToID("_EmissionColor");

		private static readonly int PROP_EMISSION_FRESNEL = Shader.PropertyToID("_UseEmissionFresnel");

		private static readonly Color EMISSION_COLOR = new Color(1f, 0.05f, 0f, 1f);

		[SerializeField]
		private Renderer _renderer;

		private bool _isInExplosion;

		public void SetEmission(bool emission)
		{
			if (_isInExplosion == emission)
			{
				return;
			}
			_isInExplosion = emission;
			_renderer.material.SetColor(PROP_EMISSION_COLOR, emission ? EMISSION_COLOR : Color.black);
		}

		protected override void Update()
		{
			base.Update();
			if (_isInExplosion)
			{
				_renderer.materials[0].SetFloat(PROP_EMISSION_FRESNEL, Mathf.PingPong(Time.time * 8f, 1f));
			}
		}
	}
}
