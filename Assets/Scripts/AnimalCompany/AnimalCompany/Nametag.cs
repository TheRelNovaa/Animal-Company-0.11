using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	public class Nametag : MonoBehaviour
	{
		[SerializeField]
		private TextMeshPro _tmp;

		public void SetName(string name)
		{
			_tmp.SetText(name);
		}
	}
}
