using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace ModifiedValues

{
	/// <summary>
	/// A handy collection of Modifiers, where you can Attach and Detach
	/// all of them at once.
	/// An example use case is a buff that has multiple Modifiers.
	/// Note: if a Modifier is in a ModifierGroup, it does not automatically
	/// mean that it is Attached to a ModifiedValue, or Active.
	/// </summary>
	public class ModifierGroup : ICollection<Modifier>
	{
		/// <summary>
		/// Contained Modifiers in the order they were added. Attach() attaches them in this order,
		/// which decides the application order of Modifiers with equal Layer, Priority and Order.
		/// </summary>
		protected List<Modifier> _modifiers = new List<Modifier>();
		private readonly HashSet<Modifier> _modifierSet = new HashSet<Modifier>();
		private IReadOnlyList<Modifier> _modifiersSnapshot = null;
		/// <summary>
		/// Contained Modifiers in the order they were added. A cached read-only snapshot: it doesn't
		/// change later, and the same object is returned until the group changes.
		/// </summary>
		public IReadOnlyList<Modifier> Modifiers => _modifiersSnapshot ??= Array.AsReadOnly(_modifiers.ToArray());
		/// <summary>
		/// Contained Modifiers that are Active, in the order they were added. A cached read-only
		/// snapshot like <see cref="Modifiers"/>: the same object is returned until the group or a
		/// contained Modifier's Active changes.
		/// </summary>
		public IReadOnlyList<Modifier> ActiveModifiers
		{
			get { RefreshActiveSnapshots(); return _activeSnapshot; }
		}

		/// <summary>
		/// Contained Modifiers that are not Active, in the order they were added. A cached read-only
		/// snapshot like <see cref="ActiveModifiers"/>.
		/// </summary>
		public IReadOnlyList<Modifier> InactiveModifiers
		{
			get { RefreshActiveSnapshots(); return _inactiveSnapshot; }
		}

		private ReadOnlyCollectionWithArray _activeSnapshot = null;
		private ReadOnlyCollectionWithArray _inactiveSnapshot = null;

		/// <summary>
		/// A read-only snapshot that keeps its backing array, for checking without allocating.
		/// </summary>
		private sealed class ReadOnlyCollectionWithArray : System.Collections.ObjectModel.ReadOnlyCollection<Modifier>
		{
			public readonly Modifier[] Array;
			public ReadOnlyCollectionWithArray(Modifier[] array) : base(array) { Array = array; }
		}

		/// <summary>
		/// A group doesn't subscribe to its Modifiers' events (that would let a Modifier keep a
		/// dropped group alive), so instead the cached snapshots are checked against the current
		/// Active flags: one pass without allocating, and rebuilt only if something differs.
		/// </summary>
		private void RefreshActiveSnapshots()
		{
			if (_activeSnapshot != null && SnapshotsMatch()) return;
			int activeCount = 0;
			foreach (Modifier mod in _modifiers) if (mod.Active) activeCount++;
			var active = new Modifier[activeCount];
			var inactive = new Modifier[_modifiers.Count - activeCount];
			int a = 0, i = 0;
			foreach (Modifier mod in _modifiers)
			{
				if (mod.Active) active[a++] = mod;
				else inactive[i++] = mod;
			}
			_activeSnapshot = new ReadOnlyCollectionWithArray(active);
			_inactiveSnapshot = new ReadOnlyCollectionWithArray(inactive);
		}

		private bool SnapshotsMatch()
		{
			Modifier[] active = _activeSnapshot.Array;
			Modifier[] inactive = _inactiveSnapshot.Array;
			if (active.Length + inactive.Length != _modifiers.Count) return false;
			int a = 0, i = 0;
			foreach (Modifier mod in _modifiers)
			{
				if (mod.Active)
				{
					if (a >= active.Length || !ReferenceEquals(active[a++], mod)) return false;
				}
				else
				{
					if (i >= inactive.Length || !ReferenceEquals(inactive[i++], mod)) return false;
				}
			}
			return true;
		}
		public bool IsEmpty => _modifiers.Count == 0;

		/// <summary>
		/// Number of Modifiers in this group.
		/// </summary>
		public int Count => _modifiers.Count;

		bool ICollection<Modifier>.IsReadOnly => false;

		/// <summary>
		/// Adds the Modifier at the end of this group. Does nothing if it's already in the group
		/// (duplicates not allowed). Doesn't attach it to anything.
		/// </summary>
		public void Add(Modifier mod)
		{
			if (mod == null) throw new ArgumentNullException(nameof(mod));
			if (_modifierSet.Add(mod))
			{
				//Duplicates not allowed
				_modifiers.Add(mod);
				_modifiersSnapshot = null;
			}
		}

		public static ModifierGroup operator +(ModifierGroup group, Modifier mod)
		{
			group.Add(mod);
			return group;
		}

		public static ModifierGroup operator -(ModifierGroup group, Modifier mod)
		{
			//If modifier is not in group, will do nothing
			group.Remove(mod);
			return group;
		}

		/// <summary>
		/// Removes the Modifier from this group, without detaching it from anything.
		/// Returns false if it wasn't in the group.
		/// </summary>
		public bool Remove(Modifier mod)
		{
			if (mod == null || !_modifierSet.Remove(mod)) return false;
			_modifiers.Remove(mod);
			_modifiersSnapshot = null;
			return true;
		}

		public bool Contains(Modifier mod) => mod != null && _modifierSet.Contains(mod);

		/// <summary>
		/// Copies the Modifiers into <paramref name="array"/> starting at <paramref name="arrayIndex"/>, in the order they were added.
		/// </summary>
		public void CopyTo(Modifier[] array, int arrayIndex) => _modifiers.CopyTo(array, arrayIndex);

		/// <summary>
		/// Do something for each Modifier inside this group.
		/// </summary>
		/// <param name="action"></param>
		public void ForEach(Action<Modifier> action)
		{
			foreach (Modifier mod in Modifiers) action(mod);
		}

		/// <summary>
		/// Enables foreach-statements and LINQ for ModifierGroup, in the order Modifiers were added.
		/// Iterates a snapshot, so adding or removing Modifiers while iterating is safe.
		/// </summary>
		/// <returns></returns>
		public IEnumerator<Modifier> GetEnumerator()
		{
			return Modifiers.GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		/// <summary>
		/// Sets all contained Modifiers as Active.
		/// </summary>
		public void SetActive()
		{
			foreach (var mod in _modifiers)
			{
				mod.Active = true;
			}
		}

		/// <summary>
		/// Sets all contained Modifiers as not Active.
		/// </summary>
		public void SetInactive()
		{
			foreach (var mod in _modifiers)
			{
				mod.Active = false;
			}
		}

		/// <summary>
		/// Attach each contained Modifier to <paramref name="modvalue"/>.
		/// Throws (and attaches nothing) if any Modifier's value type doesn't match
		/// <paramref name="modvalue"/> (ArgumentException) or its dependencies would
		/// create a circular dependency (CircularDependencyException).
		/// </summary>
		/// <param name="modValue"></param>
		public void Attach(ModifiedValue modValue)
		{
			foreach (var mod in _modifiers)
			{
				modValue.ThrowIfCannotAttach(mod);
				modValue.ThrowIfModifierCreatesCycle(mod);
			}
			foreach (var mod in _modifiers)
			{
				modValue.Attach(mod);
			}
		}

		/// <summary>
		/// Detach each contained Modifier from <paramref name="modvalue"/>.
		/// </summary>
		/// <param name="modValue"></param>
		public void Detach(ModifiedValue modValue)
		{
			foreach (var mod in _modifiers)
			{
				modValue.Detach(mod);
			}
		}

		/// <summary>
		/// Detach each contained Modifier from all its ModifiedValues.
		/// </summary>
		public void DetachFromAll()
		{
			foreach (var mod in _modifiers)
			{
				mod.DetachFromAll();
			}
		}

		/// <summary>
		/// Clears all Modifiers from this collection, but don't Detach them
		/// </summary>
		public void Clear()
		{
			_modifiers.Clear();
			_modifierSet.Clear();
			_modifiersSnapshot = null;
		}

		/// <summary>
		/// Clears all Modifiers from this collection
		/// and detaches them from all ModifiedValues
		/// </summary>
		public void ClearAndDetach()
		{
			foreach (var mod in _modifiers)
			{
				mod.DetachFromAll();
			}
			Clear();
		}

		/// <summary>
		/// For each Modifier in this collection that matches the condition,
		/// detach it from all its ModifiedValues and remove it from this collection.
		/// </summary>
		public void RemoveAndDetachWhere(Func<Modifier, bool> condition)
		{
			//Iterating a copy, so removing from _modifiers while iterating is safe.
			foreach (var mod in _modifiers.ToArray())
			{
				if (condition(mod))
				{
					mod.DetachFromAll();
					_modifierSet.Remove(mod);
					_modifiers.Remove(mod);
					_modifiersSnapshot = null;
				}
			}
		}

		/// <summary>
		/// For each Modifier in this collection that matches the condition,
		/// detach it from all its ModifiedValues.
		/// </summary>
		public void DetachWhere(Func<Modifier, bool> condition)
		{
			//Iterating a copy, in case a BecameDirty handler triggered by detaching changes this group.
			foreach (var mod in _modifiers.ToArray())
			{
				if (condition(mod))
				{
					mod.DetachFromAll();
				}
			}
		}

	}
}