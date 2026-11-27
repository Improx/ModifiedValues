using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ModifiedValues
{
	public abstract class ModifiedValue
	{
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
		protected HashSet<Modifier> _modifiers = new();
		public IReadOnlyList<Modifier> Modifiers => _modifiers.ToList().AsReadOnly();

		public IReadOnlyList<Modifier> ActiveModifiers => _modifiers.Where(m => m.Active).ToList().AsReadOnly();
		public IReadOnlyList<Modifier> InactiveModifiers => _modifiers.Where(m => !m.Active).ToList().AsReadOnly();
		/// <summary>
		/// Reference count per dependency: one for a manual AddDependency, plus one per
		/// attached Modifier that declares it. Subscribed to BecameDirty while count > 0.
		/// </summary>
		private Dictionary<ModifiedValue, int> _dependencyRefCounts = new();
		private HashSet<ModifiedValue> _manualDependencies = new();

		/// <summary>
		/// All current dependencies: the ones added with AddDependency and the ones
		/// declared by attached Modifiers (e.g. *Dynamic modifiers).
		/// </summary>
		public IReadOnlyList<ModifiedValue> Dependencies => _dependencyRefCounts.Keys.ToList().AsReadOnly();

		public void SetDirty()
		{
			IsDirty = true;
			BecameDirty?.Invoke(this, EventArgs.Empty);
		}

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
			var visited = new HashSet<ModifiedValue>();
			var stack = new Stack<ModifiedValue>();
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

		/// <summary>
		/// Throws CircularDependencyException if making this depend on <paramref name="dependency"/>
		/// would create a cycle.
		/// </summary>
		/// <param name="dependency"></param>
		internal void ThrowIfModifierCreatesCycle(Modifier mod)
		{
			foreach (ModifiedValue dependency in mod.Dependencies)
			{
				ThrowIfCreatesCycle(dependency);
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
				dependency.BecameDirty += ModifierChangedEventHandler;
			}
		}

		internal void ReleaseDependency(ModifiedValue dependency)
		{
			if (!_dependencyRefCounts.TryGetValue(dependency, out int count)) return;
			if (count <= 1)
			{
				_dependencyRefCounts.Remove(dependency);
				dependency.BecameDirty -= ModifierChangedEventHandler;
			}
			else
			{
				_dependencyRefCounts[dependency] = count - 1;
			}
		}

		private void ModifierChangedEventHandler(object sender, EventArgs e)
		{
			SetDirty();
		}

		private void DetachingModifierEventHandler(object sender, EventArgs e)
		{
			Detach((Modifier)sender);
		}

		private void ProbingAttachedModValuesEventHandler(object sender, Modifier.ProbingAttachedModValuesEventArgs e)
		{
			e.ModValues.Add(this);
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
			if (_modifiers.Contains(mod))
			{
				return false;
			}
			ThrowIfModifierCreatesCycle(mod);
			_modifiers.Add(mod);
			mod.Changed += ModifierChangedEventHandler;
			mod.DetachingFromAll += DetachingModifierEventHandler;
			mod.ProbingAttachedModValues += ProbingAttachedModValuesEventHandler;
			foreach (ModifiedValue dependency in mod.Dependencies)
			{
				AcquireDependency(dependency);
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
			bool detached = _modifiers.Remove(mod);
			if (detached)
			{
				mod.Changed -= ModifierChangedEventHandler;
				mod.DetachingFromAll -= DetachingModifierEventHandler;
				mod.ProbingAttachedModValues -= ProbingAttachedModValuesEventHandler;
				foreach (ModifiedValue dependency in mod.Dependencies)
				{
					ReleaseDependency(dependency);
				}
				SetDirty();
			}
			return detached;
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
			foreach (Modifier mod in _modifiers.Reverse())
			{
				//Reverse() copies _modifiers into a buffer before yielding anything,
				//so Detach can remove from _modifiers while we iterate the copy.
				//(The reverse order itself doesn't matter.)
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
		/// The custom property drawer reads this via serialization (FindPropertyRelative),
		/// which the compiler can't see, hence the suppressed CS0414 warning.
		/// </summary>
		/// <returns></returns>
#pragma warning disable CS0414
		[SerializeField][HideInInspector] private bool _usingSavedBaseValue = true;
#pragma warning restore CS0414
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
				return BaseValueGetter();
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
		private int _valueReentrancy = 0;

		public T Value
		{
			get
			{
				if (_valueReentrancy >= MaxValueReentrancy)
				{
					throw new CircularDependencyException($"Circular dependency: calculating the Value of this {GetType().Name} recursively reads its own Value (e.g. its BaseValueGetter or a Modifier operation reads it, directly or through other values).");
				}
				_valueReentrancy++;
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
						UpdateValue();
					}
					return _value;
				}
				finally
				{
					_valueReentrancy--;
				}
			}
		}
		public T DirtyValue => _value;

		public override bool CanAttach(Modifier mod) => mod is Modifier<T>;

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
		/// Value up to and including <see cref="upToLayer">
		/// </summary>
		/// <param name="activeModifiers"></param>
		/// <param name="upToLayer"></param>
		/// <returns></returns>
		private T CalculateValue(IReadOnlyList<Modifier> activeModifiers, int upToLayer = int.MaxValue)
		{
			T currentValue = BaseValue;
			var layers = activeModifiers.Select(m => m.Layer).Distinct().Where(layer => layer <= upToLayer).OrderBy(layer => layer);
			foreach (int layer in layers)
			{
				var modsInLayer = activeModifiers.Where(m => m.Layer == layer);
				int highestPrio = modsInLayer.Max(m => m.Priority);
				//Keep only Modifiers with highest prio and arrange them in Order:
				modsInLayer = modsInLayer.Where(m => m.Priority == highestPrio).OrderBy(m => m.Order);
				T layerStartValue = currentValue;
				foreach (var mod in modsInLayer)
				{
					Modifier<T> typedMod = (Modifier<T>)mod;
					currentValue = typedMod.Operation(BaseValue, layerStartValue, currentValue);
				}
			}
			return currentValue;
		}

		private void UpdateValue()
		{
			_value = CalculateValue(ActiveModifiers);
			IsDirty = false;
		}

		/// <summary>
		/// Value up to and including <see cref="upToLayer">
		/// </summary>
		/// <param name="upToLayer"></param>
		/// <returns></returns>
		public T ValueUpToLayer(int upToLayer)
		{
			return CalculateValue(ActiveModifiers, upToLayer);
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
			return CalculateValue(ActiveModifiers.Union(attachModifiers.Where(m => m.Active)).Except(detachModifiers).ToList());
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
			return (Value is null) ? null : Value.ToString();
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
			return Modifier<T>.NewFromIgnored(() => other, priority, layer, order);
		}

		public Modifier<T> Set(T other, int priority = 0, int layer = 0, int order = DefaultOrders.Set)
		{
			var mod = TemplateSet(other, priority, layer, order);
			Attach(mod);
			return mod;
		}
		public static Modifier<T> TemplateSetDynamic(ModifiedValue<T> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Set)
		{
			var mod = Modifier<T>.NewFromIgnored(() => amountDynamic, priority, layer, order);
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