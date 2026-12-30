using System;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class Boombox : NetworkBehaviour
	{
		[SerializeField]
		private GrabbableItem _grabbable;

		[SerializeField]
		private RandomSFX _SFXswitch;

		[SerializeField]
		private AudioSource _audioSource;

		[OnChangedRender("HandleIsOnChanged")]
		[Networked]
		public bool isOn { get; set; }

		private void Awake()
		{
			_grabbable.onUse = (Action)Delegate.Combine(_grabbable.onUse, new Action(HandleToggleUse));
		}

		private void OnDestroy()
		{
			_grabbable.onUse = (Action)Delegate.Remove(_grabbable.onUse, new Action(HandleToggleUse));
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

		private void HandleIsOnChanged()
		{
			if (_audioSource.isPlaying == isOn)
			{
				return;
			}
			SFXManager.PlaySFX(_SFXswitch, transform.position, 1f);
			if (isOn)
			{
				_audioSource.Play();
			}
			else
			{
				_audioSource.Pause();
			}
		}

	}
}
