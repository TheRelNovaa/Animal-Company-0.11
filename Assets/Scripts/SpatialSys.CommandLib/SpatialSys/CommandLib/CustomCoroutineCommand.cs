using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;

namespace SpatialSys.CommandLib
{
	public abstract class CustomCoroutineCommand : CoroutineCommand
	{
		protected CustomCoroutineCommand(string identifier = null)
			: base(identifier)
		{
			_coroutineGenerator = ExecuteAsync;
		}

		public abstract IEnumerator<Command> ExecuteAsync();

		public override string ToString()
		{
			string[] fields = GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
				.Where(p => p.Name != "_coroutineGenerator" && p.Name != "_parentCommand")
				.Select(p =>
				{
					Type type = p.FieldType;
					if (IsSecuritySensitiveField(p))
					{
						return p.Name.TrimStart('_') + "=REDACTED";
					}
					if (type.IsArray)
					{
						if (p.GetValue(this) is Array array)
						{
							string[] items = new string[array.Length];
							for (int i = 0; i < array.Length; i++)
							{
								items[i] = array.GetValue(i).ToString();
							}
							return p.Name.TrimStart('_') + "=[" + string.Join(", ", items) + "]";
						}
						return p.Name.TrimStart('_') + "=null]";
					}
					if (type == typeof(Command))
					{
						Command command = p.GetValue(this) as Command;
						return p.Name.TrimStart('_') + (command != null ? "=" + command.identifier : "=null");
					}
					return string.Format("{0}={1}", p.Name.TrimStart('_'), p.GetValue(this));
				}).ToArray();
			return GetType().Name + (fields.Length != 0 ? "[" + string.Join(", ", fields) + "]" : "");
		}

		public static bool IsSecuritySensitiveField(MemberInfo member)
		{
			string name = member.Name;
			return name.IndexOf("pwd", StringComparison.OrdinalIgnoreCase) >= 0
				|| name.IndexOf("passw", StringComparison.OrdinalIgnoreCase) >= 0
				|| name.IndexOf("auth", StringComparison.OrdinalIgnoreCase) >= 0
				|| name.IndexOf("secret", StringComparison.OrdinalIgnoreCase) >= 0;
		}
	}
}
