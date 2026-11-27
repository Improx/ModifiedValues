// Generated from Dev/Templates/ModifiedDiscrete.template.txt by Tools > ModifiedValues > Generate classes and drawers.
// Don't edit this file: edit the template and regenerate.
using System;

namespace ModifiedValues
{
	/// <summary>
	/// Add(), Mul(), AddMultiple() and AddMultipleBase() (and their *Dynamic variants) use
	/// regular unchecked long arithmetic, so they wrap around on overflow
	/// (e.g. long.MaxValue + 1 == long.MinValue). Caps don't help, because the wrap happens
	/// before they are applied. The *Float variants (MulFloat() etc.) clamp to the long range instead.
	/// </summary>
	[Serializable]
	public class ModifiedLong : ModifiedValue<long>
	{

		/// <summary>
		/// Creates one with the type's default base value. Unity's serializer calls this when it
		/// creates a serialized field that wasn't assigned in code, so the object is fully initialized
		/// (and then gets its saved base value from the inspector).
		/// </summary>
		public ModifiedLong() { }

		public ModifiedLong(Func<long> baseValueGetter, bool updateEveryTime = false) : base(baseValueGetter, updateEveryTime) { }

		public ModifiedLong(Func<long> baseValueGetter, ModifiedValue dependency, bool updateEveryTime = false) : base(baseValueGetter, dependency, updateEveryTime) { }

		public ModifiedLong(long baseValue, bool updateEveryTime = false) : base(baseValue, updateEveryTime) { }

		public static implicit operator ModifiedLong(long baseValue) => new ModifiedLong(baseValue);

		public static Modifier<long> TemplateAdd(long amount, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			return Modifier<long>.NewFromLatest((latestValue) => latestValue + amount, priority, layer, order);
		}

