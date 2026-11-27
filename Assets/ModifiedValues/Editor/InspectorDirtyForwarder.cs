using System;
using System.Runtime.CompilerServices;
using UnityEditor;

namespace ModifiedValues.Editor
{
	/// <summary>
	/// Forwards ModifiedValue.BecameDirty to EditorUtility.SetDirty on the owning
	/// UnityEngine.Object, so the inspector repaints when a value changes.
	/// Property drawers are recreated every time an object is selected, so each
	/// ModifiedValue is subscribed at most once, with a single static handler
	/// (no closure keeping old drawers alive).
	/// </summary>
	internal static class InspectorDirtyForwarder
	{
		private static readonly ConditionalWeakTable<ModifiedValue, UnityEngine.Object> _targets = new();

		public static void Register(ModifiedValue modValue, UnityEngine.Object targetObject)
		{
			//Drawers call this on every repaint, so do nothing if it's already registered.
			if (_targets.TryGetValue(modValue, out UnityEngine.Object current) && ReferenceEquals(current, targetObject))
				return;
			_targets.Remove(modValue);
			_targets.Add(modValue, targetObject);
			//Removing first makes this idempotent: a ModifiedValue never has the handler twice.
			modValue.BecameDirty -= OnBecameDirty;
			modValue.BecameDirty += OnBecameDirty;
		}

		private static void OnBecameDirty(object sender, EventArgs e)
		{
			if (sender is not ModifiedValue modValue)
				return;
			if (!_targets.TryGetValue(modValue, out UnityEngine.Object targetObject) || targetObject == null)
			{
				//Target was destroyed; stop listening.
				modValue.BecameDirty -= OnBecameDirty;
				return;
			}
			EditorUtility.SetDirty(targetObject);
		}
	}
}
