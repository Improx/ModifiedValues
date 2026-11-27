// Generated from Dev/Templates/ModifiedDiscrete.template.txt by Tools > ModifiedValues > Generate classes and drawers.
// Don't edit this file: edit the template and regenerate.
using System;

namespace ModifiedValues
{
	/// <summary>
	/// Add(), Mul(), AddMultiple() and AddMultipleBase() (and their *Dynamic variants) use
	/// regular unchecked uint arithmetic, so they wrap around on overflow
	/// (e.g. uint.MaxValue + 1 == uint.MinValue). Caps don't help, because the wrap happens
	/// before they are applied. The *Float variants (MulFloat() etc.) clamp to the uint range instead.
	/// </summary>
	[Serializable]
	public class ModifiedUint : ModifiedValue<uint>
	{

		/// <summary>
		/// Creates one with the type's default base value. Unity's serializer calls this when it
		/// creates a serialized field that wasn't assigned in code, so the object is fully initialized
		/// (and then gets its saved base value from the inspector).
		/// </summary>
		public ModifiedUint() { }

		public ModifiedUint(Func<uint> baseValueGetter, bool updateEveryTime = false) : base(baseValueGetter, updateEveryTime) { }

		public ModifiedUint(Func<uint> baseValueGetter, ModifiedValue dependency, bool updateEveryTime = false) : base(baseValueGetter, dependency, updateEveryTime) { }

		public ModifiedUint(uint baseValue, bool updateEveryTime = false) : base(baseValue, updateEveryTime) { }

		public static implicit operator ModifiedUint(uint baseValue) => new ModifiedUint(baseValue);

		public static Modifier<uint> TemplateAdd(uint amount, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			return Modifier<uint>.NewFromLatest((latestValue) => latestValue + amount, priority, layer, order);
		}

