using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class TripwireExplosive : NetworkBehaviour
	{
		public enum ArmedState
		{
			None = 0,
			Starting = 1,
			Armed = 2
		}

		[SerializeField]
		private TriggerDetector _triggerDetector;

		[SerializeField]
		private GameObject _explosionPrefab;

		[SerializeField]
		private Transform _laserRoot;

		[SerializeField]
		private Transform _spike;

		[SerializeField]
		private RandomSFX _spikeSFX;

		[SerializeField]
		private RandomSFX _laserStartupSFX;

		private GrabbableItem _grabbable;

		private StickyItem _stickyItem;

		private Renderer _laserRenderer;

		private int _spikeTweenID;

		private int _laserTweenID;

		private float _timeSinceChangeToNotExplode;

		private const float MAX_LASER_DISTANCE = 1000f;

		[Networked]
		private bool isExploded { get; set; }

		[Networked]
		[OnChangedRender("HandleArmedStateChanged")]
		private ArmedState armedState { get; set; }

		[OnChangedRender("HandleLaserDistanceChanged")]
		[Networked]
		private float laserDistance { get; set; }

		[Networked]
		private TickTimer startupTimer { get; set; }

		private void Awake()
		{
			_grabbable = GetComponent<GrabbableItem>();
			_stickyItem = GetComponent<StickyItem>();
			_laserRenderer = _laserRoot.GetComponentInChildren<Renderer>();
			_triggerDetector.enabled = false;
			_triggerDetector.onTriggerEnter += HandleTripwireTriggerEnter;
			_grabbable.onUse += HandleUse;
			_grabbable.onStuckAnchorChanged += HandleStuckAnchorChanged;
		}

		private void OnDestroy()
		{
			_triggerDetector.onTriggerEnter -= HandleTripwireTriggerEnter;
			_grabbable.onUse -= HandleUse;
			_grabbable.onStuckAnchorChanged -= HandleStuckAnchorChanged;
			LeanTween.cancel(_spikeTweenID);
			LeanTween.cancel(_laserTweenID);
		}

		private void OnCollisionEnter(Collision collision)
		{
			if (collision.gameObject.layer == 31 && HasStateAuthority && !_stickyItem.isStuck && Vector3.Dot(collision.relativeVelocity, _grabbable.stickTransform.forward) < -10f)
			{
				CheckAndStick();
			}
		}

		public override void Spawned()
		{
			base.Spawned();
			_timeSinceChangeToNotExplode = Time.time;
			HandleArmedStateChanged();
			HandleLaserDistanceChanged();
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			base.Despawned(runner, hasState);
			LeanTween.cancel(_spikeTweenID);
			LeanTween.cancel(_laserTweenID);
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (armedState == ArmedState.Starting && startupTimer.ExpiredOrNotRunning(Runner))
			{
				armedState = ArmedState.Armed;
				HandleArmedStateChanged();
			}
		}

		private void HandleUse()
		{
			if (HasStateAuthority && !CheckAndStick())
			{
				AnimateSpike();
			}
		}

		private void HandleStuckAnchorChanged(Transform stuckAnchor)
		{
			if (stuckAnchor != null && HasStateAuthority && armedState == ArmedState.None)
			{
				startupTimer = TickTimer.CreateFromSeconds(Runner, 3f);
				armedState = ArmedState.Starting;
				AnimateLaserStarting();
				HandleArmedStateChanged();
			}
		}

		private void HandleTripwireTriggerEnter(Collider collider)
		{
			if (isExploded)
			{
				return;
			}
			if ((LayerManager.environmentLayer & (1 << collider.gameObject.layer)) != 0 || Time.time - _timeSinceChangeToNotExplode < 3f)
			{
				return;
			}
			if (collider.isTrigger && collider.tag != "Hands")
			{
				return;
			}
			if (collider.attachedRigidbody == _grabbable.itemRigidbody)
			{
				return;
			}
			RPC_TriggerEnter(collider.ClosestPoint(_laserRoot.position));
		}

		private void HandleArmedStateChanged()
		{
			if (HasStateAuthority)
			{
				if (armedState == ArmedState.Starting)
				{
					CheckAndUpdateLaser();
				}
			}
			else if (armedState == ArmedState.Starting)
			{
				AnimateLaserStarting();
			}
			_triggerDetector.enabled = armedState == ArmedState.Armed;
		}

		private void HandleLaserDistanceChanged()
		{
			_laserRoot.transform.localScale = new Vector3(_laserRoot.transform.localScale.x, _laserRoot.transform.localScale.y, laserDistance);
		}

		private void CheckAndUpdateLaser()
		{
			_grabbable.UpdateViewTransform();
			float distance = MAX_LASER_DISTANCE;
			if (Physics.Raycast(_laserRoot.position, _laserRoot.forward, out RaycastHit hit, MAX_LASER_DISTANCE, LayerManager.environmentLayer))
			{
				distance = hit.distance;
			}
			laserDistance = distance;
			HandleLaserDistanceChanged();
		}

		private bool CheckAndStick()
		{
			if (armedState != ArmedState.None)
			{
				return false;
			}
			if (!Physics.Raycast(_grabbable.stickTransform.position, _grabbable.stickTransform.forward, out RaycastHit hit, 0.2f, LayerManager.environmentLayer))
			{
				return false;
			}
			Quaternion rotation = Quaternion.LookRotation(-hit.normal, transform.up);
			_stickyItem.Stick(hit.point, rotation, null, true);
			return true;
		}

		private void AnimateSpike()
		{
			SFXManager.PlaySFX(_spikeSFX, transform.position, 0.5f);
			LeanTween.cancel(_spikeTweenID);
			_spikeTweenID = LeanTween.value(_spike.transform.localPosition.z, 0.95f, 0.1f).setLoopPingPong(1).setOnUpdate((float val) =>
			{
				if (_spike == null)
				{
					return;
				}
				_spike.localPosition = new Vector3(0f, 0f, val);
			}).setOnComplete(() =>
			{
				if (_spike == null)
				{
					return;
				}
				_spike.localPosition = new Vector3(0f, 0f, 0.25f);
			}).id;
		}

		private void AnimateLaserStarting()
		{
			SFXManager.PlaySFX(_laserStartupSFX, transform.position, 1f);
			LeanTween.cancel(_laserTweenID);
			_laserTweenID = LeanTween.value(1f, 0f, 0.25f).setLoopPingPong(6).setOnUpdate((float val) =>
			{
				if (_laserRoot == null)
				{
					return;
				}
				_laserRenderer.enabled = val > 0.5f;
			}).setOnComplete(() =>
			{
				if (_laserRoot == null)
				{
					return;
				}
				_laserRenderer.enabled = true;
			}).id;
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_TriggerEnter(Vector3 position)
		{
			if (isExploded || armedState != ArmedState.Armed)
			{
				return;
			}
			isExploded = true;
			Runner.Spawn(_explosionPrefab, position, Quaternion.identity);
			Analytics.Track("TripwireExplosion", ("Position", transform.position));
			Runner.Despawn(Object);
		}

	}
}
