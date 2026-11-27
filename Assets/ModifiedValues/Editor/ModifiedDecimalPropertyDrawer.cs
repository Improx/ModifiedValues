// Generated from Dev/Templates/ModifiedPropertyDrawer.template.txt by Tools > ModifiedValues > Generate classes and drawers.
// Don't edit this file: edit the template and regenerate.
using UnityEditor;
using UnityEngine;

namespace ModifiedValues.Editor
{
	[CustomPropertyDrawer(typeof(ModifiedDecimal))]
	public class ModifiedDecimalPropertyDrawer : PropertyDrawer
	{
		private const float _extraTotalHeight = 36;

		/// <summary>
		/// The instance is looked up on every call instead of being cached: Unity reuses one
		/// drawer for all elements of an array or list, and code may replace the field's object.
		/// Null if the instance can't be found or wasn't initialized by a constructor.
		/// </summary>
		private static ModifiedDecimal GetInitializedInstance(SerializedProperty property)
		{
			return PropertyInstance.Get(property) is ModifiedDecimal modValue && modValue.Init ? modValue : null;
		}

		/// <summary>
		/// Calls SetDirty on this property's instance in every selected object (multi-object editing).
		/// </summary>
		private static void SetDirtyOnAllTargets(SerializedProperty property)
		{
			foreach (UnityEngine.Object target in property.serializedObject.targetObjects)
			{
				if (PropertyInstance.Get(property, target) is ModifiedDecimal modValue && modValue.Init)
				{
					modValue.SetDirty();
				}
			}
		}

		// Draw the property inside the given rect
		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
		{
			//Restored after tinting, instead of resetting to white, to respect custom inspector tints.
			Color previousColor = GUI.contentColor;

			ModifiedDecimal modValue = GetInitializedInstance(property);
			if (modValue is null)
			{
				//Unity created an instance bypassing all constructors (e.g. a custom subclass
				//without a parameterless constructor), or the instance couldn't be found.
				position = EditorGUI.PrefixLabel(position, GUIUtility.GetControlID(FocusType.Passive), label);
				GUI.contentColor = new Color(1f, 0.77f, 0.77f);
				EditorGUI.LabelField(position, "Uninitialized.");
				GUI.contentColor = previousColor;
				return;
			}

			//Without this, the inspector would only update if moving mouse inside it:
			InspectorDirtyForwarder.Register(modValue, property.serializedObject.targetObject);

			EditorGUI.BeginProperty(position, label, property);
			Rect fieldRect = position;
			if (Settings.ShouldShowLatestValue)
			{
				fieldRect.height -= _extraTotalHeight;
			}
			if (property.FindPropertyRelative("_usingSavedBaseValue").boolValue)
			{
				//Using saved base value
				EditorGUI.BeginChangeCheck();
				EditorGUI.PropertyField(fieldRect, property.FindPropertyRelative("_savedBaseValue"), label);
				if (EditorGUI.EndChangeCheck())
				{
					//Unity writes the field directly, bypassing BaseValue's setter, so mark dirty
					//ourselves: BecameDirty, ValueChanged and dependents are notified right away.
					property.serializedObject.ApplyModifiedProperties();
					SetDirtyOnAllTargets(property);
				}
			}
			else
			{
				//Using base value getter
				fieldRect = EditorGUI.PrefixLabel(fieldRect, GUIUtility.GetControlID(FocusType.Passive), label);
				GUI.contentColor = new Color(0.7f, 0.77f, 1f);
				if (GUI.Button(fieldRect, new GUIContent("Base value getter: " + modValue.BaseValue, "Click to use saved base value instead.")))
				{
					modValue.UseSavedBaseValue();
				}
				GUI.contentColor = previousColor;
			}

			//Show current value
			if (Settings.ShouldShowLatestValue)
			{
				GUI.contentColor = new Color(0.68f, 0.68f, 0.68f);
				EditorGUI.LabelField(position, "     Current value: " + modValue.Value.ToString());
				GUI.contentColor = previousColor;
			}

			EditorGUI.EndProperty();
		}

		public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
		{
			bool initialized = GetInitializedInstance(property) is not null;
			return base.GetPropertyHeight(property, label) + (Settings.ShouldShowLatestValue && initialized ? _extraTotalHeight : 0);
		}
	}
}
