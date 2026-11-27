using System;
using System.Collections.Generic;
using System.Linq;

namespace ModifiedValues
{
	public abstract class Modifier
	{
		/// <summary>
		/// Raised after Active, Priority, Layer, Order or the operation changed (not when set to the
		/// same value). Attached ModifiedValues have already been made dirty when this is raised.
		/// Just a notification for your own code (e.g. UI): the library doesn't rely on it.
		/// </summary>
		public event EventHandler<EventArgs> Changed;

		/// <summary>
		/// ModifiedValues this Modifier is attached to. Kept in sync by ModifiedValue.Attach/Detach.
		/// </summary>
		private readonly HashSet<ModifiedValue> _attachedTo = new();

		/// <summary>
		/// Cached copy of _attachedTo, null when it needs rebuilding. Never mutated, so it's safe to
		/// iterate while ModifiedValues get attached or detached (e.g. by BecameDirty handlers).
		/// </summary>
		private ModifiedValue[] _attachedToSnapshot = null;
		private ModifiedValue[] AttachedToSnapshot => _attachedToSnapshot ??= _attachedTo.ToArray();

		internal void AddAttachedTo(ModifiedValue modValue)
		{
			if (_attachedTo.Add(modValue)) _attachedToSnapshot = null;
		}

		internal void RemoveAttachedTo(ModifiedValue modValue)
		{
			if (_attachedTo.Remove(modValue)) _attachedToSnapshot = null;
		}

		protected bool _active = true;
		public bool Active
		{
			get { return _active; }
			set
			{
				if (_active == value) return;
				_active = value;
				OnChanged();
			}
		}
		protected int _priority = 0;
		public int Priority
		{
			get { return _priority; }
			set
			{
				if (_priority == value) return;
				_priority = value;
				OnChanged();
			}
		}
		protected int _layer = 0;
		public int Layer
		{
			get { return _layer; }
			set
			{
				if (_layer == value) return;
				_layer = value;
				OnChanged();
			}
		}
		protected int _order;
		public int Order
		{
			get { return _order; }
			set
			{
				if (_order == value) return;
				_order = value;
				OnChanged();
			}
		}

		private readonly HashSet<ModifiedValue> _dependencies = new();

		/// <summary>
		/// ModifiedValues that this Modifier's operation reads from (e.g. the amount of a *Dynamic modifier).
		/// Every ModifiedValue this Modifier is attached to depends on these for as long as it stays attached.
		/// A cached read-only snapshot: it doesn't change later, and the same object is returned
		/// until a dependency is added or removed.
		/// </summary>
		public IReadOnlyList<ModifiedValue> Dependencies => _dependenciesSnapshot ??= Array.AsReadOnly(_dependencies.ToArray());
		private IReadOnlyList<ModifiedValue> _dependenciesSnapshot = null;

		protected Modifier(int priority = 0, int layer = 0, int order = 0)
		{
			_priority = priority;
			_layer = layer;
			_order = order;
		}

		/// <summary>
		/// Declare that this Modifier's operation reads from another ModifiedValue.
		/// While this Modifier is attached to a ModifiedValue, that ModifiedValue becomes dirty
		/// whenever the dependency becomes dirty. The dependency is released automatically on detach.
		/// The built-in *Dynamic modifiers call this for you.
		/// Returns false if the dependency was already added.
		/// </summary>
		/// <param name="dependency"></param>
		/// <returns></returns>
		public bool AddDependency(ModifiedValue dependency)
		{
			if (dependency == null) throw new ArgumentNullException(nameof(dependency));
			if (_dependencies.Contains(dependency)) return false;
			ModifiedValue[] attachedModValues = AttachedToSnapshot;
			foreach (ModifiedValue modValue in attachedModValues)
			{
				modValue.ThrowIfCreatesCycle(dependency);
			}
			_dependencies.Add(dependency);
			_dependenciesSnapshot = null;
			foreach (ModifiedValue modValue in attachedModValues)
			{
				modValue.AcquireDependency(dependency);
			}
			return true;
		}

		/// <summary>
		/// Returns false if the dependency wasn't there.
		/// </summary>
		/// <param name="dependency"></param>
		/// <returns></returns>
		public bool RemoveDependency(ModifiedValue dependency)
		{
			if (!_dependencies.Remove(dependency)) return false;
			_dependenciesSnapshot = null;
			foreach (ModifiedValue modValue in AttachedToSnapshot)
			{
				modValue.ReleaseDependency(dependency);
			}
			return true;
		}

		public void DetachFrom(ModifiedValue modValue)
		{
			modValue.Detach(this);
		}

		/// <summary>
		/// Detaches this modifier from all ModifiedValues that it was applied to.
		/// </summary>
		public void DetachFromAll()
		{
			foreach (ModifiedValue modValue in AttachedToSnapshot)
			{
				modValue.Detach(this);
			}
		}

		protected virtual void OnChanged()
		{
			foreach (ModifiedValue modValue in AttachedToSnapshot)
			{
				modValue.OnModifierChanged(this);
			}
			Changed?.Invoke(this, EventArgs.Empty);
		}

