using System;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class HandGrenade : NetworkBehaviour, IDamageable
	{
		[SerializeField]
		private GrabbableItem _grabbable;

		[SerializeField]
		private GameObject _pin;

		[SerializeField]
		private GameObject _handle;

		[SerializeField]
		private RandomSFX _SFXactivate;

		[SerializeField]
		private Explosion _explosionPrefab;

		[SerializeField]
		private GameObject _pinHandleParent;

		[SerializeField]
		private GameObject _viewGO;

		[SerializeField]
		private Rigidbody _rigidbody;

		private const float EXPLODE_ON_IMPACT_SPEED = 25f;

		private static readonly LayerMask EXPLODE_ON_IMPACT_LAYERMASK = LayerManager.environmentInteractive | LayerManager.environmentLayer | LayerManager.monsterLayer;

		[Networked]
		private TickTimer life { get; set; }

		[Networked]
		private int pausedRemainingTicks { get; set; }

		[Networked]
		private TickTimer timerPins { get; set; }

		[OnChangedRender("HandleIsPinPulledChanged")]
		[Networked]
		public bool isPinPulled { get; set; }

		[Networked]
		[OnChangedRender("HandleIsExplodedChanged")]
		public bool isExploded { get; set; }

		private void Awake()
		{
			_grabbable.onUse = (Action)Delegate.Combine(_grabbable.onUse, new Action(HandleToggleUse));
			_grabbable.onRespawned = (Action)Delegate.Combine(_grabbable.onRespawned, new Action(HandleRespawned));
			_grabbable.onDroppedFromDeath = (Action)Delegate.Combine(_grabbable.onDroppedFromDeath, new Action(HandleDroppedFromDeath));
			_grabbable.onReleased = (Action<Vector3>)Delegate.Combine(_grabbable.onReleased, new Action<Vector3>(HandleGrabReleased));
		}

		private void OnDestroy()
		{
			_grabbable.onUse = (Action)Delegate.Remove(_grabbable.onUse, new Action(HandleToggleUse));
			_grabbable.onRespawned = (Action)Delegate.Remove(_grabbable.onRespawned, new Action(HandleRespawned));
			_grabbable.onDroppedFromDeath = (Action)Delegate.Remove(_grabbable.onDroppedFromDeath, new Action(HandleDroppedFromDeath));
			_grabbable.onReleased = (Action<Vector3>)Delegate.Remove(_grabbable.onReleased, new Action<Vector3>(HandleGrabReleased));
		}

		public override void Spawned()
		{
			base.Spawned();
			HandleIsExplodedChanged();
			HandleIsPinPulledChanged();
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			Destroy(_pin);
			Destroy(_handle);
			base.Despawned(runner, hasState);
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (!HasStateAuthority || !isPinPulled)
			{
				return;
			}
			if (_grabbable.backpackId.IsValid)
			{
				if (pausedRemainingTicks == 0)
				{
					int? remainingTicks = life.RemainingTicks(Runner);
					if (remainingTicks.HasValue)
					{
						pausedRemainingTicks = remainingTicks.Value;
					}
				}
			}
			else
			{
				if (pausedRemainingTicks > 0)
				{
					life = TickTimer.CreateFromTicks(Runner, pausedRemainingTicks);
					pausedRemainingTicks = 0;
				}
				if (life.Expired(Runner))
				{
					ExplodeInternal();
				}
			}
			if (timerPins.Expired(Runner))
			{
				timerPins = TickTimer.None;
			}
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_Explode()
		{
			ExplodeInternal();
		}

		private void ExplodeInternal()
		{
			if (!isExploded)
			{
				isExploded = true;
				_grabbable.isHidden = true;
				life = TickTimer.None;
				pausedRemainingTicks = 0;
				Runner.Spawn(_explosionPrefab, transform.position, Quaternion.identity);
				HandleIsExplodedChanged();
				_grabbable.StartTimeoutTimer();
			}
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_Use(bool shortTimer = false)
		{
			if (!isPinPulled)
			{
				isPinPulled = true;
				life = TickTimer.CreateFromSeconds(Runner, shortTimer ? 1f : 5f);
				pausedRemainingTicks = 0;
				timerPins = TickTimer.CreateFromSeconds(Runner, 20f);
			}
		}

		private void ForceExplode()
		{
			ExplodeInternal();
		}

		private void HandleToggleUse()
		{
			if (!isPinPulled)
			{
				RPC_Use(false);
				if (_SFXactivate != null)
				{
					SFXManager.PlaySFX(_SFXactivate, transform.position, 1f);
				}
			}
		}

		private void HandleRespawned()
		{
			if (isExploded || isPinPulled)
			{
				isPinPulled = false;
				isExploded = false;
				_grabbable.isHidden = false;
				life = TickTimer.None;
				pausedRemainingTicks = 0;
				timerPins = TickTimer.None;
				HandleIsExplodedChanged();
				HandleIsPinPulledChanged();
			}
		}

		private void HandleDroppedFromDeath()
		{
			if (!isExploded && !isPinPulled && UnityEngine.Random.value > 0.5f)
			{
				RPC_Use(false);
			}
		}

		private void HandleGrabReleased(Vector3 velocity)
		{
			if (velocity.magnitude > 20f && !isExploded && !isPinPulled)
			{
				RPC_Use(false);
			}
		}

		private void OnCollisionEnter(Collision collision)
		{
			if ((EXPLODE_ON_IMPACT_LAYERMASK & (1 << collision.gameObject.layer)) != 0 && Runner != null && Runner.Exists(Object) && HasStateAuthority && !isExploded && isPinPulled && collision.relativeVelocity.magnitude >= EXPLODE_ON_IMPACT_SPEED)
			{
				ExplodeInternal();
			}
		}

		private void AddRigibodyAndForce(GameObject go)
		{
			go.GetComponent<Collider>().enabled = true;
			Rigidbody rigidbody = go.GetComponent<Rigidbody>();
			if (rigidbody == null)
			{
				rigidbody = go.AddComponent<Rigidbody>();
			}
			else
			{
				rigidbody.isKinematic = false;
			}
			go.transform.parent = null;
			rigidbody.AddForce(go.transform.forward, ForceMode.Impulse);
		}

		private void RemoveRigidbody(GameObject go)
		{
			if (go == null)
			{
				return;
			}
			if (!go.activeSelf)
			{
				go.SetActive(true);
			}
			if (go.TryGetComponent(out Rigidbody rigidbody))
			{
				rigidbody.isKinematic = true;
				rigidbody.velocity = Vector3.zero;
			}
			go.transform.parent = _pinHandleParent.transform;
			go.transform.localPosition = Vector3.zero;
			go.transform.localRotation = Quaternion.identity;
			go.GetComponent<Collider>().enabled = false;
		}

		private void HandleIsPinPulledChanged()
		{
			if (isPinPulled)
			{
				AddRigibodyAndForce(_pin);
				AddRigibodyAndForce(_handle);
			}
			else
			{
				RemoveRigidbody(_pin);
				RemoveRigidbody(_handle);
			}
		}

		private void HandleIsExplodedChanged()
		{
			_handle.SetActive(!isExploded);
			_pin.SetActive(!isExploded);
		}

		public void Hit(int damage, Vector3 position, RandomSFX hitSound, RandomSFX killSound, Vector3 force, string hitName, NetworkBehaviourId source)
		{
			if (!isExploded && !isPinPulled)
			{
				RPC_Use(damage > 20);
			}
		}

	}
}
