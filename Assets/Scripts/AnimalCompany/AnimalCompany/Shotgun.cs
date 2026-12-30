using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class Shotgun : NetworkBehaviour
	{
		private class HitDamage
		{
			public int damage;

			public Vector3 point;

			public Vector3 force;
		}

		[SerializeField]
		private GrabbableItem _grabbable;

		[SerializeField]
		private Transform _barrelTip;

		[SerializeField]
		private RandomSFX _sfxShoot;

		[SerializeField]
		private RandomSFX _sfxShootEmpty;

		[SerializeField]
		private RandomSFX _sfxReload;

		[SerializeField]
		private LayerMask _hitLayer;

		[SerializeField]
		private GameObject _muzzleFlashGO;

		[SerializeField]
		private RayMeshController _rayMeshController;

		private List<Vector3> _rayDirections = new List<Vector3>(NUM_RAYS);

		private Rigidbody _rigidbody;

		private int _muzzleFlashRemainingFrames;

		private const int HIT_DAMAGE = 10;

		private const int NUM_RAYS = 19;

		private const float SHOOT_SPREAD = 0.07f;

		private const float HIT_FORCE_MAG = 50f;

		private const float RECOIL_FORCE_MAG = 9f;

		private const float RELOAD_TIME_S = 1f;

		private const int RELOAD_AMMO = 2;

		[Networked]
		private int _ammoLeft { get; set; } = RELOAD_AMMO;

		[Networked]
		public TickTimer reloadTimer { get; set; }

		private void Awake()
		{
			_rigidbody = GetComponent<Rigidbody>();
			_grabbable.onTriggerUse += HandleUse;
			_grabbable.onRespawned += HandleRespawned;
		}

		private void OnDestroy()
		{
			_grabbable.onTriggerUse -= HandleUse;
			_grabbable.onRespawned -= HandleRespawned;
		}

		public override void Spawned()
		{
			base.Spawned();
			if (HasStateAuthority)
			{
				_ammoLeft = RELOAD_AMMO;
			}
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_Shoot()
		{
			ShootInternal();
		}

		[Rpc(RpcSources.StateAuthority, RpcTargets.All)]
		public void RPC_MuzzleFlash()
		{
			_muzzleFlashGO.SetActive(true);
			_muzzleFlashRemainingFrames = 5;
			_rayMeshController.Play(_barrelTip, _rayDirections, SHOOT_SPREAD, 20f);
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_Reload()
		{
			_ammoLeft = RELOAD_AMMO;
			if (_sfxReload != null)
			{
				SFXManager.PlaySFXAsRPC(_sfxReload, transform.position, 1f);
			}
		}

		public void Reload()
		{
			RPC_Reload();
		}

		private void Update()
		{
			if (_muzzleFlashRemainingFrames > 0)
			{
				_muzzleFlashRemainingFrames--;
				if (_muzzleFlashRemainingFrames == 0)
				{
					_muzzleFlashGO.SetActive(false);
				}
			}
		}

		private void ShootInternal()
		{
			if (!reloadTimer.ExpiredOrNotRunning(Runner))
			{
				return;
			}
			Dictionary<IDamageable, HitDamage> damageToApply = new Dictionary<IDamageable, HitDamage>();
			_rayDirections.Clear();
			for (int i = 0; i < NUM_RAYS; i++)
			{
				ShootRandomRay(damageToApply, _rayDirections);
			}
			foreach (KeyValuePair<IDamageable, HitDamage> hit in damageToApply)
			{
				hit.Key.Hit(hit.Value.damage, hit.Value.point, null, null, hit.Value.force, _grabbable.itemData.itemName, Id);
			}
			if (_sfxShoot != null)
			{
				SFXManager.PlaySFXAsRPC(_sfxShoot, transform.position, 1f);
			}
			Vector3 recoilDirection = (Vector3.up * 0.1f - transform.forward).normalized;
			_grabbable.AddExternalForce(recoilDirection * RECOIL_FORCE_MAG);
			_ammoLeft--;
			reloadTimer = TickTimer.CreateFromSeconds(Runner, RELOAD_TIME_S);
			NetworkVFX.PlayVFX(NetworkVFXType.MuzzleFlash_Shotgun, _barrelTip.position, _barrelTip.rotation);
			RPC_MuzzleFlash();
		}

		private void ShootRandomRay(Dictionary<IDamageable, HitDamage> damageToApply, List<Vector3> rayDirections)
		{
			Vector3 forward = transform.forward;
			float spreadX = (UnityEngine.Random.value - 0.5f) * SHOOT_SPREAD;
			float spreadY = (UnityEngine.Random.value - 0.5f) * SHOOT_SPREAD;
			Vector3 direction = forward + (transform.right * spreadX + transform.up * spreadY);
			rayDirections.Add(direction);
			Debug.DrawRay(_barrelTip.position, direction);
			if (!Physics.Raycast(_barrelTip.position, direction, out RaycastHit hit, 20f, _hitLayer.value, QueryTriggerInteraction.Collide))
			{
				return;
			}
			IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
			if (damageable != null && !(damageable is NetPlayer netPlayer && netPlayer.Object.HasInputAuthority))
			{
				if (!damageToApply.TryGetValue(damageable, out HitDamage hitDamage))
				{
					hitDamage = new HitDamage();
					damageToApply.Add(damageable, hitDamage);
				}
				hitDamage.damage += HIT_DAMAGE;
				hitDamage.force += direction;
				hitDamage.point = hitDamage.point * 0.5f + hit.point * 0.5f;
			}
			if (hit.collider.attachedRigidbody != null)
			{
				hit.collider.attachedRigidbody.AddForceAtPosition(direction * HIT_FORCE_MAG, hit.point);
			}
		}

		private void HandleUse()
		{
			if (_ammoLeft > 0)
			{
				RPC_Shoot();
			}
			else if (_sfxShootEmpty != null)
			{
				SFXManager.PlaySFXAsRPC(_sfxShootEmpty, transform.position, 1f);
			}
		}

		private void HandleRespawned()
		{
			_ammoLeft = RELOAD_AMMO;
		}

	}
}
