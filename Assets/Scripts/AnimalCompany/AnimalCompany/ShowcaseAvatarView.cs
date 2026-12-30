using SpatialSys.ObservableState;
using AnimalCompany.AvatarSystem;
using UnityEngine;

namespace AnimalCompany
{
	public class ShowcaseAvatarView : MonoBehaviour
	{
		public Color primaryColor = Color.white;

		[Space]
		public string head;

		public string eyeLeft;

		public string eyeRight;

		public string torso;

		public string armLeft;

		public string armRight;

		public string butt;

		public string tail;

		[Space]
		public string[] accessories;

		[Space]
		public AvatarView avatarView;

		private void Awake()
		{
			TempStateRoot<UserAvatarState> root = new TempStateRoot<UserAvatarState>();
			root.state.primaryColor.value = primaryColor;
			root.state.head.value = head;
			root.state.eyeLeft.value = eyeLeft;
			root.state.eyeRight.value = eyeRight;
			root.state.torso.value = torso;
			root.state.armLeft.value = armLeft;
			root.state.armRight.value = armRight;
			root.state.butt.value = butt;
			root.state.tail.value = tail;
			root.state.accessories.AssignValues(accessories);
			avatarView.UpdateAvatar(root.state);
			avatarView.SetColor(primaryColor);
		}
	}
}