		/// <summary>
		/// Returns a list of all ModifiedValues that this Modifier is attached to.
		/// A new list on every call (you can change it freely). Order is not specified.
		/// </summary>
		/// <returns></returns>
		public List<ModifiedValue> GetAttachedModValues()
		{
			return new List<ModifiedValue>(AttachedToSnapshot);
		}
	}

	public class Modifier<T> : Modifier
	{
		private Func<T, T, T, T> _operation;

		/// <summary>
		/// Input values are: baseValue, layerStartValue, latestValue
		/// </summary>
		/// <value></value>
		public Func<T, T, T, T> Operation
		{
			get { return _operation; }
			set
			{
				if (ReferenceEquals(_operation, value)) return;
				_operation = value;
				OnChanged();
			}
		}

		/// <summary>
		/// Keeping private, to have all public constructors static, for consitency
		/// </summary>
		/// <param name="operation"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <param name="order"></param>
		/// <returns></returns>
		private Modifier(Func<T, T, T, T> operation, int priority = 0, int layer = 0, int order = 0) : base(priority, layer, order)
		{
			_operation = operation;
		}

		public static Modifier<T> New(Func<T, T, T, T> operation, int priority = 0, int layer = 0, int order = 0)
		{
			return new Modifier<T>(operation, priority, layer, order);
		}

		public static Modifier<T> NewFromBase(Func<T, T> operationFromBase, int priority = 0, int layer = 0, int order = 0)
		{
			return New((baseValue, _, _) => operationFromBase(baseValue), priority, layer, order);
		}

		public static Modifier<T> NewFromLayerStart(Func<T, T> operationFromLayerStart, int priority = 0, int layer = 0, int order = 0)
		{
			return New((_, layerStartValue, _) => operationFromLayerStart(layerStartValue), priority, layer, order);
		}

		public static Modifier<T> NewFromLatest(Func<T, T> operationFromLatest, int priority = 0, int layer = 0, int order = 0)
		{
			return New((_, _, latestValue) => operationFromLatest(latestValue), priority, layer, order);
		}

		public static Modifier<T> NewFromBaseAndLayerStart(Func<T, T, T> operationFromBaseAndLayerStart, int priority = 0, int layer = 0, int order = 0)
		{
			return New((baseValue, layerStartValue, _) => operationFromBaseAndLayerStart(baseValue, layerStartValue), priority, layer, order);
		}

		public static Modifier<T> NewFromBaseAndLatest(Func<T, T, T> operationFromBaseAndLatest, int priority = 0, int layer = 0, int order = 0)
		{
			return New((baseValue, _, latestValue) => operationFromBaseAndLatest(baseValue, latestValue), priority, layer, order);
		}

		public static Modifier<T> NewFromLayerStartAndLatest(Func<T, T, T> operationFromLayerStartAndLatest, int priority = 0, int layer = 0, int order = 0)
		{
			return New((_, layerStartValue, latestValue) => operationFromLayerStartAndLatest(layerStartValue, latestValue), priority, layer, order);
		}
		public static Modifier<T> NewFromIgnored(Func<T> operationFromIgnored, int priority = 0, int layer = 0, int order = 0)
		{
			return New((_, _, _) => operationFromIgnored(), priority, layer, order);
		}

		public void SetOperationFromBase(Func<T, T> operationFromBase) => Operation = (baseValue, _, _) => operationFromBase(baseValue);
		public void SetOperationFromLayerStart(Func<T, T> operationFromLayerStart) => Operation = (_, layerStartValue, _) => operationFromLayerStart(layerStartValue);
		public void SetOperationFromLatest(Func<T, T> operationFromLatest) => Operation = (_, _, latestValue) => operationFromLatest(latestValue);
		public void SetOperationFromBaseAndLayerStart(Func<T, T, T> operationFromBaseAndLayerStart) => Operation = (baseValue, layerStartValue, _) => operationFromBaseAndLayerStart(baseValue, layerStartValue);
		public void SetOperationFromBaseAndLatest(Func<T, T, T> operationFromBaseAndLatest) => Operation = (baseValue, _, latestValue) => operationFromBaseAndLatest(baseValue, latestValue);
		public void SetOperationFromLayerStartAndLatest(Func<T, T, T> operationFromLayerStartAndLatest) => Operation = (_, layerStartValue, latestValue) => operationFromLayerStartAndLatest(layerStartValue, latestValue);
		public void SetOperationFromIgnored(Func<T> operationFromIgnored) => Operation = (_, _, _) => operationFromIgnored();

		/// <summary>
		/// Returns a copy object of this modifier.
		/// Everything about it will be the same, except it won't be attached to anything.
		/// </summary>
		/// <returns></returns>
		public Modifier<T> Copy()
		{
			Modifier<T> mod = new Modifier<T>(Operation, Priority, Layer, Order);
			mod.Active = Active;
			foreach (ModifiedValue dependency in Dependencies)
			{
				mod.AddDependency(dependency);
			}
			return mod;
		}

	}
}