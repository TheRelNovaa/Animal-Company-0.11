using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Fusion;
using UnityEngine;
using UnityEngine.Scripting;

namespace AnimalCompany
{
	public class SFXManager : SimulationBehaviour
	{
		public NetworkRunner runner;

		private static SFXManager _instance;

		private const int INITIAL_AUDIO_SOURCES = 20;

		private Queue<AudioSource> _audioSources = new Queue<AudioSource>();

		private void Awake()
		{
			if (_instance != null)
			{
				Destroy(this);
				throw new Exception("There should only be one SFXManager in a scene at any given time.");
			}
			_instance = this;
			for (int i = 0; i < INITIAL_AUDIO_SOURCES; i++)
			{
				_audioSources.Enqueue(CreateAudioSource());
			}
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

		private static AudioSource CreateAudioSource()
		{
			GameObject audioObject = new GameObject();
			audioObject.name = "SpatialSFX Audio Source";
			audioObject.transform.parent = _instance.transform;
			return audioObject.AddComponent<AudioSource>();
		}

		public static void PlaySFX(RandomSFX sfx, Vector3 position, float volume)
		{
			AudioSource source = _instance._audioSources.Count == 0 ? CreateAudioSource() : _instance._audioSources.Dequeue();
			PlaySFXInternal(sfx, position, volume, source, true);
		}

		public static void PlaySFXAsRPC(RandomSFX sfx, Vector3 position, float volume)
		{
			if (_instance.runner != null && _instance.runner.State == NetworkRunner.States.Running)
			{
				RPC_PlaySFX(_instance.runner, sfx.name, position, volume);
			}
			else
			{
				PlaySFX(sfx, position, volume);
			}
		}

		public static void PlaySFXAsRPC(string sfxName, Vector3 position, float volume)
		{
			RPC_PlaySFX(_instance.runner, sfxName, position, volume);
		}

		[Rpc(RpcSources.All, RpcTargets.All)]
		public static void RPC_PlaySFX(NetworkRunner runner, string sfxResourceName, Vector3 position, float volume)
		{
			RandomSFX sfx = Resources.Load<RandomSFX>(sfxResourceName);
			if (sfx == null)
			{
				Log.Error("Failed to load RandomSFX resource: " + sfxResourceName);
				return;
			}
			AudioSource source = _instance._audioSources.Count == 0 ? CreateAudioSource() : _instance._audioSources.Dequeue();
			PlaySFXInternal(sfx, position, volume, source, true);
		}

		private static void PlaySFXInternal(RandomSFX sfx, Vector3 position, float volume, AudioSource source, bool isPooled)
		{
			if (sfx.audioClips.Count == 0)
			{
				return;
			}
			source.clip = sfx.audioClips[UnityEngine.Random.Range(0, sfx.audioClips.Count)];
			if (source.clip == null)
			{
				if (isPooled)
				{
					_instance._audioSources.Enqueue(source);
				}
				return;
			}
			source.volume = sfx.volume * volume;
			source.pitch = UnityEngine.Random.Range(sfx.pitchRange.x, sfx.pitchRange.y);
			source.spatialBlend = 1f;
			source.reverbZoneMix = 1f;
			source.minDistance = 1f;
			source.maxDistance = sfx.falloffDistance;
			source.transform.position = position;
			source.rolloffMode = sfx.rolloffMode;
			if (isPooled)
			{
				source.mute = false;
				source.loop = false;
				source.Play();
				_instance.StartCoroutine(ReturnAudioSource(source, source.clip.length));
			}
			else
			{
				source.PlayOneShot(source.clip);
			}
		}

		private static IEnumerator ReturnAudioSource(AudioSource a, float delay)
		{
			yield return new WaitForSeconds(delay + 0.01f);
			if (a != null)
			{
				a.clip = null;
				a.mute = true;
				a.transform.parent = _instance.gameObject.transform;
				_instance._audioSources.Enqueue(a);
			}
		}

	}
}
