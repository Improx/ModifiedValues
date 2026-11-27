using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ModifiedValues
{
	public abstract class ModifiedValue : IDisposable
	{
		/// <summary>
		/// True once a constructor has run. All built-in ModifiedValue types have a parameterless
		/// constructor, which Unity's serializer calls, so this is always true for them. It can
		/// only be false for an object created without any constructor (e.g. a custom subclass
		/// without a parameterless constructor, created by Unity's serializer).
		/// </summary>
		public bool Init { get; protected set; } = false;

		/// <summary>
		/// Every time we check what Value is, we recalculate the value no matter
		/// whether IsDirty is true or not.
		/// This may be useful if Modifier operations are not pure functions and have
		/// external dependencies that may change (not recommended). If you use, non-pure
		/// Modifier operations, we recommend you call SetDirty() every time an external
		/// dependency has changed. If you don't want to keep track of all the external
		/// dependencies, you can just set UpdateEveryTime = true.
		/// The downside is lower performance.
		/// </summary>
		[HideInInspector] public bool UpdateEveryTime = false;
		public bool IsDirty { get; protected set; } = true;
		public event EventHandler<EventArgs> BecameDirty;
		/// <summary>
		/// Attached Modifiers, each with its attach sequence number. Modifiers whose
		/// Layer, Priority and Order are all equal are applied in attach order
		/// (lower sequence number first). Re-attaching gives a new, higher number.
		/// </summary>
		protected Dictionary<Modifier, long> _modifiers = new();
		private long _nextAttachSequence = 0;

		/// <summary>
		/// Active Modifiers sorted in application order: Layer ascending, Priority descending,
		/// Order ascending, attach sequence ascending. Null when it needs rebuilding.
		/// A new array is built on every rebuild (never mutated), so a calculation that is
		/// iterating an old one is not affected by modifiers changing mid-calculation.
		/// </summary>
		private Modifier[] _sortedActiveModifiers = null;

		//Cached read-only snapshots, null when they need rebuilding. A rebuild always creates
		//new ones (never mutates), so a list you got earlier stays unchanged: it's safe to keep
		//iterating it while attaching or detaching.
		private IReadOnlyList<Modifier> _modifiersSnapshot = null;
		private IReadOnlyList<Modifier> _activeModifiersSnapshot = null;
		private IReadOnlyList<Modifier> _inactiveModifiersSnapshot = null;
		private IReadOnlyList<ModifiedValue> _dependenciesSnapshot = null;

		/// <summary>
		/// All attached Modifiers, in attach order.
		/// A read-only snapshot: it doesn't change when modifiers are attached or detached later.
		/// The same object is returned until something changes, so reading this doesn't allocate.
		/// </summary>
		public IReadOnlyList<Modifier> Modifiers => _modifiersSnapshot ??= Array.AsReadOnly(_modifiers.OrderBy(kv => kv.Value).Select(kv => kv.Key).ToArray());

		/// <summary>
		/// Attached Modifiers that are Active, in attach order. A cached read-only snapshot like <see cref="Modifiers"/>.
		/// </summary>
		public IReadOnlyList<Modifier> ActiveModifiers => _activeModifiersSnapshot ??= Array.AsReadOnly(Modifiers.Where(m => m.Active).ToArray());

		/// <summary>
		/// Attached Modifiers that are not Active, in attach order. A cached read-only snapshot like <see cref="Modifiers"/>.
		/// </summary>
		public IReadOnlyList<Modifier> InactiveModifiers => _inactiveModifiersSnapshot ??= Array.AsReadOnly(Modifiers.Where(m => !m.Active).ToArray());

		private void InvalidateModifierCaches(bool modifierSetChanged)
		{
			_sortedActiveModifiers = null;
			_activeModifiersSnapshot = null;
			_inactiveModifiersSnapshot = null;
			if (modifierSetChanged) _modifiersSnapshot = null;
		}

		/// <summary>
		/// Active attached Modifiers sorted in the order they are applied in.
		/// Cached; rebuilt only after attach/detach or a Modifier change.
		/// </summary>
		protected Modifier[] SortedActiveModifiers
		{
			get
			{
				if (_sortedActiveModifiers == null)
				{
					var list = new List<Modifier>(_modifiers.Count);
					foreach (Modifier mod in _modifiers.Keys)
					{
						if (mod.Active) list.Add(mod);
					}
					Modifier[] sorted = list.ToArray();
					Array.Sort(sorted, CompareAttached);
					_sortedActiveModifiers = sorted;
				}
				return _sortedActiveModifiers;
			}
		}

		private int CompareAttached(Modifier a, Modifier b)
		{
			int c = CompareIgnoringSequence(a, b);
			return c != 0 ? c : _modifiers[a].CompareTo(_modifiers[b]);
		}

		/// <summary>
		/// Application order without the attach-sequence tie-break.
		/// </summary>
		protected static int CompareIgnoringSequence(Modifier a, Modifier b)
		{
			int c = a.Layer.CompareTo(b.Layer);
			if (c != 0) return c;
			c = b.Priority.CompareTo(a.Priority); //Higher priority first
			if (c != 0) return c;
			return a.Order.CompareTo(b.Order);
		}

		/// <summary>
		/// The attach sequence number of an attached Modifier, or -1 if not attached.
		/// </summary>
		protected long GetAttachSequence(Modifier mod) => _modifiers.TryGetValue(mod, out long seq) ? seq : -1;

		/// <summary>
		/// The sequence number the next attached Modifier would get.
		/// </summary>
		protected long NextAttachSequence => _nextAttachSequence;
		/// <summary>
		/// Reference count per dependency: one for a manual AddDependency, plus one per
		/// attached Modifier that declares it. Subscribed to BecameDirty while count > 0.
		/// </summary>
		private Dictionary<ModifiedValue, int> _dependencyRefCounts = new();
		private HashSet<ModifiedValue> _manualDependencies = new();

		/// <summary>
		/// All current dependencies: the ones added with AddDependency and the ones
		/// declared by attached Modifiers (e.g. *Dynamic modifiers).
		/// A cached read-only snapshot like <see cref="Modifiers"/>.
		/// </summary>
		public IReadOnlyList<ModifiedValue> Dependencies => _dependenciesSnapshot ??= Array.AsReadOnly(_dependencyRefCounts.Keys.ToArray());

		/// <summary>
		/// Incremented by every change that can affect Value. A calculation compares it
		/// before and after, so a change made during the calculation (e.g. an operation
		/// attaching a Modifier) keeps this dirty instead of being lost.
		/// </summary>
		private long _changeVersion = 0;
		private protected long ChangeVersion => _changeVersion;

		/// <summary>
		/// How deep reads of Value are currently nested on this object (> 0 while Value is
		/// being read, including calculating).
		/// </summary>
		private protected int _valueReadDepth = 0;

		/// <summary>
		/// Starts a calculation; pass the result to EndCalculation.
		/// </summary>
		private protected long BeginCalculation() => _changeVersion;

		/// <summary>
		/// Ends a calculation successfully: stays dirty only if something changed during it.
		/// </summary>
		private protected void EndCalculation(long versionAtStart)
		{
			IsDirty = _changeVersion != versionAtStart;
		}

		public void SetDirty()
		{
			MarkDirty(true);
		}

		private void MarkDirty(bool countsAsChange)
		{
			if (countsAsChange) _changeVersion++;
			IsDirty = true;
			BecameDirty?.Invoke(this, EventArgs.Empty);
			OnBecameDirty();
		}

		/// <summary>
		/// Called after this became dirty and BecameDirty was raised.
		/// </summary>
		private protected virtual void OnBecameDirty() { }

		/// <summary>
		/// Add another ModifiefValue as a dependency.
		/// When the dependency becomes dirty, this becomes dirty as well.
		/// Useful when the base value getter of this ModifiedValue uses another
		/// ModifiedValue in its formula. Value will be calculated correctly on inquiry
		/// because on every Value inquiry, the base value is compared to the previous one.
		/// However, sometimes we need to know that the value is changed immediately, for
		/// example in UI.
		/// Dependencies of attached Modifiers (e.g. *Dynamic modifiers) are tracked
		/// automatically and don't need to be added here.
		/// Returns false if dependency was already added with this method.
		/// </summary>
		/// <param name="dependency"></param>
		/// <returns></returns>
		public bool AddDependency(ModifiedValue dependency)
		{
			if (dependency == null) throw new ArgumentNullException(nameof(dependency));
			if (_manualDependencies.Contains(dependency)) return false;
			ThrowIfCreatesCycle(dependency);
			_manualDependencies.Add(dependency);
			AcquireDependency(dependency);
			return true;
		}

		/// <summary>
		/// True if this ModifiedValue depends on <paramref name="other"/>, directly or
		/// through other ModifiedValues (via AddDependency or attached Modifiers' dependencies).
		/// </summary>
		/// <param name="other"></param>
		/// <returns></returns>
		public bool DependsOn(ModifiedValue other)
		{
			if (other == null) return false;
			//Fast path, common when attaching *Dynamic modifiers: nothing to walk.
			if (_dependencyRefCounts.Count == 0) return false;
			//Reused buffers instead of allocating on every check (called on every attach of a
			//modifier with dependencies and every AddDependency). The walk runs no user code,
			//so it can't re-enter; per thread, so values on different threads don't share them.
			HashSet<ModifiedValue> visited = _dependsOnVisited ??= new HashSet<ModifiedValue>();
			Stack<ModifiedValue> stack = _dependsOnStack ??= new Stack<ModifiedValue>();
			try
			{
				stack.Push(this);
				while (stack.Count > 0)
				{
					ModifiedValue current = stack.Pop();
					foreach (ModifiedValue dependency in current._dependencyRefCounts.Keys)
					{
						if (dependency == other) return true;
						if (visited.Add(dependency)) stack.Push(dependency);
					}
				}
				return false;
			}
			finally
			{
				//Don't keep references to ModifiedValues alive.
				visited.Clear();
				stack.Clear();
			}
		}

		[ThreadStatic] private static HashSet<ModifiedValue> _dependsOnVisited;
		[ThreadStatic] private static Stack<ModifiedValue> _dependsOnStack;

		/// <summary>
		/// Throws CircularDependencyException if making this depend on <paramref name="dependency"/>
		/// would create a cycle.
		/// </summary>
		/// <param name="dependency"></param>
		internal void ThrowIfModifierCreatesCycle(Modifier mod)
		{
			//Indexed loops over Dependencies: foreach through IReadOnlyList allocates an enumerator.
			IReadOnlyList<ModifiedValue> dependencies = mod.Dependencies;
			for (int i = 0; i < dependencies.Count; i++)
			{
				ThrowIfCreatesCycle(dependencies[i]);
			}
		}

		internal void ThrowIfCreatesCycle(ModifiedValue dependency)
		{
			if (dependency == this)
			{
				throw new CircularDependencyException($"A {GetType().Name} cannot depend on itself.");
			}
			if (dependency.DependsOn(this))
			{
				throw new CircularDependencyException($"Circular dependency: the {dependency.GetType().Name} being added as a dependency already depends on this {GetType().Name}.");
			}
		}

		/// <summary>
		/// Removes a dependency added with AddDependency.
		/// Dependencies declared by attached Modifiers stay until those Modifiers are detached.
		/// Returns false if dependency wasn't added with AddDependency.
		/// </summary>
		/// <param name="dependency"></param>
		/// <returns></returns>
		public bool RemoveDependency(ModifiedValue dependency)
		{
			if (!_manualDependencies.Remove(dependency)) return false;
			ReleaseDependency(dependency);
			return true;
		}

		/// <summary>
		/// Removes all dependencies added with AddDependency.
		/// Dependencies declared by attached Modifiers stay until those Modifiers are detached.
		/// Returns the number of dependencies removed.
		/// </summary>
		/// <returns></returns>
		public int RemoveAllDependencies()
		{
			int count = _manualDependencies.Count;
			foreach (ModifiedValue dependency in _manualDependencies)
			{
				ReleaseDependency(dependency);
			}
			_manualDependencies.Clear();
			return count;
		}

		internal void AcquireDependency(ModifiedValue dependency)
		{
			_dependencyRefCounts.TryGetValue(dependency, out int count);
			_dependencyRefCounts[dependency] = count + 1;
			if (count == 0)
			{
				_dependenciesSnapshot = null;
				dependency.BecameDirty += DependencyBecameDirtyEventHandler;
			}
		}

		internal void ReleaseDependency(ModifiedValue dependency)
		{
			if (!_dependencyRefCounts.TryGetValue(dependency, out int count)) return;
			if (count <= 1)
			{
				_dependencyRefCounts.Remove(dependency);
				_dependenciesSnapshot = null;
				dependency.BecameDirty -= DependencyBecameDirtyEventHandler;
			}
			else
			{
				_dependencyRefCounts[dependency] = count - 1;
			}
		}

		private void DependencyBecameDirtyEventHandler(object sender, EventArgs e)
		{
			//If the dependency became dirty while its Value is being read, it noticed a change
			//lazily (e.g. its base value getter changed) and is about to return the fresh value
			//to whoever reads it, which may be our own ongoing calculation. Still propagate,
			//but don't count it as a change made during our calculation, or we'd stay dirty
			//after already having used the fresh value.
			bool dependencyIsBeingRead = sender is ModifiedValue dependency && dependency._valueReadDepth > 0;
			MarkDirty(!dependencyIsBeingRead);
		}

		/// <summary>
		/// Called by an attached Modifier when one of its properties changed.
		/// </summary>
		internal void OnModifierChanged(Modifier mod)
		{
			//It may have been detached by a BecameDirty handler while the Modifier was notifying
			//its attached values (it iterates a snapshot).
			if (!_modifiers.ContainsKey(mod)) return;
			//Active, Layer, Priority or Order may have changed, so the sorted order and
			//the active/inactive lists may too.
			InvalidateModifierCaches(false);
			SetDirty();
		}

		/// <summary>
		/// Whether a Modifier of this type can be attached to this ModifiedValue
		/// (a ModifiedValue&lt;T&gt; only accepts Modifier&lt;T&gt;).
		/// </summary>
		/// <param name="mod"></param>
		/// <returns></returns>
		public virtual bool CanAttach(Modifier mod) => mod != null;

		internal void ThrowIfCannotAttach(Modifier mod)
		{
			if (mod == null) throw new ArgumentNullException(nameof(mod));
			if (!CanAttach(mod))
			{
				throw new ArgumentException($"Cannot attach {mod.GetType().Name} to {GetType().Name}: the Modifier's value type doesn't match.", nameof(mod));
			}
		}

		/// <summary>
		/// Returns true if modifier was attached.
		/// Returns false if this modifier object was already attached
		/// (duplicates not allowed)
		/// Throws ArgumentException if the Modifier's value type doesn't match (see CanAttach).
		/// </summary>
		/// <param name="mod"></param>
		/// <returns></returns>
		public bool Attach(Modifier mod)
		{
			ThrowIfCannotAttach(mod);
			if (_modifiers.ContainsKey(mod))
			{
				return false;
			}
			ThrowIfModifierCreatesCycle(mod);
			_modifiers.Add(mod, _nextAttachSequence++);
			InvalidateModifierCaches(true);
			mod.AddAttachedTo(this);
			IReadOnlyList<ModifiedValue> dependencies = mod.Dependencies;
			for (int i = 0; i < dependencies.Count; i++)
			{
				AcquireDependency(dependencies[i]);
			}
			SetDirty();
			return true;
		}

		/// <summary>
		/// Returns true if the Modifier was found and detached.
		/// </summary>
		/// <param name="mod"></param>
		/// <returns></returns>
		public bool Detach(Modifier mod)
		{
			bool detached = mod != null && _modifiers.Remove(mod);
			if (detached)
			{
				InvalidateModifierCaches(true);
				mod.RemoveAttachedTo(this);
				IReadOnlyList<ModifiedValue> dependencies = mod.Dependencies;
				for (int i = 0; i < dependencies.Count; i++)
				{
					ReleaseDependency(dependencies[i]);
				}
				SetDirty();
			}
			return detached;
		}

		/// <summary>
		/// Detaches all Modifiers and removes all dependencies (both the ones added with
		/// AddDependency and the ones declared by attached Modifiers).
		/// Call this when you're done with a ModifiedValue that depends on a longer-lived one
		/// (e.g. an enemy's stat using AddDynamic(globalDifficulty)): the dependency's BecameDirty
		/// event holds a reference to every dependent, keeping it from being garbage collected.
		/// Similarly, an attached Modifier holds a reference to the ModifiedValue through its events.
		/// ModifiedValues that depend on this one are not affected and keep working.
		/// This ModifiedValue stays usable afterwards (it's left with just its base value),
		/// and calling Dispose again does nothing.
		/// </summary>
		public void Dispose()
		{
			DetachAll();
			RemoveAllDependencies();
		}

		/// <summary>
		/// Returns true if had at least one modifier that was detached.
		/// </summary>
		/// <returns></returns>
		public bool DetachAll()
		{
			return DetachWhere(m => true);
		}

		/// <summary>
		/// Returns true if detached at least one modifier.
		/// </summary>
		/// <param name="condition"></param>
		/// <returns></returns>
		public bool DetachWhere(Func<Modifier, bool> condition)
		{
			bool detachedAtLeastOne = false;
			//Modifiers is a copy, so Detach can remove from _modifiers while we iterate it.
			foreach (Modifier mod in Modifiers)
			{
				if (condition(mod))
				{
					if (Detach(mod))
					{
						detachedAtLeastOne = true;
					}
				}
			}
			return detachedAtLeastOne;
		}

	}

	[Serializable]
	public class ModifiedValue<T> : ModifiedValue
	{
		[SerializeField] private T _savedBaseValue;

		/// <summary>
		/// True while the base value is the saved one (not a BaseValueGetter). The custom
		/// property drawer also reads this via serialization (FindPropertyRelative).
		/// </summary>
		[SerializeField][HideInInspector] private bool _usingSavedBaseValue = true;
		private Func<T> _baseValueGetter = () => default;
		public Func<T> BaseValueGetter
		{
			get
			{
				return _baseValueGetter;
			}
			set
			{
				_baseValueGetter = value;
				_usingSavedBaseValue = false;
				SetDirty();
			}
		}

		public T BaseValue
		{
			get
			{
				//Read the saved value directly instead of through the () => _savedBaseValue
				//delegate: Value reads the base value on every read, even when not dirty.
				return _usingSavedBaseValue ? _savedBaseValue : _baseValueGetter();
			}
			set
			{
				_savedBaseValue = value;
				_usingSavedBaseValue = true;
				_baseValueGetter = () => _savedBaseValue;
				SetDirty();
			}
		}

		[SerializeField][HideInInspector] private T _prevBaseValue;
		[SerializeField][HideInInspector] private T _value;
		/// <summary>
		/// How many times reading Value may nest inside itself (e.g. a BecameDirty handler
		/// reading Value while Value is being calculated) before it is considered endless
		/// recursion and a CircularDependencyException is thrown.
		/// </summary>
		private const int MaxValueReentrancy = 32;

		public T Value
		{
			get
			{
				T value = GetValueCore();
				if (_valueChanged != null && _valueReadDepth == 0)
				{
					//Only the outermost read reports, once the calculation is complete.
					//Passes the value just calculated, so it isn't calculated (and the base
					//value getter called) a second time.
					NotifyValueChangedIfNeeded(value, true);
					value = _value;
				}
				return value;
			}
		}

		private EventHandler<ValueChangedEventArgs<T>> _valueChanged;
		private T _lastReportedValue;
		private bool _notifyingValueChanged = false;

		/// <summary>
		/// Raised when Value changes, with the old and new value. Opt-in: while nobody is
		/// subscribed, Value stays lazy and nothing extra happens. While subscribed, this
		/// ModifiedValue recalculates right away whenever it becomes dirty (attach/detach,
		/// Modifier changes, BaseValue changes, dependencies becoming dirty, SetDirty), and
		/// raises this if the result differs (EqualityComparer&lt;T&gt;.Default) from the last reported value.
		/// Changes nobody is notified about (e.g. a BaseValueGetter's external source changing
		/// without SetDirty) are reported the next time Value is read.
		/// Each change is reported separately, e.g. attaching a ModifierGroup of 3 modifiers can
		/// raise this up to 3 times. Handlers may change things; the resulting changes are reported too.
		/// </summary>
		public event EventHandler<ValueChangedEventArgs<T>> ValueChanged
		{
			add
			{
				if (_valueChanged == null)
				{
					//Start tracking from the current value.
					_lastReportedValue = GetValueCore();
				}
				_valueChanged += value;
			}
			remove
			{
				_valueChanged -= value;
			}
		}

		private protected override void OnBecameDirty()
		{
			//Recalculate eagerly only for subscribers, and not in the middle of our own
			//calculation (the outermost Value read reports when it's done).
			if (_valueChanged != null && _valueReadDepth == 0)
			{
				NotifyValueChangedIfNeeded(default, false);
			}
		}

		/// <summary>
		/// <paramref name="value"/> is the value just calculated by the caller if
		/// <paramref name="haveValue"/> is true, which saves calculating it again.
		/// </summary>
		private void NotifyValueChangedIfNeeded(T value, bool haveValue)
		{
			//Changes made by handlers are reported by the loop below, not by nested calls.
			if (_notifyingValueChanged) return;
			_notifyingValueChanged = true;
			try
			{
				for (int i = 0; i < MaxValueReentrancy; i++)
				{
					if (!haveValue) value = GetValueCore();
					haveValue = false;
					//Something may have changed during the calculation (e.g. an operation
					//attaching a Modifier), leaving it dirty: settle before reporting.
					for (int settle = 0; IsDirty && !UpdateEveryTime && settle < MaxValueReentrancy; settle++)
					{
						value = GetValueCore();
					}
					if (_valueChanged == null || EqualityComparer<T>.Default.Equals(value, _lastReportedValue)) return;
					T oldValue = _lastReportedValue;
					_lastReportedValue = value;
					long versionBeforeHandlers = ChangeVersion;
					_valueChanged.Invoke(this, new ValueChangedEventArgs<T>(oldValue, value));
					//Nothing changed during the handlers: no need to calculate again to check.
					//(Unnotified changes, e.g. a getter's external source, are reported on the next read.)
					if (!UpdateEveryTime && !IsDirty && ChangeVersion == versionBeforeHandlers) return;
				}
				throw new CircularDependencyException($"ValueChanged handlers of this {GetType().Name} keep changing its Value.");
			}
			finally
			{
				_notifyingValueChanged = false;
			}
		}

		private T GetValueCore()
		{
			if (_valueReadDepth >= MaxValueReentrancy)
			{
				throw new CircularDependencyException($"Circular dependency: calculating the Value of this {GetType().Name} recursively reads its own Value (e.g. its BaseValueGetter or a Modifier operation reads it, directly or through other values).");
			}
			_valueReadDepth++;
			try
			{
				T baseValue = BaseValue;
				if (!EqualityComparer<T>.Default.Equals(baseValue, _prevBaseValue))
				{
					//Base value has changed since last time we checked for Value
					//This is useful if using a BaseValueGetter function that
					//has an external dependency.
					_prevBaseValue = baseValue;
					SetDirty();
				}
				if (IsDirty || UpdateEveryTime)
				{
					UpdateValue(baseValue);
				}
				return _value;
			}
			finally
			{
				_valueReadDepth--;
			}
		}
		public T DirtyValue => _value;

		public override bool CanAttach(Modifier mod) => mod is Modifier<T>;

		/// <summary>
		/// Creates one with default(T) as the base value. Unity's serializer calls this when it
		/// creates a serialized field that wasn't assigned in code, so the object is fully
		/// initialized (and then gets its saved base value from the inspector).
		/// </summary>
		public ModifiedValue() : this(default(T)) { }

		public ModifiedValue(T baseValue, bool updateEveryTime = false)
		{
			_savedBaseValue = baseValue;
			_usingSavedBaseValue = true;
			_baseValueGetter = () => _savedBaseValue;
			_value = BaseValueGetter();
			_prevBaseValue = _value;
			UpdateEveryTime = updateEveryTime;
			Init = true;
		}

		public ModifiedValue(Func<T> baseValueGetter, bool updateEveryTime = false)
		{
			_baseValueGetter = baseValueGetter;
			_usingSavedBaseValue = false;
			_value = BaseValueGetter();
			_prevBaseValue = _value;
			UpdateEveryTime = updateEveryTime;
			Init = true;
		}

		public ModifiedValue(Func<T> baseValueGetter, ModifiedValue dependency, bool updateEveryTime = false) : this(baseValueGetter, updateEveryTime)
		{
			AddDependency(dependency);
		}

		/// <summary>
		/// A shorthand for creating a Modifier with the same parameters
		/// and attaching it to this ModifiedValue.
		/// </summary>
		/// <param name="operation"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <param name="order"></param>
		/// <returns></returns>
		public Modifier<T> Modify(Func<T, T, T, T> operation, int priority = 0, int layer = 0, int order = 0)
		{
			Modifier<T> mod = Modifier<T>.New(operation, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<T> ModifyFromBase(Func<T, T> operationFromBase, int priority = 0, int layer = 0, int order = 0)
		{
			Modifier<T> mod = Modifier<T>.NewFromBase(operationFromBase, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<T> ModifyFromLayerStart(Func<T, T> operationFromLayerStart, int priority = 0, int layer = 0, int order = 0)
		{
			Modifier<T> mod = Modifier<T>.NewFromLayerStart(operationFromLayerStart, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<T> ModifyFromLatest(Func<T, T> operationFromLatest, int priority = 0, int layer = 0, int order = 0)
		{
			Modifier<T> mod = Modifier<T>.NewFromLatest(operationFromLatest, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<T> ModifyFromBaseAndLayerStart(Func<T, T, T> operationFromBaseAndLayerStart, int priority = 0, int layer = 0, int order = 0)
		{
			Modifier<T> mod = Modifier<T>.NewFromBaseAndLayerStart(operationFromBaseAndLayerStart, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<T> ModifyFromBaseAndLatest(Func<T, T, T> operationFromBaseAndLatest, int priority = 0, int layer = 0, int order = 0)
		{
			Modifier<T> mod = Modifier<T>.NewFromBaseAndLatest(operationFromBaseAndLatest, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<T> ModifyFromLayerStartAndLatest(Func<T, T, T> operationFromLayerStartAndLatest, int priority = 0, int layer = 0, int order = 0)
		{
			Modifier<T> mod = Modifier<T>.NewFromLayerStartAndLatest(operationFromLayerStartAndLatest, priority, layer, order);
			Attach(mod);
			return mod;
		}

		/// <summary>
		/// Value up to and including <see cref="upToLayer">.
		/// <paramref name="sortedActiveModifiers"/> must be active Modifiers sorted in
		/// application order (see SortedActiveModifiers). The base value is read once by the
		/// caller and passed in, so every Modifier sees the same base value.
		/// </summary>
		/// <param name="sortedActiveModifiers"></param>
		/// <param name="baseValue"></param>
		/// <param name="upToLayer"></param>
		/// <returns></returns>
		private static T CalculateValue(Modifier<T>[] sortedActiveModifiers, T baseValue, int upToLayer = int.MaxValue)
		{
			T currentValue = baseValue;
			int i = 0;
			int count = sortedActiveModifiers.Length;
			while (i < count)
			{
				//First Modifier of a layer has the layer's highest priority (sorted descending).
				Modifier<T> first = sortedActiveModifiers[i];
				int layer = first.Layer;
				if (layer > upToLayer) break;
				int highestPrio = first.Priority;
				T layerStartValue = currentValue;
				for (; i < count && sortedActiveModifiers[i].Layer == layer; i++)
				{
					Modifier<T> mod = sortedActiveModifiers[i];
					//Only Modifiers with the layer's highest priority have effect.
					if (mod.Priority != highestPrio) continue;
					currentValue = mod.Operation(baseValue, layerStartValue, currentValue);
				}
			}
			return currentValue;
		}

		//Typed copy of SortedActiveModifiers, so a calculation doesn't cast every Modifier.
		//Rebuilt only when the base class rebuilds its (never mutated) array.
		private Modifier[] _typedSortedSource = null;
		private Modifier<T>[] _typedSorted = Array.Empty<Modifier<T>>();

		private Modifier<T>[] SortedActiveTypedModifiers
		{
			get
			{
				Modifier[] sorted = SortedActiveModifiers;
				if (!ReferenceEquals(sorted, _typedSortedSource))
				{
					//Attach only accepts Modifier<T> (CanAttach), so every cast succeeds.
					var typed = new Modifier<T>[sorted.Length];
					for (int i = 0; i < sorted.Length; i++) typed[i] = (Modifier<T>)sorted[i];
					_typedSorted = typed;
					_typedSortedSource = sorted;
				}
				return _typedSorted;
			}
		}

		private void UpdateValue(T baseValue)
		{
			//IsDirty stays true during the calculation, so a nested read of Value (e.g. an
			//operation reading its own Value) recalculates and hits the reentrancy limit
			//instead of silently getting a stale value. If it throws, IsDirty stays true.
			long version = BeginCalculation();
			_value = CalculateValue(SortedActiveTypedModifiers, baseValue);
			EndCalculation(version);
		}

		/// <summary>
		/// Value up to and including <see cref="upToLayer">
		/// </summary>
		/// <param name="upToLayer"></param>
		/// <returns></returns>
		public T ValueUpToLayer(int upToLayer)
		{
			return CalculateValue(SortedActiveTypedModifiers, BaseValue, upToLayer);
		}

		#region Preview methods

		/// <summary>
		/// Previews the final value if this collection of modifiers were attached
		/// and another were detached.
		/// Just like in regular final value calculation, modifier will not have effect if it is not Active
		/// and a duplicate modifier object would not be attached if it already exists.
		/// </summary>
		/// <param name="attachModifiers"></param>
		/// <param name="detachModifiers"></param>
		/// <returns></returns>
		public T PreviewValue(IEnumerable<Modifier> attachModifiers, IEnumerable<Modifier> detachModifiers)
		{
			foreach (Modifier mod in attachModifiers)
			{
				ThrowIfCannotAttach(mod);
			}
			var detach = new HashSet<Modifier>(detachModifiers);
			//Sequence numbers: attached Modifiers keep theirs, previewed ones get the numbers
			//they would get if attached now, in the given order.
			var sequences = new Dictionary<Modifier, long>();
			foreach (Modifier mod in SortedActiveModifiers)
			{
				if (!detach.Contains(mod)) sequences[mod] = GetAttachSequence(mod);
			}
			long nextSequence = NextAttachSequence;
			foreach (Modifier mod in attachModifiers)
			{
				if (!mod.Active || detach.Contains(mod) || GetAttachSequence(mod) >= 0 || sequences.ContainsKey(mod)) continue;
				sequences[mod] = nextSequence++;
			}
			//Attached and previewed Modifiers are all Modifier<T> (CanAttach, checked above).
			Modifier<T>[] sorted = new Modifier<T>[sequences.Count];
			int index = 0;
			foreach (Modifier mod in sequences.Keys) sorted[index++] = (Modifier<T>)mod;
			Array.Sort(sorted, (a, b) =>
			{
				int c = CompareIgnoringSequence(a, b);
				return c != 0 ? c : sequences[a].CompareTo(sequences[b]);
			});
			return CalculateValue(sorted, BaseValue);
		}

		/// <summary>
		/// Previews the final value if this collection of modifiers were attached.
		/// Just like in regular final value calculation, modifier will not have effect if it is not Active
		/// and a duplicate modifier object would not be attached if it already exists.
		/// </summary>
		/// <param name="attachModifiers"></param>
		/// <returns></returns>
		public T PreviewValue(IEnumerable<Modifier> attachModifiers)
		{
			return PreviewValue(attachModifiers, new List<Modifier>());
		}

		/// <summary>
		/// Previews the final value if this collection of existing modifiers were detached.
		/// </summary>
		/// <param name="detachModifiers"></param>
		/// <returns></returns>
		public T PreviewValueDetach(IEnumerable<Modifier> detachModifiers)
		{
			return PreviewValue(new List<Modifier>(), detachModifiers);
		}

		/// <summary>
		/// Previews the final value if this modifier group were attached.
		/// Just like in regular final value calculation, modifier will not have effect if it is not Active
		/// and a duplicate modifier object would not be attached if it already exists.
		/// </summary>
		/// <param name="attachModifierGroup"></param>
		/// <returns></returns>
		public T PreviewValue(ModifierGroup attachModifierGroup)
		{
			return PreviewValue(attachModifierGroup.Modifiers);
		}

		/// <summary>
		/// Previews the final value if this modifier group were attached
		/// and another were detached.
		/// Just like in regular final value calculation, modifier will not have effect if it is not Active
		/// and a duplicate modifier object would not be attached if it already exists.
		/// </summary>
		/// <param name="attachModifierGroup"></param>
		/// <param name="detachModifierGroup"></param>
		/// <returns></returns>
		public T PreviewValue(ModifierGroup attachModifierGroup, ModifierGroup detachModifierGroup)
		{
			return PreviewValue(attachModifierGroup.Modifiers, detachModifierGroup.Modifiers);
		}

		/// <summary>
		/// Previews the final value if this modifier group were detached.
		/// </summary>
		/// <param name="detachModifierGroup"></param>
		/// <returns></returns>
		public T PreviewValueDetach(ModifierGroup detachModifierGroup)
		{
			return PreviewValueDetach(detachModifierGroup.Modifiers);
		}

		/// <summary>
		/// Previews the final value if this modifier were attached.
		/// Just like in regular final value calculation, modifier will not have effect if it is not Active
		/// and a duplicate modifier object would not be attached if it already exists.
		/// </summary>
		/// <param name="attachModifier"></param>
		/// <returns></returns>
		public T PreviewValue(Modifier attachModifier)
		{
			return PreviewValue(new List<Modifier>() { attachModifier });
		}

		/// <summary>
		/// Previews the final value if this existing modifier were detached.
		/// </summary>
		/// <param name="detachModifier"></param>
		/// <returns></returns>
		public T PreviewValueDetach(Modifier detachModifier)
		{
			return PreviewValueDetach(new List<Modifier>() { detachModifier });
		}

		/// <summary>
		/// Previews the final value if this modifier were attached
		/// and another existing modifier detached.
		/// Just like in regular final value calculation, modifier will not have effect if it is not Active
		/// and a duplicate modifier object would not be attached if it already exists.
		/// </summary>
		/// <param name="attachModifier"></param>
		/// <param name="detachModifier"></param>
		/// <returns></returns>
		public T PreviewValue(Modifier attachModifier, Modifier detachModifier)
		{
			return PreviewValue(new List<Modifier>() { attachModifier }, new List<Modifier>() { detachModifier });
		}

		#endregion

		public static implicit operator T(ModifiedValue<T> m) => m.Value;
		public static implicit operator ModifiedValue<T>(T baseValue) => new ModifiedValue<T>(baseValue);

		public override string ToString()
		{
			T value = Value;
			return value == null ? null : value.ToString();
		}

		/// <summary>
		/// Stops using BaseValueGetter and goes back to the saved base value
		/// (the one last set with BaseValue or in the inspector), keeping it intact.
		/// </summary>
		public void UseSavedBaseValue()
		{
			_usingSavedBaseValue = true;
			_baseValueGetter = () => _savedBaseValue;
			SetDirty();
		}

		public static Modifier<T> TemplateSet(T other, int priority = 0, int layer = 0, int order = DefaultOrders.Set)
		{
			return Modifier<T>.New((_, _, _) => other, priority, layer, order);
		}

		public Modifier<T> Set(T other, int priority = 0, int layer = 0, int order = DefaultOrders.Set)
		{
			var mod = TemplateSet(other, priority, layer, order);
			Attach(mod);
			return mod;
		}
		public static Modifier<T> TemplateSetDynamic(ModifiedValue<T> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Set)
		{
			var mod = Modifier<T>.New((_, _, _) => amountDynamic, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<T> SetDynamic(ModifiedValue<T> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Set)
		{
			var mod = TemplateSetDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

	}
}
