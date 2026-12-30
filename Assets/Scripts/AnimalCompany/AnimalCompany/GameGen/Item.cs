using UnityEngine;

namespace AnimalCompany.GameGen
{
	public class Item : MonoBehaviour
	{
		[SerializeField]
		public ItemData _itemData;

		public GrabbableItem grabbableItem;

		public ItemPointSize size;

		public ItemData itemData => _itemData != null ? _itemData : grabbableItem.itemData;

		public int itemValue => itemData.value;

		private void OnDrawGizmos()
		{
			Gizmos.color = new Color(1f, 1f, 1f, 0.1f);
			Gizmos.DrawWireCube(transform.position, size.GetSize());
		}

		private void OnDrawGizmosSelected()
		{
			Gizmos.color = new Color(1f, 1f, 1f, 1f);
			Gizmos.DrawWireCube(transform.position, size.GetSize());
		}
	}
}
