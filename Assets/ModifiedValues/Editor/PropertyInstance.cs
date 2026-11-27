using System;
using System.Collections;
using System.Globalization;
using System.Reflection;
using UnityEditor;

namespace ModifiedValues.Editor
{
	/// <summary>
	/// Finds the actual object a SerializedProperty refers to, by following its property path
	/// with reflection. Handles fields nested in [Serializable] classes, arrays and lists
	/// (paths like "items.Array.data[2].speed"), and private fields declared in base classes.
	/// </summary>
	internal static class PropertyInstance
	{
		private const BindingFlags FieldFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

		/// <summary>
		/// The object at <paramref name="property"/>'s path in its (first) target object,
		/// or null if it can't be resolved (e.g. a null element).
		/// </summary>
		public static object Get(SerializedProperty property) => Get(property, property.serializedObject.targetObject);

		/// <summary>
		/// The object at <paramref name="property"/>'s path in <paramref name="targetObject"/>
		/// (e.g. one of serializedObject.targetObjects when editing several objects at once),
		/// or null if it can't be resolved.
		/// </summary>
		public static object Get(SerializedProperty property, UnityEngine.Object targetObject)
		{
			object obj = targetObject;
			//"list.Array.data[2]" -> "list[2]"
			string path = property.propertyPath.Replace(".Array.data[", "[");
			foreach (string element in path.Split('.'))
			{
				if (obj == null) return null;
				int bracket = element.IndexOf('[');
				if (bracket < 0)
				{
					obj = GetField(obj, element);
					continue;
				}
				obj = GetField(obj, element.Substring(0, bracket));
				//An element can index several times, e.g. "grid[1][2]".
				while (bracket >= 0)
				{
					int close = element.IndexOf(']', bracket);
					int index = int.Parse(element.Substring(bracket + 1, close - bracket - 1), CultureInfo.InvariantCulture);
					obj = obj is IList list && index < list.Count ? list[index] : null;
					bracket = element.IndexOf('[', close);
				}
			}
			return obj;
		}

		private static object GetField(object obj, string name)
		{
			if (obj == null) return null;
			for (Type type = obj.GetType(); type != null; type = type.BaseType)
			{
				FieldInfo info = type.GetField(name, FieldFlags);
				if (info != null) return info.GetValue(obj);
			}
			return null;
		}
	}
}
