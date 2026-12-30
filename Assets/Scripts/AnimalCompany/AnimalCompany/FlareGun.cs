using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class FlareGun : NetworkBehaviour
	{
		[SerializeField]
		private GrabbableItem _grabbable;

		[SerializeField]
		private Transform _barrelTip;

		[SerializeField]
		private RandomSFX _sfxShoot;

		[SerializeField]
		private RandomSFX _sfxShootEmpty;

		[SerializeField]
		private float _shootForce = 16f;

		[SerializeField]
		private GameObject _projectilePrefab;

		[Networked]
		public bool hasAmmo { get; set; } = true;

		private void Awake()
		{
			_grabbable.onTriggerUse = (Action)Delegate.Combine(_grabbable.onTriggerUse, new Action(HandleUse));
			_grabbable.onRespawned = (Action)Delegate.Combine(_grabbable.onRespawned, new Action(HandleRespawned));
		}

		private void OnDestroy()
		{
			_grabbable.onTriggerUse = (Action)Delegate.Remove(_grabbable.onTriggerUse, new Action(HandleUse));
			_grabbable.onRespawned = (Action)Delegate.Remove(_grabbable.onRespawned, new Action(HandleRespawned));
		}

		private void HandleUse()
		{
			if (hasAmmo)
			{
				StartCoroutine(Shoot());
				hasAmmo = false;
			}
			else
			{
				SFXManager.PlaySFXAsRPC(_sfxShootEmpty, transform.position, 1f);
			}
		}

		private void HandleRespawned()
		{
			hasAmmo = true;
		}

		private IEnumerator Shoot()
		{
			_sfxShoot.Play(transform.position, 1f, SFXPlayMode.LocalAndRemote);
			yield return new WaitForSeconds(0.15f);
			NetworkVFX.PlayVFX(NetworkVFXType.MuzzleFlash_FlareGun, _barrelTip.position, _barrelTip.rotation);
			NetworkObject projectile = Runner.Spawn(_projectilePrefab, _barrelTip.position, _barrelTip.rotation);
			projectile.GetComponent<Rigidbody>().AddForce(_barrelTip.forward * _shootForce, ForceMode.Impulse);
		}

	}
}
