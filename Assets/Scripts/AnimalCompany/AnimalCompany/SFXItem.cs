using System;
using UnityEngine;

namespace AnimalCompany
{
	[RequireComponent(typeof(GrabbableItem))]
	public class SFXItem : MonoBehaviour
	{
		[SerializeField]
		private RandomSFX _sfx;

		private GrabbableItem _grabbable;

		private float _lastUseTime;

		private void Awake()
		{
			_grabbable = GetComponent<GrabbableItem>();
			_grabbable.onUse = (Action)Delegate.Combine(_grabbable.onUse, new Action(HandleUse));
		}

		private void OnDestroy()
		{
			_grabbable.onUse = (Action)Delegate.Remove(_grabbable.onUse, new Action(HandleUse));
		}

		private void HandleUse()
		{
			if (Time.time - _lastUseTime > 0.5f)
			{
				SFXManager.PlaySFXAsRPC(_sfx, transform.position, 1f);
				_lastUseTime = Time.time;
			}
		}
	}
}
