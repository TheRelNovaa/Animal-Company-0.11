using TMPro;
using UnityEngine;

namespace AnimalCompany
{
	public class AnimalLabCartEntry : MonoBehaviour
	{
		public TextMeshProUGUI nameText;

		public TextMeshProUGUI costText;

		public Color defaultColor;

		public Color errorColor;

		public void SetColor(bool isError)
		{
			nameText.color = isError ? errorColor : defaultColor;
			costText.color = isError ? errorColor : defaultColor;
		}
	}
}
