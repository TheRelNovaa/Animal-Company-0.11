using UnityEngine;

namespace AnimalCompany
{
	public class SetDraftAvatarColorAction : BaseAction
	{
		private Color _color;

		public SetDraftAvatarColorAction(Color color)
		{
			_color = color;
		}

		public override void Execute(AppState state)
		{
			state.user.draftAvatar.primaryColor.SetValue(_color);
		}
	}
}
