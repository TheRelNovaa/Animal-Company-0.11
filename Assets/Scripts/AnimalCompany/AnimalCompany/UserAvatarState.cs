using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using AnimalCompany.API;
using SpatialSys.ObservableState;
using UnityEngine;

namespace AnimalCompany
{
	public class UserAvatarState : StateObject
	{
		public StatePrimitive<DateTime> dataUpdatedAt { get; private set; }

		public StatePrimitive<Color> primaryColor { get; private set; }

		public StatePrimitive<string> head { get; private set; }

		public StatePrimitive<string> eyeLeft { get; private set; }

		public StatePrimitive<string> eyeRight { get; private set; }

		public StatePrimitive<string> torso { get; private set; }

		public StatePrimitive<string> armLeft { get; private set; }

		public StatePrimitive<string> armRight { get; private set; }

		public StatePrimitive<string> butt { get; private set; }

		public StatePrimitive<string> tail { get; private set; }

		public StateList<StatePrimitive<string>> accessories { get; private set; }

		public IEnumerable<string> itemIDs
		{
			get
			{
				foreach (StatePrimitive<string> part in new[] { head, eyeLeft, eyeRight, torso, armLeft, armRight, butt, tail })
				{
					if (!string.IsNullOrEmpty(part.value))
					{
						yield return part.value;
					}
				}
				foreach (StatePrimitive<string> accessory in accessories)
				{
					if (!string.IsNullOrEmpty(accessory.value))
					{
						yield return accessory.value;
					}
				}
			}
		}

		public void FromApiModel(ApiUserAvatar apiModel, string userID)
		{
			dataUpdatedAt.value = DateTime.Now;
			if (ColorUtility.TryParseHtmlString("#" + apiModel.primaryColor, out Color color))
			{
				primaryColor.value = color;
			}
			else
			{
				UnityEngine.Random.State randomState = UnityEngine.Random.state;
				UnityEngine.Random.InitState(userID.GetHashCode());
				primaryColor.value = new Color(UnityEngine.Random.value, UnityEngine.Random.value, UnityEngine.Random.value, 1f);
				UnityEngine.Random.state = randomState;
			}
			head.value = apiModel.head;
			eyeLeft.value = apiModel.eyeLeft;
			eyeRight.value = apiModel.eyeRight;
			torso.value = apiModel.torso;
			armLeft.value = apiModel.armLeft;
			armRight.value = apiModel.armRight;
			butt.value = apiModel.butt;
			tail.value = apiModel.tail;
			accessories.AssignValues(apiModel.accessories);
		}

		public ApiUserAvatar ToApiModel()
		{
			return new ApiUserAvatar
			{
				primaryColor = ColorUtility.ToHtmlStringRGB(primaryColor.value),
				head = head.value,
				eyeLeft = eyeLeft.value,
				eyeRight = eyeRight.value,
				torso = torso.value,
				armLeft = armLeft.value,
				armRight = armRight.value,
				butt = butt.value,
				tail = tail.value,
				accessories = accessories.Select(x => x.value).ToArray()
			};
		}

		public StatePrimitive<string> GetStateFromPartType(ApiAvatarItemType partType)
		{
			switch (partType)
			{
				case ApiAvatarItemType.BodyPart_Head:
					return head;
				case ApiAvatarItemType.BodyPart_Eye:
					return eyeLeft;
				case ApiAvatarItemType.BodyPart_Torso:
					return torso;
				case ApiAvatarItemType.BodyPart_ArmLeft:
					return armLeft;
				case ApiAvatarItemType.BodyPart_ArmRight:
					return armRight;
				case ApiAvatarItemType.BodyPart_Butt:
					return butt;
				case ApiAvatarItemType.BodyPart_Tail:
					return tail;
				default:
					return null;
			}
		}
	}
}
