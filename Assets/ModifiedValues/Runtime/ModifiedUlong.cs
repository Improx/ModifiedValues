// Generated from Dev/Templates/ModifiedDiscrete.template.txt by Tools > ModifiedValues > Generate classes and drawers.
// Don't edit this file: edit the template and regenerate.
using System;

namespace ModifiedValues
{
	/// <summary>
	/// Add(), Mul(), AddMultiple() and AddMultipleBase() (and their *Dynamic variants) use
	/// regular unchecked ulong arithmetic, so they wrap around on overflow
	/// (e.g. ulong.MaxValue + 1 == ulong.MinValue). Caps don't help, because the wrap happens
	/// before they are applied. The *Float variants (MulFloat() etc.) clamp to the ulong range instead.
	/// </summary>
	[Serializable]
	public class ModifiedUlong : ModifiedValue<ulong>
	{

		/// <summary>
		/// Creates one with the type's default base value. Unity's serializer calls this when it
		/// creates a serialized field that wasn't assigned in code, so the object is fully initialized
		/// (and then gets its saved base value from the inspector).
		/// </summary>
		public ModifiedUlong() { }

		public ModifiedUlong(Func<ulong> baseValueGetter, bool updateEveryTime = false) : base(baseValueGetter, updateEveryTime) { }

		public ModifiedUlong(Func<ulong> baseValueGetter, ModifiedValue dependency, bool updateEveryTime = false) : base(baseValueGetter, dependency, updateEveryTime) { }

		public ModifiedUlong(ulong baseValue, bool updateEveryTime = false) : base(baseValue, updateEveryTime) { }

		public static implicit operator ModifiedUlong(ulong baseValue) => new ModifiedUlong(baseValue);

		public static Modifier<ulong> TemplateAdd(ulong amount, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			return Modifier<ulong>.NewFromLatest((latestValue) => latestValue + amount, priority, layer, order);
		}

