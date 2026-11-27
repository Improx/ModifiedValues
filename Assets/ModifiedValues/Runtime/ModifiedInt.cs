// Generated from Dev/Templates/ModifiedDiscrete.template.txt by Tools > ModifiedValues > Generate classes and drawers.
// Don't edit this file: edit the template and regenerate.
using System;

namespace ModifiedValues
{
	/// <summary>
	/// Add(), Mul(), AddMultiple() and AddMultipleBase() (and their *Dynamic variants) use
	/// regular unchecked int arithmetic, so they wrap around on overflow
	/// (e.g. int.MaxValue + 1 == int.MinValue). Caps don't help, because the wrap happens
	/// before they are applied. The *Float variants (MulFloat() etc.) clamp to the int range instead.
	/// </summary>
	[Serializable]
	public class ModifiedInt : ModifiedValue<int>
	{

		/// <summary>
		/// Creates one with the type's default base value. Unity's serializer calls this when it
		/// creates a serialized field that wasn't assigned in code, so the object is fully initialized
		/// (and then gets its saved base value from the inspector).
		/// </summary>
		public ModifiedInt() { }

		public ModifiedInt(Func<int> baseValueGetter, bool updateEveryTime = false) : base(baseValueGetter, updateEveryTime) { }

		public ModifiedInt(Func<int> baseValueGetter, ModifiedValue dependency, bool updateEveryTime = false) : base(baseValueGetter, dependency, updateEveryTime) { }

		public ModifiedInt(int baseValue, bool updateEveryTime = false) : base(baseValue, updateEveryTime) { }

		public static implicit operator ModifiedInt(int baseValue) => new ModifiedInt(baseValue);

		public static Modifier<int> TemplateAdd(int amount, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			return Modifier<int>.NewFromLatest((latestValue) => latestValue + amount, priority, layer, order);
		}

		public Modifier<int> Add(int amount, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = TemplateAdd(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateAddDynamic(ModifiedValue<int> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = Modifier<int>.NewFromLatest((latestValue) => latestValue + amountDynamic, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<int> AddDynamic(ModifiedValue<int> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = TemplateAddDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateAddMultiple(int amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			return Modifier<int>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => latestValue + amount * layerStartValue, priority, layer, order);
		}

		/// <summary>
		/// Adds this multiple to value as it was at the start of this layer.
		/// Stacks additively.
		/// </summary>
		/// <param name="amount"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<int> AddMultiple(int amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultiple(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateAddMultipleDynamic(ModifiedValue<int> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = Modifier<int>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => latestValue + amountDynamic * layerStartValue, priority, layer, order);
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
		public Modifier<int> AddMultipleDynamic(ModifiedValue<int> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultipleDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateAddMultipleBase(int amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			return Modifier<int>.NewFromBaseAndLatest((baseValue, latestValue) => latestValue + amount * baseValue, priority, layer, order);
		}

		/// <summary>
		/// Adds this multiple with respect to the base value.
		/// Stacks additively.
		/// </summary>
		/// <param name="amount"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<int> AddMultipleBase(int amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultipleBase(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateAddMultipleBaseDynamic(ModifiedValue<int> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = Modifier<int>.NewFromBaseAndLatest((baseValue, latestValue) => latestValue + amountDynamic * baseValue, priority, layer, order);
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
		public Modifier<int> AddMultipleBaseDynamic(ModifiedValue<int> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultipleBaseDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateMul(int amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			return Modifier<int>.NewFromLatest((latestValue) => latestValue * amount, priority, layer, order);
		}

		public Modifier<int> Mul(int amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = TemplateMul(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateMulDynamic(ModifiedValue<int> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = Modifier<int>.NewFromLatest((latestValue) => latestValue * amountDynamic, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<int> MulDynamic(ModifiedValue<int> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = TemplateMulDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		/// <summary>
		/// Rounds a fractional result to this type, clamping it to the type's range.
		/// </summary>
		private static int RoundToInt(double value, RoundingMode rounding)
		{
			if (double.IsNaN(value)) return 0;
			value = rounding.Apply(value);
			if (value <= int.MinValue) return int.MinValue;
			if (value >= int.MaxValue) return int.MaxValue;
			return (int)value;
		}

		public static Modifier<int> TemplateMulFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			return Modifier<int>.NewFromLatest((latestValue) => RoundToInt(latestValue * (double)amount, rounding), priority, layer, order);
		}

		/// <summary>
		/// Multiplies the value by this fractional amount, then rounds the result.
		/// Stacks multiplicatively, but each modifier rounds separately.
		/// </summary>
		public Modifier<int> MulFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateMulFloat(amount, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateMulFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = Modifier<int>.NewFromLatest((latestValue) => RoundToInt(latestValue * (double)amountDynamic.Value, rounding), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Multiplies the value by this fractional amount, then rounds the result.
		/// Stacks multiplicatively, but each modifier rounds separately.
		/// </summary>
		public Modifier<int> MulFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateMulFloatDynamic(amountDynamic, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateAddMultipleFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			return Modifier<int>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => RoundToInt(latestValue + (double)amount * layerStartValue, rounding), priority, layer, order);
		}

		/// <summary>
		/// Adds this fractional multiple of the value as it was at the start of this layer, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<int> AddMultipleFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleFloat(amount, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateAddMultipleFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = Modifier<int>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => RoundToInt(latestValue + (double)amountDynamic.Value * layerStartValue, rounding), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Adds this fractional multiple of the value as it was at the start of this layer, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<int> AddMultipleFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleFloatDynamic(amountDynamic, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateAddMultipleBaseFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			return Modifier<int>.NewFromBaseAndLatest((baseValue, latestValue) => RoundToInt(latestValue + (double)amount * baseValue, rounding), priority, layer, order);
		}

		/// <summary>
		/// Adds this fractional multiple of the base value, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<int> AddMultipleBaseFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleBaseFloat(amount, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateAddMultipleBaseFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = Modifier<int>.NewFromBaseAndLatest((baseValue, latestValue) => RoundToInt(latestValue + (double)amountDynamic.Value * baseValue, rounding), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Adds this fractional multiple of the base value, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<int> AddMultipleBaseFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleBaseFloatDynamic(amountDynamic, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateMinCap(int amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			return Modifier<int>.NewFromLatest((latestValue) => Math.Max(latestValue, amount), priority, layer, order);
		}

		public Modifier<int> MinCap(int amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMinCap(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<int> MinCapFinal(int amount)
		{
			var mod = TemplateMinCap(amount, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateMinCapDynamic(ModifiedValue<int> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = Modifier<int>.NewFromLatest((latestValue) => Math.Max(latestValue, amountDynamic), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<int> MinCapDynamic(ModifiedValue<int> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMinCapDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<int> MinCapFinalDynamic(ModifiedValue<int> amountDynamic)
		{
			var mod = TemplateMinCapDynamic(amountDynamic, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateMaxCap(int amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			return Modifier<int>.NewFromLatest((latestValue) => Math.Min(latestValue, amount), priority, layer, order);
		}

		public Modifier<int> MaxCap(int amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMaxCap(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<int> MaxCapFinal(int amount)
		{
			var mod = TemplateMaxCap(amount, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<int> TemplateMaxCapDynamic(ModifiedValue<int> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = Modifier<int>.NewFromLatest((latestValue) => Math.Min(latestValue, amountDynamic), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<int> MaxCapDynamic(ModifiedValue<int> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMaxCapDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<int> MaxCapFinalDynamic(ModifiedValue<int> amountDynamic)
		{
			var mod = TemplateMaxCapDynamic(amountDynamic, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

	}
}
