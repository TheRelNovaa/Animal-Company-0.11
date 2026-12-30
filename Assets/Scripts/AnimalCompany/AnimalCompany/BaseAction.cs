using System.Linq;
using System;
using System.Reflection;

namespace AnimalCompany
{
	public abstract class BaseAction
	{
		public virtual bool silent { get; set; }

		public virtual BaseAction SetSilent(bool silent = true)
		{
			this.silent = silent;
			return this;
		}

		public abstract void Execute(AppState state);

		public override string ToString()
		{
			Type type = GetType();
			string[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic).Select(p =>
			{
				Type fieldType = p.FieldType;
				string fieldName = p.Name.TrimStart('_');
				if (IsSecuritySensitiveField(p))
				{
					return fieldName + "=REDACTED";
				}
				if (!fieldType.IsArray)
				{
					return string.Format("{0}={1}", fieldName, p.GetValue(this));
				}
				if (p.GetValue(this) is Array array)
				{
					string[] values = new string[array.Length];
					for (int i = 0; i < array.Length; i++)
					{
						values[i] = array.GetValue(i)?.ToString();
					}
					return fieldName + "=[" + string.Join(", ", values) + "]";
				}
				return fieldName + "=null";
			}).ToArray();
			string typeName = GetTypeNameStripped(type);
			return fields.Length == 0 ? typeName : typeName + "[" + string.Join(", ", fields) + "]";
		}

		public static bool IsSecuritySensitiveField(MemberInfo member)
		{
			string name = member.Name;
			return name.IndexOf("pwd", StringComparison.OrdinalIgnoreCase) >= 0
				|| name.IndexOf("passw", StringComparison.OrdinalIgnoreCase) >= 0
				|| name.IndexOf("auth", StringComparison.OrdinalIgnoreCase) >= 0
				|| name.IndexOf("secret", StringComparison.OrdinalIgnoreCase) >= 0;
		}

		public static string GetTypeNameStripped(Type type)
		{
			string fullName = type.FullName;
			return fullName.StartsWith("AnimalCompany.") ? fullName.Substring("AnimalCompany.".Length) : fullName;
		}
	}
}
