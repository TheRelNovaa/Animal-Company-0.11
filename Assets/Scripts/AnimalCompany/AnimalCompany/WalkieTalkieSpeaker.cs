using System;
using Photon.Voice;
using Photon.Voice.Unity;
using UnityEngine;

namespace AnimalCompany
{
	[DisallowMultipleComponent]
	[RequireComponent(typeof(AudioSource))]
	public class WalkieTalkieSpeaker : VoiceComponent
	{
		protected IAudioOut<float> audioOutput;

		[SerializeField]
		protected AudioOutDelayControl.PlayDelayConfig playDelayConfig = AudioOutDelayControl.PlayDelayConfig.Default;

		[SerializeField]
		protected bool restartOnDeviceChange = true;

		private int restartPlaybackPending;

		public bool IsPlaying => audioOutput != null && audioOutput.IsPlaying;

		public int Lag => audioOutput == null ? 0 : audioOutput.Lag;

		public Action<WalkieTalkieSpeaker> OnRemoteVoiceRemoveAction { get; set; }

		public RemoteVoiceLink RemoteVoice { get; private set; }

		public bool IsLinked => RemoteVoice != null;

		public AudioOutDelayControl.PlayDelayConfig PlayDelayConfig
		{
			get
			{
				return playDelayConfig;
			}
			set
			{
				if (playDelayConfig.Low != value.Low || playDelayConfig.High != value.High || playDelayConfig.Max != value.Max)
				{
					playDelayConfig = value;
					RestartPlayback();
				}
			}
		}

		public int PlayDelay
		{
			get
			{
				return playDelayConfig.Low;
			}
			set
			{
				AudioOutDelayControl.PlayDelayConfig config = playDelayConfig;
				config.Delay = value;
				if (!config.Equals(playDelayConfig))
				{
					playDelayConfig = config;
					RestartPlayback();
				}
			}
		}

		public bool RestartOnDeviceChange
		{
			get
			{
				return restartOnDeviceChange;
			}
			set
			{
				restartOnDeviceChange = value;
				AudioSettings.OnAudioConfigurationChanged -= AudioConfigurationChangeHandler;
				if (restartOnDeviceChange)
				{
					AudioSettings.OnAudioConfigurationChanged += AudioConfigurationChangeHandler;
				}
			}
		}

		protected override void Awake()
		{
			base.Awake();
			RestartOnDeviceChange = restartOnDeviceChange;
		}

		private void AudioConfigurationChangeHandler(bool deviceWasChanged)
		{
			Logger.Log(Photon.Voice.LogLevel.Info, "Audio configuration changed. Restarting.");
			RestartPlayback();
		}

		private void Initialize()
		{
			Logger.Log(Photon.Voice.LogLevel.Info, "Initializing.");
			audioOutput = CreateAudioOut();
			Logger.Log(Photon.Voice.LogLevel.Info, "Initialized.");
		}

		protected virtual IAudioOut<float> CreateAudioOut()
		{
			return new UnityAudioOut(GetComponent<AudioSource>(), playDelayConfig, Logger, string.Empty, true);
		}

		public bool Link(RemoteVoiceLink stream)
		{
			if (IsLinked)
			{
				Logger.Log(Photon.Voice.LogLevel.Warning, "Speaker already linked to {0}, cancelled linking to {1}", RemoteVoice, stream);
				return false;
			}
			if (stream.VoiceInfo.Channels <= 0)
			{
				Logger.Log(Photon.Voice.LogLevel.Error, "Received voice info channels is not expected (<= 0), cancelled linking to {0}", stream);
				return false;
			}
			Logger.Log(Photon.Voice.LogLevel.Info, "Link {0}", stream);
			stream.RemoteVoiceRemoved += OnRemoteVoiceRemove;
			stream.FloatFrameDecoded += OnAudioFrame;
			RemoteVoice = stream;
			Initialize();
			return StartPlayback();
		}

		private void OnRemoteVoiceRemove()
		{
			Logger.Log(Photon.Voice.LogLevel.Info, "OnRemoteVoiceRemove {0}", RemoteVoice);
			StopPlayback();
			OnRemoteVoiceRemoveAction?.Invoke(this);
			Unlink();
		}

		private void OnAudioFrame(FrameOut<float> frame)
		{
			if (audioOutput != null)
			{
				audioOutput.Push(frame.Buf);
				if (frame.EndOfStream)
				{
					audioOutput.Flush();
				}
			}
		}

		public bool StartPlayback()
		{
			if (RemoteVoice == null)
			{
				Logger.Log(Photon.Voice.LogLevel.Warning, "Cannot start playback because speaker is not linked");
				return false;
			}
			if (audioOutput == null)
			{
				Logger.Log(Photon.Voice.LogLevel.Warning, "Cannot start playback because not initialized yet");
				return false;
			}
			VoiceInfo voiceInfo = RemoteVoice.VoiceInfo;
			audioOutput.Start(voiceInfo.SamplingRate, voiceInfo.Channels, voiceInfo.FrameDurationSamples);
			Logger.Log(Photon.Voice.LogLevel.Info, "Speaker started playback: {0}, delay {1}", voiceInfo, playDelayConfig);
			return true;
		}

		protected virtual void OnDestroy()
		{
			Logger.Log(Photon.Voice.LogLevel.Info, "OnDestroy");
			StopPlayback();
			Unlink();
			AudioSettings.OnAudioConfigurationChanged -= AudioConfigurationChangeHandler;
		}

		public void StopPlayback()
		{
			Logger.Log(Photon.Voice.LogLevel.Info, "StopPlayback");
			if (audioOutput != null)
			{
				audioOutput.Stop();
				audioOutput = null;
			}
		}

		public void Unlink()
		{
			if (RemoteVoice != null)
			{
				RemoteVoice.FloatFrameDecoded -= OnAudioFrame;
				RemoteVoice.RemoteVoiceRemoved -= OnRemoteVoiceRemove;
				RemoteVoice = null;
			}
		}

		protected void Update()
		{
			if (System.Threading.Interlocked.Exchange(ref restartPlaybackPending, 0) != 0)
			{
				Logger.Log(Photon.Voice.LogLevel.Info, "Restarting playback");
				StopPlayback();
				Initialize();
				StartPlayback();
			}
			if (audioOutput != null)
			{
				audioOutput.Service();
			}
		}

		public void RestartPlayback()
		{
			restartPlaybackPending = 1;
		}
	}
}
