using System;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class NetworkVFX : SimulationBehaviour
	{
		private static NetworkVFX _instance;

		public NetworkRunner runner;

		public SerializableDictionary<NetworkVFXType, ParticleSystem> particles = new SerializableDictionary<NetworkVFXType, ParticleSystem>();

		private void Awake()
		{
			_instance = this;
			runner = NetworkManager.instance?.currentRunner;
			NetworkManager.onConnected = (Action<NetworkRunner>)Delegate.Combine(NetworkManager.onConnected, new Action<NetworkRunner>(HandleNewRunner));
		}

		private void OnDestroy()
		{
			NetworkManager.onConnected = (Action<NetworkRunner>)Delegate.Remove(NetworkManager.onConnected, new Action<NetworkRunner>(HandleNewRunner));
		}

		private void HandleNewRunner(NetworkRunner runner)
		{
			this.runner = runner;
		}

		public static void PlayVFX(NetworkVFXType type, Vector3 position, Quaternion rotation)
		{
			RPC_PlayVFX(NetworkManager.instance.currentRunner, type, position, rotation);
		}

		[Rpc(RpcSources.All, RpcTargets.All)]
		private static void RPC_PlayVFX(NetworkRunner runner, NetworkVFXType type, Vector3 position, Quaternion rotation)
		{
			PlayVFXLocal(type, position, rotation);
		}

		public static void PlayVFXLocal(NetworkVFXType type, Vector3 position, Quaternion rotation)
		{
			if (_instance.particles.TryGetValue(type, out ParticleSystem particle))
			{
				particle.transform.position = position;
				particle.transform.rotation = rotation;
				particle.Play();
			}
		}

	}
}
