// Generated from Dev/Templates/ModifiedContinuous.template.txt by Tools > ModifiedValues > Generate classes and drawers.
// Don't edit this file: edit the template and regenerate.
using System;

namespace ModifiedValues
{
	[Serializable]
	public class ModifiedDouble : ModifiedValue<double>
	{
		/// <summary>
		/// Creates one with the type's default base value. Unity's serializer calls this when it
		/// creates a serialized field that wasn't assigned in code, so the object is fully initialized
		/// (and then gets its saved base value from the inspector).
		/// </summary>
		public ModifiedDouble() { }

		public ModifiedDouble(Func<double> baseValueGetter, bool updateEveryTime = false) : base(baseValueGetter, updateEveryTime) { }

		public ModifiedDouble(Func<double> baseValueGetter, ModifiedValue dependency, bool updateEveryTime = false) : base(baseValueGetter, dependency, updateEveryTime) { }

		public ModifiedDouble(double baseValue, bool updateEveryTime = false) : base(baseValue, updateEveryTime) { }

		public static implicit operator ModifiedDouble(double baseValue) => new ModifiedDouble(baseValue);

		public static Modifier<double> TemplateAdd(double amount, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			return Modifier<double>.NewFromLatest((latestValue) => latestValue + amount, priority, layer, order);
		}

		public Modifier<double> Add(double amount, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = TemplateAdd(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<double> TemplateAddDynamic(ModifiedValue<double> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = Modifier<double>.NewFromLatest((latestValue) => latestValue + amountDynamic, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<double> AddDynamic(ModifiedValue<double> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = TemplateAddDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<double> TemplateAddFraction(double amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			return Modifier<double>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => latestValue + amount * layerStartValue, priority, layer, order);
		}

		/// <summary>
		/// Adds this fraction of value as it was at the start of this layer.
		/// Stacks additively.
		/// </summary>
		/// <param name="amount"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<double> AddFraction(double amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddFraction(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<double> TemplateAddFractionDynamic(ModifiedValue<double> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = Modifier<double>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => latestValue + amountDynamic * layerStartValue, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Adds this fraction of value as it was at the start of this layer.
		/// Stacks additively.
		/// </summary>
		/// <param name="amountDynamic"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<double> AddFractionDynamic(ModifiedValue<double> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddFractionDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<double> TemplateAddFractionBase(double amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			return Modifier<double>.NewFromBaseAndLatest((baseValue, latestValue) => latestValue + amount * baseValue, priority, layer, order);
		}

		/// <summary>
		/// Adds this fraction with respect to the base value.
		/// Stacks additively.
		/// </summary>
		/// <param name="amount"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<double> AddFractionBase(double amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddFractionBase(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<double> TemplateAddFractionBaseDynamic(ModifiedValue<double> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = Modifier<double>.NewFromBaseAndLatest((baseValue, latestValue) => latestValue + amountDynamic * baseValue, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Adds this fraction with respect to the base value.
		/// Stacks additively.
		/// </summary>
		/// <param name="amountDynamic"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<double> AddFractionBaseDynamic(ModifiedValue<double> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddFractionBaseDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<double> TemplateMul(double amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			return Modifier<double>.NewFromLatest((latestValue) => latestValue * amount, priority, layer, order);
		}

		public Modifier<double> Mul(double amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = TemplateMul(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<double> TemplateMulDynamic(ModifiedValue<double> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = Modifier<double>.NewFromLatest((latestValue) => latestValue * amountDynamic, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<double> MulDynamic(ModifiedValue<double> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = TemplateMulDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<double> TemplateMinCap(double amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			return Modifier<double>.NewFromLatest((latestValue) => Math.Max(latestValue, amount), priority, layer, order);
		}

		public Modifier<double> MinCap(double amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMinCap(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<double> MinCapFinal(double amount)
		{
			var mod = TemplateMinCap(amount, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<double> TemplateMinCapDynamic(ModifiedValue<double> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = Modifier<double>.NewFromLatest((latestValue) => Math.Max(latestValue, amountDynamic), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<double> MinCapDynamic(ModifiedValue<double> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMinCapDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<double> MinCapFinalDynamic(ModifiedValue<double> amountDynamic)
		{
			var mod = TemplateMinCapDynamic(amountDynamic, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<double> TemplateMaxCap(double amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			return Modifier<double>.NewFromLatest((latestValue) => Math.Min(latestValue, amount), priority, layer, order);
		}

		public Modifier<double> MaxCap(double amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMaxCap(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<double> MaxCapFinal(double amount)
		{
			var mod = TemplateMaxCap(amount, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<double> TemplateMaxCapDynamic(ModifiedValue<double> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = Modifier<double>.NewFromLatest((latestValue) => Math.Min(latestValue, amountDynamic), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<double> MaxCapDynamic(ModifiedValue<double> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMaxCapDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<double> MaxCapFinalDynamic(ModifiedValue<double> amountDynamic)
		{
			var mod = TemplateMaxCapDynamic(amountDynamic, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

	}
}