		public Modifier<uint> Add(uint amount, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = TemplateAdd(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateAddDynamic(ModifiedValue<uint> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = Modifier<uint>.NewFromLatest((latestValue) => latestValue + amountDynamic, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<uint> AddDynamic(ModifiedValue<uint> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = TemplateAddDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateAddMultiple(uint amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			return Modifier<uint>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => latestValue + amount * layerStartValue, priority, layer, order);
		}

		/// <summary>
		/// Adds this multiple to value as it was at the start of this layer.
		/// Stacks additively.
		/// </summary>
		/// <param name="amount"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<uint> AddMultiple(uint amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultiple(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateAddMultipleDynamic(ModifiedValue<uint> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = Modifier<uint>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => latestValue + amountDynamic * layerStartValue, priority, layer, order);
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
		public Modifier<uint> AddMultipleDynamic(ModifiedValue<uint> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultipleDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateAddMultipleBase(uint amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			return Modifier<uint>.NewFromBaseAndLatest((baseValue, latestValue) => latestValue + amount * baseValue, priority, layer, order);
		}

		/// <summary>
		/// Adds this multiple with respect to the base value.
		/// Stacks additively.
		/// </summary>
		/// <param name="amount"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<uint> AddMultipleBase(uint amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultipleBase(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateAddMultipleBaseDynamic(ModifiedValue<uint> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = Modifier<uint>.NewFromBaseAndLatest((baseValue, latestValue) => latestValue + amountDynamic * baseValue, priority, layer, order);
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
		public Modifier<uint> AddMultipleBaseDynamic(ModifiedValue<uint> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultipleBaseDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateMul(uint amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			return Modifier<uint>.NewFromLatest((latestValue) => latestValue * amount, priority, layer, order);
		}

		public Modifier<uint> Mul(uint amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = TemplateMul(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateMulDynamic(ModifiedValue<uint> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = Modifier<uint>.NewFromLatest((latestValue) => latestValue * amountDynamic, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<uint> MulDynamic(ModifiedValue<uint> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = TemplateMulDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		/// <summary>
		/// Rounds a fractional result to this type, clamping it to the type's range.
		/// </summary>
		private static uint RoundToUint(double value, RoundingMode rounding)
		{
			if (double.IsNaN(value)) return 0;
			value = rounding.Apply(value);
			if (value <= uint.MinValue) return uint.MinValue;
			if (value >= uint.MaxValue) return uint.MaxValue;
			return (uint)value;
		}

		public static Modifier<uint> TemplateMulFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			return Modifier<uint>.NewFromLatest((latestValue) => RoundToUint(latestValue * (double)amount, rounding), priority, layer, order);
		}

		/// <summary>
		/// Multiplies the value by this fractional amount, then rounds the result.
		/// Stacks multiplicatively, but each modifier rounds separately.
		/// </summary>
		public Modifier<uint> MulFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateMulFloat(amount, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateMulFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = Modifier<uint>.NewFromLatest((latestValue) => RoundToUint(latestValue * (double)amountDynamic.Value, rounding), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Multiplies the value by this fractional amount, then rounds the result.
		/// Stacks multiplicatively, but each modifier rounds separately.
		/// </summary>
		public Modifier<uint> MulFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateMulFloatDynamic(amountDynamic, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateAddMultipleFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			return Modifier<uint>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => RoundToUint(latestValue + (double)amount * layerStartValue, rounding), priority, layer, order);
		}

		/// <summary>
		/// Adds this fractional multiple of the value as it was at the start of this layer, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<uint> AddMultipleFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleFloat(amount, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateAddMultipleFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = Modifier<uint>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => RoundToUint(latestValue + (double)amountDynamic.Value * layerStartValue, rounding), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Adds this fractional multiple of the value as it was at the start of this layer, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<uint> AddMultipleFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleFloatDynamic(amountDynamic, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateAddMultipleBaseFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			return Modifier<uint>.NewFromBaseAndLatest((baseValue, latestValue) => RoundToUint(latestValue + (double)amount * baseValue, rounding), priority, layer, order);
		}

		/// <summary>
		/// Adds this fractional multiple of the base value, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<uint> AddMultipleBaseFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleBaseFloat(amount, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateAddMultipleBaseFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = Modifier<uint>.NewFromBaseAndLatest((baseValue, latestValue) => RoundToUint(latestValue + (double)amountDynamic.Value * baseValue, rounding), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Adds this fractional multiple of the base value, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<uint> AddMultipleBaseFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleBaseFloatDynamic(amountDynamic, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateMinCap(uint amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			return Modifier<uint>.NewFromLatest((latestValue) => Math.Max(latestValue, amount), priority, layer, order);
		}

		public Modifier<uint> MinCap(uint amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMinCap(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<uint> MinCapFinal(uint amount)
		{
			var mod = TemplateMinCap(amount, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateMinCapDynamic(ModifiedValue<uint> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = Modifier<uint>.NewFromLatest((latestValue) => Math.Max(latestValue, amountDynamic), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<uint> MinCapDynamic(ModifiedValue<uint> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMinCapDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<uint> MinCapFinalDynamic(ModifiedValue<uint> amountDynamic)
		{
			var mod = TemplateMinCapDynamic(amountDynamic, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateMaxCap(uint amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			return Modifier<uint>.NewFromLatest((latestValue) => Math.Min(latestValue, amount), priority, layer, order);
		}

		public Modifier<uint> MaxCap(uint amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMaxCap(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<uint> MaxCapFinal(uint amount)
		{
			var mod = TemplateMaxCap(amount, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<uint> TemplateMaxCapDynamic(ModifiedValue<uint> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = Modifier<uint>.NewFromLatest((latestValue) => Math.Min(latestValue, amountDynamic), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<uint> MaxCapDynamic(ModifiedValue<uint> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMaxCapDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<uint> MaxCapFinalDynamic(ModifiedValue<uint> amountDynamic)
		{
			var mod = TemplateMaxCapDynamic(amountDynamic, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

	}
}
