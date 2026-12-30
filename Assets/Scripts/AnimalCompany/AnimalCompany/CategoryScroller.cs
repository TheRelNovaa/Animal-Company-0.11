using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany
{
	[ExecuteAlways]
	public class CategoryScroller : MonoBehaviour
	{
		[Tooltip("Max visible distance of a category")]
		public float visibleDistance = 1f;

		public Vector2 zPositionRange = new Vector2(-1f, 1f);

		public UIScrollWheel scrollWheel;

		public RectTransform content;

		public float scrollSensitivity = 1f;

		public List<CategoryController> categories = new List<CategoryController>();

		private void Awake()
		{
			scrollWheel.onScroll = (Func<float, bool>)Delegate.Combine(scrollWheel.onScroll, new Func<float, bool>(OnTryScroll));
		}

		private bool OnTryScroll(float dist)
		{
			float y = content.anchoredPosition.y;
			float min = content.rect.height * -0.5f;
			float max = content.rect.height * 0.5f;
			y = Mathf.Clamp(y + scrollSensitivity * dist, min, max);
			content.anchoredPosition = new Vector2(content.anchoredPosition.x, y);
			return y != min && y != max;
		}

		private void LateUpdate()
		{
			UpdateCategoryZ();
		}

		private void UpdateCategoryZ()
		{
			foreach (CategoryController category in categories)
			{
				Vector3 localPosition = transform.InverseTransformPoint(category.transform.position);
				float velocity = (localPosition.y - category.lastLocalPosition.y) / Time.deltaTime;
				category.lastLocalPosition = localPosition;
				float t = Mathf.InverseLerp(0f, visibleDistance, Mathf.Abs(localPosition.y));
				category.transform.localPosition = new Vector3(category.transform.localPosition.x, category.transform.localPosition.y, Mathf.Lerp(zPositionRange.x, zPositionRange.y, Mathf.Pow(t, 3f)));
				float angle = Mathf.Lerp(category.transform.localRotation.eulerAngles.z, Mathf.Clamp(velocity * -70f, -40f, 40f), Time.deltaTime * 3f);
				category.transform.localRotation = Quaternion.Euler(Mathf.Clamp(angle, -40f, 40f), 0f, 0f);
				if (Application.isPlaying)
				{
					category.SetAlpha(1f - t);
				}
			}
		}

		public void FocusOnCategory(CategoryController category)
		{
			RectTransform rectTransform = category.GetComponent<RectTransform>();
			content.anchoredPosition = new Vector2(content.anchoredPosition.x, content.rect.height * -0.5f - rectTransform.anchoredPosition.y);
		}

		private void OnDrawGizmosSelected()
		{
			Gizmos.matrix = transform.localToWorldMatrix;
			Gizmos.color = Color.yellow;
			Gizmos.DrawWireCube(Vector3.zero, new Vector3(1f, visibleDistance * 2f, 1f));
		}
	}
}