		public Modifier<long> Add(long amount, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = TemplateAdd(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateAddDynamic(ModifiedValue<long> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = Modifier<long>.NewFromLatest((latestValue) => latestValue + amountDynamic, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<long> AddDynamic(ModifiedValue<long> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = TemplateAddDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateAddMultiple(long amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			return Modifier<long>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => latestValue + amount * layerStartValue, priority, layer, order);
		}

		/// <summary>
		/// Adds this multiple to value as it was at the start of this layer.
		/// Stacks additively.
		/// </summary>
		/// <param name="amount"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<long> AddMultiple(long amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultiple(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateAddMultipleDynamic(ModifiedValue<long> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = Modifier<long>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => latestValue + amountDynamic * layerStartValue, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Adds this multiple of value as it was at the start of this layer.
		/// Stacks additively.
		/// </summary>
		/// <param name="amountDynamic"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<long> AddMultipleDynamic(ModifiedValue<long> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultipleDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateAddMultipleBase(long amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			return Modifier<long>.NewFromBaseAndLatest((baseValue, latestValue) => latestValue + amount * baseValue, priority, layer, order);
		}

		/// <summary>
		/// Adds this multiple with respect to the base value.
		/// Stacks additively.
		/// </summary>
		/// <param name="amount"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<long> AddMultipleBase(long amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultipleBase(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateAddMultipleBaseDynamic(ModifiedValue<long> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = Modifier<long>.NewFromBaseAndLatest((baseValue, latestValue) => latestValue + amountDynamic * baseValue, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Adds this multiple with respect to the base value.
		/// Stacks additively.
		/// </summary>
		/// <param name="amountDynamic"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<long> AddMultipleBaseDynamic(ModifiedValue<long> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultipleBaseDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateMul(long amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			return Modifier<long>.NewFromLatest((latestValue) => latestValue * amount, priority, layer, order);
		}

		public Modifier<long> Mul(long amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = TemplateMul(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateMulDynamic(ModifiedValue<long> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = Modifier<long>.NewFromLatest((latestValue) => latestValue * amountDynamic, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<long> MulDynamic(ModifiedValue<long> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = TemplateMulDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		/// <summary>
		/// Rounds a fractional result to this type, clamping it to the type's range.
		/// </summary>
		private static long RoundToLong(double value, RoundingMode rounding)
		{
			if (double.IsNaN(value)) return 0;
			value = rounding.Apply(value);
			if (value <= long.MinValue) return long.MinValue;
			if (value >= long.MaxValue) return long.MaxValue;
			return (long)value;
		}

		public static Modifier<long> TemplateMulFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			return Modifier<long>.NewFromLatest((latestValue) => RoundToLong(latestValue * (double)amount, rounding), priority, layer, order);
		}

		/// <summary>
		/// Multiplies the value by this fractional amount, then rounds the result.
		/// Stacks multiplicatively, but each modifier rounds separately.
		/// </summary>
		public Modifier<long> MulFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateMulFloat(amount, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateMulFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = Modifier<long>.NewFromLatest((latestValue) => RoundToLong(latestValue * (double)amountDynamic.Value, rounding), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Multiplies the value by this fractional amount, then rounds the result.
		/// Stacks multiplicatively, but each modifier rounds separately.
		/// </summary>
		public Modifier<long> MulFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateMulFloatDynamic(amountDynamic, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateAddMultipleFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			return Modifier<long>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => RoundToLong(latestValue + (double)amount * layerStartValue, rounding), priority, layer, order);
		}

		/// <summary>
		/// Adds this fractional multiple of the value as it was at the start of this layer, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<long> AddMultipleFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleFloat(amount, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateAddMultipleFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = Modifier<long>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => RoundToLong(latestValue + (double)amountDynamic.Value * layerStartValue, rounding), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Adds this fractional multiple of the value as it was at the start of this layer, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<long> AddMultipleFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleFloatDynamic(amountDynamic, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateAddMultipleBaseFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			return Modifier<long>.NewFromBaseAndLatest((baseValue, latestValue) => RoundToLong(latestValue + (double)amount * baseValue, rounding), priority, layer, order);
		}

		/// <summary>
		/// Adds this fractional multiple of the base value, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<long> AddMultipleBaseFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleBaseFloat(amount, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateAddMultipleBaseFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = Modifier<long>.NewFromBaseAndLatest((baseValue, latestValue) => RoundToLong(latestValue + (double)amountDynamic.Value * baseValue, rounding), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Adds this fractional multiple of the base value, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<long> AddMultipleBaseFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleBaseFloatDynamic(amountDynamic, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateMinCap(long amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			return Modifier<long>.NewFromLatest((latestValue) => Math.Max(latestValue, amount), priority, layer, order);
		}

		public Modifier<long> MinCap(long amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMinCap(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<long> MinCapFinal(long amount)
		{
			var mod = TemplateMinCap(amount, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateMinCapDynamic(ModifiedValue<long> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = Modifier<long>.NewFromLatest((latestValue) => Math.Max(latestValue, amountDynamic), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<long> MinCapDynamic(ModifiedValue<long> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMinCapDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<long> MinCapFinalDynamic(ModifiedValue<long> amountDynamic)
		{
			var mod = TemplateMinCapDynamic(amountDynamic, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateMaxCap(long amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			return Modifier<long>.NewFromLatest((latestValue) => Math.Min(latestValue, amount), priority, layer, order);
		}

		public Modifier<long> MaxCap(long amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMaxCap(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<long> MaxCapFinal(long amount)
		{
			var mod = TemplateMaxCap(amount, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<long> TemplateMaxCapDynamic(ModifiedValue<long> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = Modifier<long>.NewFromLatest((latestValue) => Math.Min(latestValue, amountDynamic), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<long> MaxCapDynamic(ModifiedValue<long> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMaxCapDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<long> MaxCapFinalDynamic(ModifiedValue<long> amountDynamic)
		{
			var mod = TemplateMaxCapDynamic(amountDynamic, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

	}
}
