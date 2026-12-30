using System;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class Flashlight : NetworkBehaviour
	{
		private static readonly int PROP_EMISSION_COLOR = Shader.PropertyToID("_EmissionColor");

		private static readonly Color EMISSION_COLOR_LIGHT_ON = new Color(1.5f, 1.5f, 1.5f, 1f);

		[SerializeField]
		private GrabbableItem _grabbable;

		[SerializeField]
		private MeshRenderer _meshRenderer;

		[SerializeField]
		private MeshRenderer _lensFlareRenderer;

		[SerializeField]
		private Light _light;

		[SerializeField]
		private RandomSFX _SFXswitch;

		public GrabbableItem grabbable => _grabbable;

		public Light light => _light;

		[OnChangedRender("HandleIsOnChanged")]
		[Networked]
		public bool isOn { get; set; }

		private void Awake()
		{
			_grabbable.onUse = (Action)Delegate.Combine(_grabbable.onUse, new Action(HandleToggleUse));
			_grabbable.onInBackpackChanged = (Action)Delegate.Combine(_grabbable.onInBackpackChanged, new Action(HandleInBackpackChanged));
		}

		private void OnDestroy()
		{
			_grabbable.onUse = (Action)Delegate.Remove(_grabbable.onUse, new Action(HandleToggleUse));
			_grabbable.onInBackpackChanged = (Action)Delegate.Remove(_grabbable.onInBackpackChanged, new Action(HandleInBackpackChanged));
		}

		public override void Spawned()
		{
			base.Spawned();
			HandleIsOnChanged();
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_ToggleOnOff()
		{
			isOn = !isOn;
		}

		private void HandleToggleUse()
		{
			RPC_ToggleOnOff();
		}

		private void HandleInBackpackChanged()
		{
			if (HasStateAuthority && isOn && _grabbable.backpackId.IsValid)
			{
				isOn = false;
				HandleIsOnChanged();
			}
		}

		private void HandleIsOnChanged()
		{
			_light.enabled = isOn;
			_lensFlareRenderer.enabled = isOn;
			_meshRenderer.materials[0].SetColor(PROP_EMISSION_COLOR, isOn ? EMISSION_COLOR_LIGHT_ON : Color.black);
			SFXManager.PlaySFX(_SFXswitch, transform.position, 1f);
		}

	}
}