		public Modifier<ulong> Add(ulong amount, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = TemplateAdd(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateAddDynamic(ModifiedValue<ulong> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = Modifier<ulong>.NewFromLatest((latestValue) => latestValue + amountDynamic, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<ulong> AddDynamic(ModifiedValue<ulong> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Add)
		{
			var mod = TemplateAddDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateAddMultiple(ulong amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			return Modifier<ulong>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => latestValue + amount * layerStartValue, priority, layer, order);
		}

		/// <summary>
		/// Adds this multiple to value as it was at the start of this layer.
		/// Stacks additively.
		/// </summary>
		/// <param name="amount"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<ulong> AddMultiple(ulong amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultiple(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateAddMultipleDynamic(ModifiedValue<ulong> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = Modifier<ulong>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => latestValue + amountDynamic * layerStartValue, priority, layer, order);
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
		public Modifier<ulong> AddMultipleDynamic(ModifiedValue<ulong> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultipleDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateAddMultipleBase(ulong amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			return Modifier<ulong>.NewFromBaseAndLatest((baseValue, latestValue) => latestValue + amount * baseValue, priority, layer, order);
		}

		/// <summary>
		/// Adds this multiple with respect to the base value.
		/// Stacks additively.
		/// </summary>
		/// <param name="amount"></param>
		/// <param name="priority"></param>
		/// <param name="layer"></param>
		/// <returns></returns>
		public Modifier<ulong> AddMultipleBase(ulong amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultipleBase(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateAddMultipleBaseDynamic(ModifiedValue<ulong> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = Modifier<ulong>.NewFromBaseAndLatest((baseValue, latestValue) => latestValue + amountDynamic * baseValue, priority, layer, order);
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
		public Modifier<ulong> AddMultipleBaseDynamic(ModifiedValue<ulong> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction)
		{
			var mod = TemplateAddMultipleBaseDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateMul(ulong amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			return Modifier<ulong>.NewFromLatest((latestValue) => latestValue * amount, priority, layer, order);
		}

		public Modifier<ulong> Mul(ulong amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = TemplateMul(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateMulDynamic(ModifiedValue<ulong> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = Modifier<ulong>.NewFromLatest((latestValue) => latestValue * amountDynamic, priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<ulong> MulDynamic(ModifiedValue<ulong> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul)
		{
			var mod = TemplateMulDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		/// <summary>
		/// Rounds a fractional result to this type, clamping it to the type's range.
		/// </summary>
		private static ulong RoundToUlong(double value, RoundingMode rounding)
		{
			if (double.IsNaN(value)) return 0;
			value = rounding.Apply(value);
			if (value <= ulong.MinValue) return ulong.MinValue;
			if (value >= ulong.MaxValue) return ulong.MaxValue;
			return (ulong)value;
		}

		public static Modifier<ulong> TemplateMulFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			return Modifier<ulong>.NewFromLatest((latestValue) => RoundToUlong(latestValue * (double)amount, rounding), priority, layer, order);
		}

		/// <summary>
		/// Multiplies the value by this fractional amount, then rounds the result.
		/// Stacks multiplicatively, but each modifier rounds separately.
		/// </summary>
		public Modifier<ulong> MulFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateMulFloat(amount, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateMulFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = Modifier<ulong>.NewFromLatest((latestValue) => RoundToUlong(latestValue * (double)amountDynamic.Value, rounding), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Multiplies the value by this fractional amount, then rounds the result.
		/// Stacks multiplicatively, but each modifier rounds separately.
		/// </summary>
		public Modifier<ulong> MulFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Mul, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateMulFloatDynamic(amountDynamic, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateAddMultipleFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			return Modifier<ulong>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => RoundToUlong(latestValue + (double)amount * layerStartValue, rounding), priority, layer, order);
		}

		/// <summary>
		/// Adds this fractional multiple of the value as it was at the start of this layer, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<ulong> AddMultipleFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleFloat(amount, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateAddMultipleFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = Modifier<ulong>.NewFromLayerStartAndLatest((layerStartValue, latestValue) => RoundToUlong(latestValue + (double)amountDynamic.Value * layerStartValue, rounding), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Adds this fractional multiple of the value as it was at the start of this layer, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<ulong> AddMultipleFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleFloatDynamic(amountDynamic, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateAddMultipleBaseFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			return Modifier<ulong>.NewFromBaseAndLatest((baseValue, latestValue) => RoundToUlong(latestValue + (double)amount * baseValue, rounding), priority, layer, order);
		}

		/// <summary>
		/// Adds this fractional multiple of the base value, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<ulong> AddMultipleBaseFloat(float amount, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleBaseFloat(amount, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateAddMultipleBaseFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = Modifier<ulong>.NewFromBaseAndLatest((baseValue, latestValue) => RoundToUlong(latestValue + (double)amountDynamic.Value * baseValue, rounding), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		/// <summary>
		/// Adds this fractional multiple of the base value, then rounds the result.
		/// Stacks additively, but each modifier rounds separately.
		/// </summary>
		public Modifier<ulong> AddMultipleBaseFloatDynamic(ModifiedValue<float> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.AddFraction, RoundingMode rounding = RoundingMode.Round)
		{
			var mod = TemplateAddMultipleBaseFloatDynamic(amountDynamic, priority, layer, order, rounding);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateMinCap(ulong amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			return Modifier<ulong>.NewFromLatest((latestValue) => Math.Max(latestValue, amount), priority, layer, order);
		}

		public Modifier<ulong> MinCap(ulong amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMinCap(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<ulong> MinCapFinal(ulong amount)
		{
			var mod = TemplateMinCap(amount, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateMinCapDynamic(ModifiedValue<ulong> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = Modifier<ulong>.NewFromLatest((latestValue) => Math.Max(latestValue, amountDynamic), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<ulong> MinCapDynamic(ModifiedValue<ulong> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMinCapDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<ulong> MinCapFinalDynamic(ModifiedValue<ulong> amountDynamic)
		{
			var mod = TemplateMinCapDynamic(amountDynamic, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateMaxCap(ulong amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			return Modifier<ulong>.NewFromLatest((latestValue) => Math.Min(latestValue, amount), priority, layer, order);
		}

		public Modifier<ulong> MaxCap(ulong amount, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMaxCap(amount, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<ulong> MaxCapFinal(ulong amount)
		{
			var mod = TemplateMaxCap(amount, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

		public static Modifier<ulong> TemplateMaxCapDynamic(ModifiedValue<ulong> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = Modifier<ulong>.NewFromLatest((latestValue) => Math.Min(latestValue, amountDynamic), priority, layer, order);
			mod.AddDependency(amountDynamic);
			return mod;
		}

		public Modifier<ulong> MaxCapDynamic(ModifiedValue<ulong> amountDynamic, int priority = 0, int layer = 0, int order = DefaultOrders.Cap)
		{
			var mod = TemplateMaxCapDynamic(amountDynamic, priority, layer, order);
			Attach(mod);
			return mod;
		}

		public Modifier<ulong> MaxCapFinalDynamic(ModifiedValue<ulong> amountDynamic)
		{
			var mod = TemplateMaxCapDynamic(amountDynamic, int.MaxValue, int.MaxValue);
			Attach(mod);
			return mod;
		}

	}
}
