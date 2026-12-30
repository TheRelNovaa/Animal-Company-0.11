using System;
using System.Collections.Generic;
using System.Text;
using SimpleJSON;

namespace SpatialSys.ObservableState
{
	public static class TypeScriptInterfaceGenerator
	{
		private static readonly int NEWLINE_LENGTH;

		private const int SPACES_PER_TAB = 2;

		private static readonly Type _IStateObjectType;

		private static readonly Type _StatePrimitiveType;

		private static readonly Type _StatePrimitiveSetType;

		private static readonly Type _StatePrimitiveArrayType;

		private static readonly Type _StateObjectType;

		private static readonly Type _StateListType;

		private static readonly Type _StateDictionaryType;

		private static readonly HashSet<Type> _ignoredAttributeTypes;

		public static void Generate(string fileIntro, string outputDirectory, string typesFilename, string keyPathsFilename, string emptyStateFilename, Type[] types, IStateObject emptyState)
		{
			// not recovered
		}

		public static void GenerateClassInterfaces(string fileIntro, string outputPath, Type[] types, Type exportAttribute)
		{
			// not recovered
		}

		private static void GenerateInternal(ref StringBuilder builder, Type type, string keyPath, bool isStateDictionary, HashSet<string> generatedInterfaceNames, HashSet<string> generatedEnumNames, List<string> generatedKeyPaths)
		{
			// not recovered
		}

		private static bool IsStateObject(Type? type)
		{
			// not recovered
			return false;
		}

		private static void GenerateEnumInternal(ref StringBuilder builder, Type root)
		{
			// not recovered
		}

		private static string TypeNameToTS(string cSharpName)
		{
			// not recovered
			return null;
		}

		private static string PrimitiveTypeToTS(Type type, bool usedForKey = false)
		{
			// not recovered
			return null;
		}

		private static string GenericTypeToTS(Type type, out Type? genericArgument0, out Type? genericArgument1)
		{
			// not recovered
			genericArgument0 = null;
			genericArgument1 = null;
			return null;
		}

		private static void GenerateEmptyState(ref StringBuilder builder, string typesFilename, List<string> generatedKeyPaths, IStateObject emptyState)
		{
			// not recovered
		}

		private static void GenerateKeyPaths(ref StringBuilder builder, string typeName, List<string> generatedKeyPaths)
		{
			// not recovered
		}

		private static void GenerateUnityTypes(ref StringBuilder builder)
		{
			// not recovered
		}

		private static void GenerateCustomPrimitiveTypes(ref StringBuilder builder)
		{
			// not recovered
		}

		private static string TypeNameFromNonPolymer(Type type)
		{
			// not recovered
			return null;
		}

		private static void GenerateClassInterface(StringBuilder builder, Type type, Type exportAttribute)
		{
			// not recovered
		}

		private static JSONNode ReplaceNullsWithEmptyString(JSONNode node)
		{
			// not recovered
			return null;
		}
	}
}
