using System.Linq;
using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class Crowbar : NetworkBehaviour
	{
		[SerializeField]
		private RandomSFX hitSFX;

		private Rigidbody _rigidbody;

		private GrabbableItem _grabbable;

		private float _lastHitTime;

		private const int HIT_DAMAGE = 15;

		private const float MULTI_HIT_DEBOUNCE = 0.5f;

		private void Awake()
		{
			_rigidbody = GetComponent<Rigidbody>();
			_grabbable = GetComponent<GrabbableItem>();
		}

		private void OnCollisionEnter(Collision collision)
		{
			if (!HasStateAuthority || Time.time - _lastHitTime < MULTI_HIT_DEBOUNCE)
			{
				return;
			}
			Vector3 point = collision.contacts[0].point;
			IDamageable damageable = collision.gameObject.GetComponentInParent<IDamageable>();
			if (damageable != null)
			{
				if (damageable is NetPlayer netPlayer && netPlayer.IsMine)
				{
					return;
				}
				if (collision.relativeVelocity.sqrMagnitude <= 50f)
				{
					return;
				}
				damageable.Hit(HIT_DAMAGE, point, null, null, collision.relativeVelocity * _rigidbody.mass, _grabbable.itemData.itemName, Id);
			}
			else
			{
				if (collision.rigidbody == null)
				{
					return;
				}
				collision.rigidbody.AddForceAtPosition(collision.relativeVelocity * 20f, point);
			}
			SFXManager.PlaySFXAsRPC(hitSFX, point, Mathf.Min(collision.relativeVelocity.sqrMagnitude / 200f, 1f));
			_lastHitTime = Time.fixedTime;
		}

		private void OnTriggerEnter(Collider other)
		{
			if (!HasStateAuthority || Time.time - _lastHitTime < MULTI_HIT_DEBOUNCE)
			{
				return;
			}
			NetPlayer netPlayer = other.GetComponent<NetPlayer>();
			if (netPlayer == null || netPlayer.IsMine)
			{
				return;
			}
			netPlayer.Hit(HIT_DAMAGE, transform.position, null, null, _rigidbody.velocity * _rigidbody.mass * 0.01f, _grabbable.itemData.itemName, Id);
			SFXManager.PlaySFXAsRPC(hitSFX, transform.position, Mathf.Min(_rigidbody.velocity.sqrMagnitude / 100f, 1f));
			_lastHitTime = Time.fixedTime;
		}

	}
}
