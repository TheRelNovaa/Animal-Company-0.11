using Fusion;
using UnityEngine;

namespace AnimalCompany
{
	public class Explosion : NetworkBehaviour
	{
		public enum Shape
		{
			Sphere = 0,
			Capsule = 1
		}

		[SerializeField]
		private Shape _shape;

		[SerializeField]
		private string _name = "Explosion";

		[SerializeField]
		private float radius = 3f;

		[SerializeField]
		private float height = 3f;

		[SerializeField]
		private Vector3 _offset = Vector3.zero;

		[SerializeField]
		private int damage = 100;

		[SerializeField]
		private float force = 10f;

		[SerializeField]
		private RandomSFX _SFXBlast;

		[SerializeField]
		private LayerMask _layers;

		[SerializeField]
		private Transform _viewTransform;

		[SerializeField]
		private ParticleSystem _explosionEffect;

		[SerializeField]
		private bool _isPVPSource;

		private Vector3 _capsulePoint0 => transform.position + _offset + Vector3.up * height * 0.5f;

		private Vector3 _capsulePoint1 => transform.position + _offset + Vector3.up * height * -0.5f;

		public bool isPVPSource => _isPVPSource;

		[Networked]
		private TickTimer life { get; set; }

		public override void Spawned()
		{
			base.Spawned();
			_viewTransform.localScale = Vector3.one * radius;
			_explosionEffect.Play();
			if (HasStateAuthority)
			{
				Collider[] colliders = _shape == Shape.Sphere
					? Physics.OverlapSphere(transform.position + _offset, radius, _layers)
					: Physics.OverlapCapsule(_capsulePoint0, _capsulePoint1, radius, _layers);
				foreach (Collider collider in colliders)
				{
					GameObject target = collider.gameObject;
					if (collider.attachedRigidbody != null)
					{
						target = collider.attachedRigidbody.gameObject;
					}
					IDamageable damageable = target.GetComponentInParent<IDamageable>();
					if (damageable != null)
					{
						Vector3 direction = (collider.gameObject.transform.position - transform.position + Vector3.up).normalized;
						damageable.Hit(damage, transform.position, _SFXBlast, _SFXBlast, direction * force, _name, Id);
					}
					else if (collider.attachedRigidbody != null)
					{
						collider.attachedRigidbody.AddExplosionForce(5000f, transform.position, radius, 1f);
					}
				}
				life = TickTimer.CreateFromSeconds(Runner, 5f);
			}
			SFXManager.PlaySFX(_SFXBlast, transform.position, 1f);
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (HasStateAuthority && life.Expired(Runner))
			{
				Runner.Despawn(Object);
			}
		}

		private void OnDrawGizmos()
		{
			Gizmos.color = Color.red;
			if (_shape == Shape.Sphere)
			{
				Gizmos.DrawWireSphere(transform.position, radius);
			}
			else
			{
				Gizmos.DrawWireSphere(_capsulePoint0, radius);
				Gizmos.DrawWireSphere(_capsulePoint1, radius);
			}
		}

	}
}
