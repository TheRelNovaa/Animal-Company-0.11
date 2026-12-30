using UnityEngine;
using AnimalCompany;
using Fusion;

public class FlareGunProjectile : NetworkBehaviour
{
	public float lifetime;

	public int damage;

	public float explosionRadius;

	public RandomSFX explosionSound;

	private NetworkVFXType deathVFX = NetworkVFXType.Explosion_FlareGun;

	private float explosionForce = 25f;

	[Networked]
	private TickTimer aliveTimer { get; set; }

	public override void Spawned()
	{
		base.Spawned();
		aliveTimer = TickTimer.CreateFromSeconds(Runner, lifetime);
	}

	public override void FixedUpdateNetwork()
	{
		if (!HasStateAuthority || !aliveTimer.Expired(Runner))
		{
			return;
		}
		NetworkVFX.PlayVFX(deathVFX, transform.position, transform.rotation);
		foreach (Collider collider in Physics.OverlapSphere(transform.position, explosionRadius))
		{
			IDamageable damageable = collider.GetComponentInParent<IDamageable>();
			if (damageable != null)
			{
				Vector3 direction = (collider.gameObject.transform.position - transform.position + Vector3.up).normalized;
				damageable.Hit(damage, transform.position, null, null, direction * explosionForce, "FlareGunExplosion", Id);
			}
			else if (collider.attachedRigidbody != null)
			{
				collider.attachedRigidbody.AddExplosionForce(5000f, transform.position, explosionRadius, 1f);
			}
		}
		explosionSound.Play(transform.position, 1f, SFXPlayMode.LocalAndRemote);
		Runner.Despawn(Object);
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.red;
		Gizmos.DrawWireSphere(transform.position, explosionRadius);
	}

}
