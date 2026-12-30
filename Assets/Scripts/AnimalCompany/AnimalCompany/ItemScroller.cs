using System.Linq;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimalCompany
{
	[ExecuteAlways]
	public class ItemScroller : MonoBehaviour
	{
		public float visibleDistance = 2f;

		public float fullScaleDistance = 1f;

		public Vector2 zPositionRange = new Vector2(-1f, 1f);

		public Vector2 rotationRange = new Vector2(40f, -40f);

		public UIScrollWheel scrollWheel;

		public RectTransform content;

		public float scrollSensitivity = 1f;

		public List<ItemController> items = new List<ItemController>();

		private void Update()
		{
			UpdateItemScale();
			UpdateItemZAndRotation();
		}

		private void Awake()
		{
			scrollWheel.onScroll = (Func<float, bool>)Delegate.Combine(scrollWheel.onScroll, new Func<float, bool>(OnTryScroll));
		}

		public void ResetScroll()
		{
			content.ForceUpdateRectTransforms();
			content.anchoredPosition = new Vector2(-5f, content.anchoredPosition.y);
		}

		private bool OnTryScroll(float dist)
		{
			float x = content.anchoredPosition.x;
			float min = Mathf.Min(-content.rect.width, -5f);
			x = Mathf.Clamp(x + scrollSensitivity * dist, min, 0f);
			content.anchoredPosition = new Vector2(x, content.anchoredPosition.y);
			return x != min && x != 0f;
		}

		private void UpdateItemScale()
		{
			foreach (ItemController item in items)
			{
				float distance = Mathf.Abs(transform.InverseTransformPoint(item.transform.position).x);
				float t = Mathf.InverseLerp(fullScaleDistance, visibleDistance, distance);
				item.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0f, Mathf.Pow(t, 3f));
			}
		}

		private void UpdateItemZAndRotation()
		{
			foreach (ItemController item in items)
			{
				float x = transform.InverseTransformPoint(item.transform.position).x;
				float rotationT = Mathf.InverseLerp(-visibleDistance, visibleDistance, x);
				float positionT = Mathf.InverseLerp(0f, visibleDistance, Mathf.Abs(x));
				item.transform.localPosition = new Vector3(item.transform.localPosition.x, item.transform.localPosition.y, Mathf.Lerp(zPositionRange.x, zPositionRange.y, Mathf.Pow(positionT, 3f)));
				item.transform.localRotation = Quaternion.Euler(0f, Mathf.Lerp(rotationRange.x, rotationRange.y, rotationT), 0f);
			}
		}

		private void OnDrawGizmosSelected()
		{
			Gizmos.matrix = transform.localToWorldMatrix;
			Gizmos.color = Color.red;
			Gizmos.DrawWireCube(Vector3.zero, new Vector3(visibleDistance * 2f, 1f, 1f));
			Gizmos.color = Color.green;
			Gizmos.DrawWireCube(Vector3.zero, new Vector3(fullScaleDistance * 2f, 1f, 1f));
		}
	}
}
