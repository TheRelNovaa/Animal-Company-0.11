using System.Linq;
using System.Collections.Generic;
using AnimalCompany.GameGen;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class Crate : NetworkBehaviour, IDamageable
	{
		[SerializeField]
		private GameObject _aliveView;

		[SerializeField]
		private RandomSFX _breakSFX;

		[SerializeField]
		private ItemSet _lootSet;

		[SerializeField]
		private float _targetSpawnValue;

		[SerializeField]
		private int _maxSpawnItems;

		private float _totalItemWeight;

		private static HashSet<Crate> _allCrates = new HashSet<Crate>();

		private bool _isAliveLocal;

		[Networked]
		[OnChangedRender("HandleCurrentHealthChanged")]
		public int health { get; set; }

		[Networked]
		private TickTimer life { get; set; }

		public static HashSet<Crate> allCrates => _allCrates;

		private void Awake()
		{
			_totalItemWeight = 0f;
			foreach (WeightedItem weightedItem in _lootSet.items)
			{
				_totalItemWeight += weightedItem.weight;
			}
		}

		private void OnDestroy()
		{
			_allCrates.Remove(this);
		}

		public override void Spawned()
		{
			base.Spawned();
			_allCrates.Add(this);
			HandleCurrentHealthChanged();
		}

		public override void Despawned(NetworkRunner runner, bool hasState)
		{
			base.Despawned(runner, hasState);
			_allCrates.Remove(this);
		}

		public override void FixedUpdateNetwork()
		{
			base.FixedUpdateNetwork();
			if (HasStateAuthority && life.Expired(Runner))
			{
				Runner.Despawn(Object);
			}
		}

		private void HandleCurrentHealthChanged()
		{
			bool isAlive = health > 0;
			_aliveView.SetActive(isAlive);
			if (_isAliveLocal != isAlive)
			{
				_isAliveLocal = isAlive;
				if (HasStateAuthority && !isAlive)
				{
					SpawnLoot();
					SFXManager.PlaySFXAsRPC(_breakSFX, transform.position, 1f);
					NetworkVFX.PlayVFX(NetworkVFXType.CrateBreak, transform.position, Quaternion.identity);
					life = TickTimer.CreateFromSeconds(Runner, 5f);
				}
			}
		}

		private void SpawnLoot()
		{
			float remainingValue = _targetSpawnValue;
			int spawnedItems = 0;
			while (remainingValue > 0f)
			{
				Item item = LootUtil.PickRandomItem(_lootSet.items, _totalItemWeight);
				Vector3 position = transform.position + UnityEngine.Random.onUnitSphere * 0.3f;
				Quaternion rotation = Quaternion.LookRotation(UnityEngine.Random.onUnitSphere, Vector3.up);
				Runner.SpawnAsync(item.gameObject, position, rotation, onCompleted: op =>
				{
					if (op.IsSpawned && op.Object != null)
					{
						Rigidbody rigidbody = op.Object.GetComponent<Rigidbody>();
						if (rigidbody != null)
						{
							rigidbody.AddExplosionForce(1000f, transform.position - Vector3.up * 0.5f, 1f);
						}
					}
				});
				remainingValue -= item.itemValue;
				spawnedItems++;
				if (spawnedItems > _maxSpawnItems)
				{
					break;
				}
			}
		}

		[Rpc(RpcSources.All, RpcTargets.StateAuthority)]
		public void RPC_TakeHit(int damage, Vector3 position, string hitSound, string killSound, Vector3 force, string hitName)
		{
			if (HasStateAuthority)
			{
				health = Mathf.Max(health - damage, 0);
				HandleCurrentHealthChanged();
			}
		}

		public void Hit(int damage, Vector3 position, RandomSFX hitSound, RandomSFX killSound, Vector3 force, string hitName, NetworkBehaviourId source)
		{
			RPC_TakeHit(damage, position, hitSound != null ? hitSound.name : "", killSound != null ? killSound.name : "", force, hitName);
		}

	}
}
