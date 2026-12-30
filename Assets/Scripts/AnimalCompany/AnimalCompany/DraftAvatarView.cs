using AnimalCompany.AvatarSystem;
using SpatialSys.ObservableState;
using UnityEngine;

namespace AnimalCompany
{
	public class DraftAvatarView : MonoBehaviour
	{
		public AvatarView draftAvatarView;

		public AvatarArmature draftArmature;

		private AvatarArmature _localAramatureCache;

		private AvatarArmature _localArmature
		{
			get
			{
				if (_localAramatureCache == null)
				{
					_localAramatureCache = PlayerController.instance?.playerView?.avatarView?.armature;
				}
				return _localAramatureCache;
			}
		}

		private void OnEnable()
		{
			App.RegisterObserver(OnDraftAvatarChanged, App.state.user.draftAvatar);
		}

		private void OnDisable()
		{
			App.DeregisterObserver(OnDraftAvatarChanged);
		}

		private void OnDraftAvatarChanged(StateChangedEventArgs args)
		{
			draftAvatarView.UpdateAvatar(App.state.user.draftAvatar);
			draftAvatarView.SetColor(App.state.user.draftAvatar.primaryColor);
		}

		private void Update()
		{
			if (_localArmature == null)
			{
				Log.Warning(LogChannel.Player, "Local player armature is null");
				return;
			}
			for (int i = 0; i < _localArmature.bones.Length; i++)
			{
				Transform bone = draftArmature.bones[i];
				bone.localPosition = _localArmature.bones[i].localPosition;
				bone.localRotation = _localArmature.bones[i].localRotation;
				bone.localScale = _localArmature.bones[i].localScale;
			}
		}
	}
}
