using UnityEngine;

namespace AnimalCompany
{
	public class AnimalLabScaleOnEnable : MonoBehaviour
	{
		private int _tweenID;

		private void OnEnable()
		{
			LeanTween.cancel(_tweenID);
			transform.localScale = Vector3.zero;
			_tweenID = LeanTween.value(0f, 1f, 0.85f)
				.setEaseOutBack()
				.setOnUpdate((float val) => transform.localScale = new Vector3(val, val, val))
				.setOnComplete(() => transform.localScale = Vector3.one)
				.id;
		}
	}
}
