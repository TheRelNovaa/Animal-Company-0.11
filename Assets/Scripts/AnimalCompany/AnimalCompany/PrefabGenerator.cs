using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class PrefabGenerator : SimulationBehaviour
	{
		public enum PrefabType
		{
			DeadBody_Poop = 0,
			Splashes = 1
		}

		private static Dictionary<PrefabType, RandomPrefab> _prefabDictionary = new Dictionary<PrefabType, RandomPrefab>();

		private static PrefabGenerator _instance;

		private List<NetworkObject> _generatedPrefabs = new List<NetworkObject>();

		[SerializeField]
		private LayerMask _groundLayerMask;

		public NetworkRunner runner => NetworkManager.instance.currentRunner;

		private void Awake()
		{
			if (_instance != null)
			{
				Destroy(this);
				throw new Exception("There should only be one PrefabGenerator in a scene at any given time.");
			}
			_instance = this;
		}

		private void OnDestroy()
		{
			_instance = null;
			_prefabDictionary.Clear();
		}

		public static void GeneratePrefab(PrefabType prefabType, Vector3 position, Quaternion rotation, bool onGround = false)
		{
			if (_instance == null || _instance.runner == null)
			{
				return;
			}
			if (onGround && (Physics.Raycast(position, Vector3.down, out RaycastHit hit, 10f, _instance._groundLayerMask) || Physics.Raycast(position + Vector3.up, Vector3.down, out hit, 10f, _instance._groundLayerMask)))
			{
				position = hit.point + Vector3.up * 0.05f;
			}
			RPC_GeneratePrefab(_instance.runner, prefabType, position, rotation);
		}

		[Rpc(RpcSources.All, RpcTargets.All)]
		public static void RPC_GeneratePrefab(NetworkRunner runner, PrefabType prefabType, Vector3 position, Quaternion rotation)
		{
			if (runner != null && _instance != null && (runner.IsServer || (runner.GameMode == GameMode.Shared && runner.IsSharedModeMasterClient)))
			{
				GeneratePrefabInternal(runner, prefabType, position, rotation);
			}
		}

		private static void GeneratePrefabInternal(NetworkRunner runner, PrefabType prefabType, Vector3 position, Quaternion rotation)
		{
			runner.Spawn(LoadPrefab(prefabType), position, rotation, null, (NetworkRunner _, NetworkObject o) =>
			{
				if (_instance != null && _instance._generatedPrefabs != null)
				{
					_instance._generatedPrefabs.Add(o);
				}
			});
		}

		private static GameObject LoadPrefab(PrefabType prefabType)
		{
			if (!_prefabDictionary.ContainsKey(prefabType))
			{
				_prefabDictionary.Add(prefabType, Resources.Load<RandomPrefab>("Prefabs/RandomPrefab_" + prefabType));
			}
			return _prefabDictionary[prefabType].prefab;
		}

	}
}
