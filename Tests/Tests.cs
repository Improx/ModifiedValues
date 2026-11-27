using System;
using System.Collections.Generic;
using System.Linq;
using ModifiedValues;

static class T
{
	static int pass, fail, known;
	static readonly List<string> failures = new();

	public static void Eq<V>(V actual, V expected, string what = "")
	{
		bool ok = actual is float f && expected is float e ? Math.Abs(f - e) < 1e-4f
			: actual is double d && expected is double de ? Math.Abs(d - de) < 1e-9
			: EqualityComparer<V>.Default.Equals(actual, expected);
		if (!ok) throw new Exception($"{what}: expected <{expected}>, got <{actual}>");
	}
	public static void True(bool c, string what) { if (!c) throw new Exception(what); }
	public static void Throws<E>(Action a, string what) where E : Exception
	{
		try { a(); } catch (E) { return; }
		throw new Exception($"{what}: expected {typeof(E).Name}");
	}

	public static void Run(string name, Action a)
	{
		try { a(); pass++; Console.WriteLine($"  PASS {name}"); }
		catch (Exception ex) { fail++; failures.Add($"{name}: {ex.GetType().Name}: {ex.Message}"); Console.WriteLine($"  FAIL {name}: {ex.Message}"); }
	}

	/// <summary>
	/// A test for a known, not-yet-fixed bug. Expected to fail; doesn't fail the run.
	/// If it starts passing, the run fails so the test gets promoted to Run().
	/// </summary>
	public static void Known(string name, Action a)
	{
		try { a(); }
		catch (Exception ex) { known++; Console.WriteLine($"  KNOWN {name}: {ex.Message}"); return; }
		fail++; failures.Add($"{name}: known issue now passes, change Known(...) to Run(...)");
		Console.WriteLine($"  FAIL {name}: known issue now passes, change Known(...) to Run(...)");
	}

	/// <summary>
	/// Assets/ModifiedValues, found by walking up from the build output folder.
	/// </summary>
	public static string PackageRoot
	{
		get
		{
			for (var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
			{
				string candidate = System.IO.Path.Combine(dir.FullName, "Assets", "ModifiedValues");
				if (System.IO.Directory.Exists(candidate)) return candidate;
			}
			throw new Exception("Assets/ModifiedValues not found");
		}
	}

	static int Main(string[] args)
	{
		if (Array.IndexOf(args, "--generate") >= 0)
		{
			//Regenerate typed classes and drawers from Dev/Templates (same as the Unity menu item).
			var written = ModifiedValues.Dev.TemplateRenderer.GenerateAll(PackageRoot);
			Console.WriteLine(written.Count == 0 ? "Generated files already up to date." : "Generated:\n  " + string.Join("\n  ", written));
			Console.WriteLine("Note: the tests below ran on the previously compiled code; run again to test the regenerated files.\n");
		}
		Tests.All();
		Console.WriteLine($"\n{pass} passed, {fail} failed, {known} known issues");
		foreach (var f in failures) Console.WriteLine(" - " + f);
		return fail == 0 ? 0 : 1;
	}
}

static class Tests
{
	static void Run(string n, Action a) => T.Run(n, a);
	static void Known(string n, Action a) => T.Known(n, a);

	/// <summary>
	/// Creates a short-lived value depending on a long-lived one (via a dynamic modifier and
	/// a manual dependency), optionally disposes it, and returns only a weak reference to it.
	/// Kept out of line so no local keeps it alive.
	/// </summary>
	[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
	static WeakReference MakeDependent(ModifiedFloat longLived, Modifier<float> longLivedModifier, bool dispose)
	{
		var shortLived = new ModifiedFloat(10);
		shortLived.AddDynamic(longLived);
		shortLived.AddDependency(longLived);
		shortLived.Attach(longLivedModifier);
		_ = shortLived.Value;
		if (dispose) shortLived.Dispose();
		return new WeakReference(shortLived);
	}

	static bool IsCollected(WeakReference wr)
	{
		for (int i = 0; i < 3 && wr.IsAlive; i++)
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
		}
		return !wr.IsAlive;
	}

	public static void All()
	{
		Console.WriteLine("== Basics ==");
		Run("base value, implicit conversions, ToString", () =>
		{
			ModifiedFloat f = 10f;
			float v = f;
			T.Eq(v, 10f, "implicit to T");
			T.Eq(f.BaseValue, 10f, "BaseValue");
			T.Eq(f.ToString(), 10f.ToString(), "ToString");
			T.True(f.Init, "Init");
			ModifiedValue<string> s = new ModifiedValue<string>((string)null);
			T.Eq(s.ToString(), null, "null ToString");
		});

		Run("all Modify* shorthands", () =>
		{
			var f = new ModifiedFloat(10);
			f.ModifyFromBase(b => b + 1); T.Eq(f.Value, 11f, "FromBase");
			f.DetachAll(); f.ModifyFromLatest(l => l * 2); T.Eq(f.Value, 20f, "FromLatest");
			f.DetachAll(); f.ModifyFromLayerStart(s => s + 3); T.Eq(f.Value, 13f, "FromLayerStart");
			f.DetachAll(); f.ModifyFromBaseAndLayerStart((b, s) => b + s); T.Eq(f.Value, 20f, "FromBaseAndLayerStart");
			f.DetachAll(); f.ModifyFromBaseAndLatest((b, l) => b * l); T.Eq(f.Value, 100f, "FromBaseAndLatest");
			f.DetachAll(); f.ModifyFromLayerStartAndLatest((s, l) => s - l + 7); T.Eq(f.Value, 7f, "FromLayerStartAndLatest");
			f.DetachAll(); f.Modify((b, s, l) => b + s + l); T.Eq(f.Value, 30f, "Modify");
		});

		Run("default order within layer: Set, AddFraction, Mul, Add, Cap", () =>
		{
			var f = new ModifiedFloat(10);
			f.MaxCap(100);
			f.Add(5);
			f.Mul(2);
			f.AddFraction(0.5f);
			f.Set(20);
			// Set 20 -> +0.5*layerStart(10)=25 -> *2=50 -> +5=55 (AddFraction is relative to layer start, per README)
			T.Eq(f.Value, 55f, "value");
			f.Mul(3); // 25*2*3=150 +5 -> cap 100
			T.Eq(f.Value, 100f, "capped");
		});

		Run("AddFraction uses layer start, AddFractionBase uses base", () =>
		{
			var f = new ModifiedFloat(10);
			f.Add(10, layer: 0);
			f.AddFraction(1f, layer: 1);     // + layerStart(20) => 40
			f.AddFractionBase(1f, layer: 1); // + base(10) => 50
			T.Eq(f.Value, 50f, "value");
		});

		Run("layers applied ascending regardless of attach order", () =>
		{
			var f = new ModifiedFloat(1);
			f.Mul(10, layer: 5);
			f.Add(1, layer: -3);
			T.Eq(f.Value, 20f, "(1+1)*10");
		});

		Run("priority: only highest priority per layer applies", () =>
		{
			var f = new ModifiedFloat(10);
			f.Add(1, priority: 0);
			f.Add(100, priority: 2);
			f.Add(200, priority: 2);
			f.Add(5, priority: 0, layer: 1); // other layer unaffected
			T.Eq(f.Value, 315f, "value");
		});

		Run("custom Order", () =>
		{
			var f = new ModifiedFloat(10);
			f.Mul(2, order: 1);
			f.Add(5, order: 0);
			T.Eq(f.Value, 30f, "(10+5)*2");
		});

		Run("inactive modifiers ignored; inactive high-prio doesn't block", () =>
		{
			var f = new ModifiedFloat(10);
			f.Add(1);
			var hi = f.Add(100, priority: 5);
			hi.Active = false;
			T.Eq(f.Value, 11f, "inactive hi ignored");
			T.Eq(f.ActiveModifiers.Count, 1, "ActiveModifiers");
			T.Eq(f.InactiveModifiers.Count, 1, "InactiveModifiers");
			hi.Active = true;
			T.Eq(f.Value, 110f, "hi active");
		});

		Run("ValueUpToLayer", () =>
		{
			var f = new ModifiedFloat(1);
			f.Add(1, layer: 0); f.Mul(3, layer: 1); f.Add(100, layer: 2);
			T.Eq(f.ValueUpToLayer(0), 2f, "<=0");
			T.Eq(f.ValueUpToLayer(1), 6f, "<=1");
			T.Eq(f.ValueUpToLayer(-1), 1f, "<=-1");
			T.Eq(f.Value, 106f, "all");
		});

		Run("MinCapFinal/MaxCapFinal apply after everything, beat priority", () =>
		{
			var f = new ModifiedFloat(10);
			f.MaxCapFinal(50);
			f.Add(1000, priority: 999, layer: 999);
			T.Eq(f.Value, 50f, "max final");
			var g = new ModifiedFloat(10);
			g.MinCapFinal(0);
			g.Add(-1000, priority: 5, layer: 50);
			T.Eq(g.Value, 0f, "min final");
		});

		Console.WriteLine("== Dirty flag ==");
		Run("lazy evaluation: op only re-run when dirty", () =>
		{
			int calls = 0;
			var f = new ModifiedFloat(10);
			f.ModifyFromLatest(l => { calls++; return l + 1; });
			_ = f.Value; _ = f.Value; _ = f.Value;
			T.Eq(calls, 1, "calls");
			T.True(!f.IsDirty, "not dirty after read");
			f.BaseValue = 20;
			T.True(f.IsDirty, "dirty after base set");
			T.Eq(f.Value, 21f, "value");
			T.Eq(calls, 2, "calls after change");
		});

		Run("every modifier property change marks dirty", () =>
		{
			var f = new ModifiedFloat(10);
			var m = f.Add(1);
			void Check(Action a, string what) { _ = f.Value; T.True(!f.IsDirty, "clean"); a(); T.True(f.IsDirty, what); }
			Check(() => m.Active = false, "Active");
			Check(() => m.Priority = 3, "Priority");
			Check(() => m.Layer = 3, "Layer");
			Check(() => m.Order = 3, "Order");
			Check(() => m.Operation = (a, b, c) => c, "Operation");
			Check(() => m.SetOperationFromBase(b => b), "SetOperationFromBase");
			Check(() => m.SetOperationFromIgnored(() => 0), "SetOperationFromIgnored");
			Check(() => f.Detach(m), "Detach");
			Check(() => f.Attach(m), "Attach");
			Check(() => f.BaseValue = 1, "BaseValue");
			Check(() => f.BaseValueGetter = () => 2, "BaseValueGetter");
		});

		Run("BecameDirty fires on change", () =>
		{
			var f = new ModifiedFloat(10);
			int n = 0; f.BecameDirty += (s, e) => n++;
			var m = f.Add(1); m.Active = false; f.BaseValue = 3;
			T.True(n >= 3, $"fired {n} times");
		});

		Run("external BaseValueGetter change detected on read", () =>
		{
			float ext = 5;
			var f = new ModifiedFloat(() => ext);
			f.Mul(2);
			T.Eq(f.Value, 10f, "first");
			ext = 7;
			T.Eq(f.Value, 14f, "after ext change");
		});

		Run("UpdateEveryTime picks up impure operation", () =>
		{
			float ext = 1;
			var f = new ModifiedFloat(0, updateEveryTime: true);
			f.ModifyFromLatest(l => l + ext);
			T.Eq(f.Value, 1f, "first");
			ext = 9;
			T.Eq(f.Value, 9f, "second");
			var g = new ModifiedFloat(0);
			g.ModifyFromLatest(l => l + ext);
			_ = g.Value; ext = 3;
			T.Eq(g.Value, 9f, "without UpdateEveryTime stays cached");
		});

		Run("detached modifier no longer dirties value (no leaked handler)", () =>
		{
			var f = new ModifiedFloat(10);
			var m = f.Add(1);
			f.Detach(m);
			_ = f.Value;
			m.Active = false; m.Order = 5;
			T.True(!f.IsDirty, "still clean");
			T.Eq(m.GetAttachedModValues().Count, 0, "no attached");
		});

		Console.WriteLine("== Attach/Detach ==");
		Run("duplicate attach rejected", () =>
		{
			var f = new ModifiedFloat(10);
			var m = ModifiedFloat.TemplateAdd(1);
			T.True(f.Attach(m), "first");
			T.True(!f.Attach(m), "second");
			T.Eq(f.Modifiers.Count, 1, "count");
			T.Eq(f.Value, 11f, "applied once");
		});

		Run("Detach / DetachAll / DetachWhere return values", () =>
		{
			var f = new ModifiedFloat(10);
			var a = f.Add(1); var b = f.Add(2); var c = f.Mul(3);
			T.True(f.Detach(a), "detach a");
			T.True(!f.Detach(a), "detach a again");
			T.True(f.DetachWhere(m => m.Order == DefaultOrders.Mul), "detachwhere");
			T.True(!f.DetachWhere(m => m.Order == DefaultOrders.Mul), "detachwhere none");
			T.Eq(f.Value, 12f, "value");
			T.True(f.DetachAll(), "detachall");
			T.True(!f.DetachAll(), "detachall empty");
			T.Eq(f.Value, 10f, "base");
		});

		Run("one modifier on many values: GetAttachedModValues / DetachFromAll / DetachFrom", () =>
		{
			var a = new ModifiedFloat(1); var b = new ModifiedFloat(2); var c = new ModifiedFloat(3);
			var m = ModifiedFloat.TemplateMul(10);
			a.Attach(m); b.Attach(m); c.Attach(m);
			T.Eq(m.GetAttachedModValues().Count, 3, "attached");
			m.DetachFrom(b);
			T.Eq(b.Value, 2f, "b detached");
			T.Eq(m.GetAttachedModValues().Count, 2, "attached after DetachFrom");
			m.Active = false;
			T.Eq(a.Value + c.Value, 4f, "both inactive");
			m.Active = true;
			m.DetachFromAll();
			T.Eq(a.Value + c.Value, 4f, "detached all");
			T.Eq(m.GetAttachedModValues().Count, 0, "none attached");
		});

		Run("Copy is unattached, keeps props and Active", () =>
		{
			var f = new ModifiedFloat(10);
			var m = f.Mul(2, priority: 3, layer: 4, order: 5);
			m.Active = false;
			var c = m.Copy();
			T.Eq(c.GetAttachedModValues().Count, 0, "unattached");
			T.Eq((c.Priority, c.Layer, c.Order, c.Active), (3, 4, 5, false), "props");
			c.Active = true; f.Attach(c);
			T.Eq(f.Value, 20f, "copy works");
		});

		Run("Set / SetDynamic / TemplateSet", () =>
		{
			var f = new ModifiedFloat(10);
			f.Add(1);
			var s = f.Set(50);
			T.Eq(f.Value, 51f, "Set then Add");
			f.Detach(s);
			var src = new ModifiedFloat(7);
			f.SetDynamic(src);
			T.Eq(f.Value, 8f, "SetDynamic");
			src.BaseValue = 70;
			T.True(f.IsDirty, "dirty via dependency");
			T.Eq(f.Value, 71f, "SetDynamic updated");
		});

		Console.WriteLine("== Dependencies ==");
		Run("AddDependency propagates dirty, Remove stops it", () =>
		{
			var speed = new ModifiedFloat(5);
			var dist = new ModifiedFloat(() => speed * 2);
			T.True(dist.AddDependency(speed), "add");
			T.True(!dist.AddDependency(speed), "add dup");
			_ = dist.Value;
			speed.Mul(3);
			T.True(dist.IsDirty, "dirty");
			T.Eq(dist.Value, 30f, "value");
			T.True(dist.RemoveDependency(speed), "remove");
			T.True(!dist.RemoveDependency(speed), "remove again");
			_ = dist.Value; speed.Add(1);
			T.True(!dist.IsDirty, "not dirty after remove");
			T.Eq(dist.Value, 32f, "but still recomputes on read via base compare");
			T.Throws<ArgumentNullException>(() => dist.AddDependency(null), "null");
		});

		Run("ctor with dependency; RemoveAllDependencies", () =>
		{
			var a = new ModifiedFloat(1); var b = new ModifiedFloat(2);
			var c = new ModifiedFloat(() => a + b, a);
			c.AddDependency(b);
			T.Eq(c.Dependencies.Count, 2, "deps");
			T.Eq(c.RemoveAllDependencies(), 2, "removed");
			T.Eq(c.Dependencies.Count, 0, "none");
		});

		Run("dependency chain a->b->c", () =>
		{
			var a = new ModifiedFloat(1);
			var b = new ModifiedFloat(() => a * 2, a);
			var c = new ModifiedFloat(() => b + 1, b);
			T.Eq(c.Value, 3f, "init");
			a.Add(1);
			T.True(c.IsDirty, "c dirty");
			T.Eq(c.Value, 5f, "propagated");
		});

		Run("dynamic modifier: updates, tracks & releases dependency", () =>
		{
			var bonus = new ModifiedFloat(5);
			var f = new ModifiedFloat(10);
			var m = f.AddDynamic(bonus);
			T.Eq(f.Value, 15f, "init");
			T.Eq(f.Dependencies.Count, 1, "dep tracked");
			int n = 0; f.BecameDirty += (s, e) => n++;
			bonus.Mul(2);
			T.True(n > 0 && f.IsDirty, "BecameDirty fired");
			T.Eq(f.Value, 20f, "updated");
			f.Detach(m);
			T.Eq(f.Dependencies.Count, 0, "released");
			_ = f.Value; bonus.Add(1);
			T.True(!f.IsDirty, "no longer dirtied");
		});

		Run("refcount: manual + modifier dependency on same value", () =>
		{
			var bonus = new ModifiedFloat(5);
			var f = new ModifiedFloat(10);
			f.AddDependency(bonus);
			var m = f.AddDynamic(bonus);
			f.RemoveDependency(bonus);
			_ = f.Value; bonus.Add(1);
			T.True(f.IsDirty, "still subscribed via modifier");
			f.Detach(m);
			T.Eq(f.Dependencies.Count, 0, "gone");
			int handlers = 0; _ = f.Value;
			f.BecameDirty += (s, e) => handlers++;
			bonus.Add(1);
			T.Eq(handlers, 0, "fully unsubscribed");
		});

		Run("two dynamic mods with same dependency; detach one", () =>
		{
			var bonus = new ModifiedFloat(1);
			var f = new ModifiedFloat(0);
			var m1 = f.AddDynamic(bonus); var m2 = f.MulDynamic(bonus);
			f.Detach(m1);
			_ = f.Value; bonus.BaseValue = 4;
			T.True(f.IsDirty, "still dirty via m2");
			T.Eq(f.Value, 0f, "0*4");
		});

		Run("template dynamic shared across values; detach from one", () =>
		{
			var amt = new ModifiedFloat(2);
			var m = ModifiedFloat.TemplateMulDynamic(amt);
			var a = new ModifiedFloat(1); var b = new ModifiedFloat(10);
			a.Attach(m); b.Attach(m);
			T.Eq(a.Value + b.Value, 22f, "init");
			a.Detach(m);
			_ = b.Value; _ = a.Value;
			amt.BaseValue = 3;
			T.True(b.IsDirty && !a.IsDirty, "only b dirty");
			T.Eq(b.Value, 30f, "b");
		});

		Run("Modifier.AddDependency/RemoveDependency after attach", () =>
		{
			var ext = new ModifiedFloat(1);
			var f = new ModifiedFloat(0);
			var m = f.ModifyFromLatest(l => l + ext);
			_ = f.Value; ext.BaseValue = 2;
			T.True(!f.IsDirty, "not tracked yet");
			T.True(m.AddDependency(ext), "add");
			T.True(!m.AddDependency(ext), "dup");
			_ = f.Value; ext.BaseValue = 3;
			T.True(f.IsDirty, "tracked");
			T.Eq(f.Value, 3f, "value");
			T.True(m.RemoveDependency(ext), "remove");
			ext.BaseValue = 4;
			T.True(!f.IsDirty, "untracked");
			T.Throws<ArgumentNullException>(() => m.AddDependency(null), "null");
		});

		Run("Copy keeps modifier dependencies", () =>
		{
			var amt = new ModifiedFloat(2);
			var c = ModifiedFloat.TemplateAddDynamic(amt).Copy();
			var f = new ModifiedFloat(0); f.Attach(c);
			T.Eq(f.Dependencies.Count, 1, "dep");
			_ = f.Value; amt.BaseValue = 5;
			T.Eq(f.Value, 5f, "value");
		});

		Run("all float Dynamic variants follow their source", () =>
		{
			var amt = new ModifiedFloat(0.5f);
			var f = new ModifiedFloat(10);
			f.AddFractionDynamic(amt);
			f.AddFractionBaseDynamic(amt);
			T.Eq(f.Value, 20f, "10+5+5");
			f.DetachAll();
			f.MinCapDynamic(amt); f.MaxCapDynamic(amt);
			amt.BaseValue = 4;
			T.Eq(f.Value, 4f, "caps");
			f.DetachAll(); f.MinCapFinalDynamic(amt); f.BaseValue = 1;
			T.Eq(f.Value, 4f, "min final dyn");
			f.DetachAll(); f.MaxCapFinalDynamic(amt); f.BaseValue = 10;
			T.Eq(f.Value, 4f, "max final dyn");
		});

		Console.WriteLine("== Preview ==");
		Run("Preview methods don't mutate", () =>
		{
			var f = new ModifiedFloat(10);
			var a = f.Add(5);
			var b = ModifiedFloat.TemplateMul(2);
			var inactive = ModifiedFloat.TemplateMul(100); inactive.Active = false;
			T.Eq(f.PreviewValue(b), 25f, "attach");
			T.Eq(f.PreviewValueDetach(a), 10f, "detach");
			T.Eq(f.PreviewValue(b, a), 20f, "attach+detach");
			T.Eq(f.PreviewValue(inactive), 15f, "inactive ignored");
			T.Eq(f.PreviewValue(a), 15f, "duplicate not doubled");
			var g = new ModifierGroup { b, inactive };
			T.Eq(f.PreviewValue(g), 25f, "group");
			T.Eq(f.PreviewValueDetach(new ModifierGroup { a }), 10f, "group detach");
			T.Eq(f.PreviewValue(g, new ModifierGroup { a }), 20f, "group both");
			T.Eq(f.Value, 15f, "unchanged");
			T.Eq(f.Modifiers.Count, 1, "no attach");
		});

		Console.WriteLine("== ModifierGroup ==");
		Run("group ops", () =>
		{
			var f = new ModifiedFloat(10); var g2 = new ModifiedFloat(1);
			var add = ModifiedFloat.TemplateAdd(5); var mul = ModifiedFloat.TemplateMul(2);
			var grp = new ModifierGroup();
			T.True(grp.IsEmpty, "empty");
			grp += add; grp += mul; grp += add;
			T.Eq(grp.Modifiers.Count, 2, "no dup");
			grp.Attach(f); grp.Attach(g2);
			T.Eq(f.Value, 25f, "attached");
			grp.SetInactive(); T.Eq(f.Value, 10f, "inactive"); T.Eq(grp.InactiveModifiers.Count, 2, "inactive list");
			grp.SetActive(); T.Eq(f.Value, 25f, "active"); T.Eq(grp.ActiveModifiers.Count, 2, "active list");
			grp.Detach(f); T.Eq(f.Value, 10f, "detached f"); T.Eq(g2.Value, 7f, "g2 still");
			grp.Attach(f);
			grp.DetachWhere(m => m == mul);
			T.Eq(f.Value + g2.Value, 21f, "DetachWhere");
			T.Eq(grp.Modifiers.Count, 2, "DetachWhere keeps in group");
			grp.RemoveAndDetachWhere(m => m == add);
			T.Eq(f.Value + g2.Value, 11f, "RemoveAndDetachWhere");
			T.Eq(grp.Modifiers.Count, 1, "removed");
			grp -= mul; T.True(grp.IsEmpty, "-=");
			int n = 0; grp += add; grp.ForEach(m => n++); foreach (var m in grp) n++;
			T.Eq(n, 2, "ForEach+enumerate");
			grp.Attach(f); grp.ClearAndDetach();
			T.Eq(f.Value, 10f, "ClearAndDetach");
			T.True(grp.IsEmpty, "cleared");
			grp += add; f.Attach(add); grp.Clear();
			T.Eq(f.Value, 15f, "Clear doesn't detach");
			grp += add; grp.DetachFromAll();
			T.Eq(f.Value, 10f, "DetachFromAll");
		});

		Console.WriteLine("== ModifiedBool ==");
		Run("bool ops & order", () =>
		{
			var b = new ModifiedBool(true);
			b.Not(); T.Eq(b.Value, false, "Not");
			b.Or(true); T.Eq(b.Value, true, "Not then Or");
			b.DetachAll(); b.And(false); T.Eq(b.Value, false, "And");
			b.DetachAll(); b.Xor(true); T.Eq(b.Value, false, "Xor");
			b.DetachAll(); b.BaseValue = false; b.Imply(false); T.Eq(b.Value, true, "F->F");
			b.DetachAll(); b.BaseValue = true; b.Imply(false); T.Eq(b.Value, false, "T->F");
		});
		Run("bool dynamic ops", () =>
		{
			var o = new ModifiedBool(false);
			var b = new ModifiedBool(true);
			b.AndDynamic(o); T.Eq(b.Value, false, "AndDyn"); o.BaseValue = true; T.Eq(b.Value, true, "AndDyn upd");
			b.DetachAll(); b.OrDynamic(o); o.BaseValue = false; b.BaseValue = false; T.Eq(b.Value, false, "OrDyn");
			b.DetachAll(); b.XorDynamic(o); o.BaseValue = true; T.Eq(b.Value, true, "XorDyn");
			b.DetachAll(); b.BaseValue = true; b.ImplyDynamic(o); o.BaseValue = false; T.True(b.IsDirty, "dirty"); T.Eq(b.Value, false, "ImplyDyn");
			ModifiedBool imp = false; T.Eq((bool)imp, false, "implicit");
		});

		Console.WriteLine("== Integer types ==");
		Run("int basic ops", () =>
		{
			var i = new ModifiedInt(10);
			i.Add(5); i.Mul(2); i.AddMultiple(1); i.AddMultipleBase(1, layer: 1);
			// layer0: AddMultiple(10)=20, Mul=40, Add=45; layer1: +base 10 => 55
			T.Eq(i.Value, 55, "value");
			i.DetachAll(); i.Add(-100); i.MinCap(0); T.Eq(i.Value, 0, "mincap");
			i.DetachAll(); i.MaxCapFinal(3); i.Add(100, layer: 9); T.Eq(i.Value, 3, "maxcapfinal");
		});

		Run("int MulFloat rounding modes", () =>
		{
			int Mf(int b, float a, RoundingMode r) { var i = new ModifiedInt(b); i.MulFloat(a, rounding: r); return i.Value; }
			T.Eq(Mf(5, 0.5f, RoundingMode.Round), 3, "2.5 round");
			T.Eq(Mf(-5, 0.5f, RoundingMode.Round), -3, "-2.5 round");
			T.Eq(Mf(5, 0.5f, RoundingMode.Floor), 2, "floor");
			T.Eq(Mf(-5, 0.5f, RoundingMode.Floor), -3, "-floor");
			T.Eq(Mf(5, 0.5f, RoundingMode.Ceil), 3, "ceil");
			T.Eq(Mf(-5, 0.5f, RoundingMode.Truncate), -2, "trunc");
			T.Eq(Mf(10, 1.5f, RoundingMode.Round), 15, "1.5x");
			T.Eq(Mf(int.MaxValue, 2f, RoundingMode.Round), int.MaxValue, "clamp max");
			T.Eq(Mf(int.MaxValue, -2f, RoundingMode.Round), int.MinValue, "clamp min");
			T.Eq(Mf(10, float.NaN, RoundingMode.Round), 0, "NaN");
			T.Eq(Mf(10, float.PositiveInfinity, RoundingMode.Round), int.MaxValue, "inf");
			T.Eq(Mf(0, float.PositiveInfinity, RoundingMode.Round), 0, "0*inf=NaN->0");
		});

		Run("int AddMultipleFloat / BaseFloat / dynamic", () =>
		{
			var i = new ModifiedInt(10);
			i.Add(10, layer: 0);
			i.AddMultipleFloat(0.25f, layer: 1);     // 20 + 5 = 25
			i.AddMultipleBaseFloat(0.25f, layer: 1); // + 2.5 -> 27.5 round -> 28
			T.Eq(i.Value, 28, "value");
			var amt = new ModifiedFloat(0.5f);
			var j = new ModifiedInt(10);
			j.MulFloatDynamic(amt); T.Eq(j.Value, 5, "mulfloat dyn");
			amt.BaseValue = 2; T.Eq(j.Value, 20, "updated");
			j.DetachAll(); j.AddMultipleFloatDynamic(amt); T.Eq(j.Value, 30, "addmult dyn");
			j.DetachAll(); j.AddMultipleBaseFloatDynamic(amt); amt.BaseValue = 1; T.Eq(j.Value, 20, "addmultbase dyn");
			var d = new ModifiedInt(3); j.DetachAll(); j.AddMultipleDynamic(d); j.MulDynamic(d); j.AddDynamic(d); j.AddMultipleBaseDynamic(d, layer: 1);
			// (10 + 30)*3 + 3 = 123 ; layer1 + 3*10 = 153
			T.Eq(j.Value, 153, "int dynamics");
		});

		Run("uint clamps negatives to 0", () =>
		{
			var u = new ModifiedUint(10);
			u.MulFloat(-1f); T.Eq(u.Value, 0u, "neg->0");
			u.DetachAll(); u.MulFloat(0.75f, rounding: RoundingMode.Floor); T.Eq(u.Value, 7u, "floor");
		});

		Run("long / ulong", () =>
		{
			var l = new ModifiedLong(long.MaxValue / 2);
			l.MulFloat(4f); T.Eq(l.Value, long.MaxValue, "long clamp");
			var ul = new ModifiedUlong(5); ul.Add(5); ul.Mul(3); T.Eq(ul.Value, 20ul, "ulong: 5*3+5");
			ul.DetachAll(); ul.MulFloat(1e30f); T.Eq(ul.Value, ulong.MaxValue, "ulong clamp");
		});

		Console.WriteLine("== Double / Decimal ==");
		Run("double", () =>
		{
			var d = new ModifiedDouble(10); d.AddFraction(0.1); d.Mul(2); d.Add(1); d.MaxCap(100);
			T.Eq(d.Value, 23.0, "value");
		});
		Run("decimal", () =>
		{
			var d = new ModifiedDecimal(10m); d.AddFraction(0.1m); d.Mul(2m); d.Add(0.01m);
			T.Eq(d.Value, 22.01m, "value");
			var amt = new ModifiedDecimal(1m); d.AddDynamic(amt); amt.BaseValue = 2m; T.Eq(d.Value, 24.01m, "dyn");
		});

		Console.WriteLine("== Generic ModifiedValue<T> ==");
		Run("custom T (string)", () =>
		{
			var s = new ModifiedValue<string>("a");
			s.ModifyFromLatest(x => x + "b", layer: 1);
			s.ModifyFromLatest(x => x + "c", layer: 0);
			T.Eq(s.Value, "acb", "layers");
			var src = new ModifiedValue<string>("X");
			s.SetDynamic(src);
			T.Eq(s.Value, "Xcb", "SetDynamic");
			src.BaseValue = "Y"; T.Eq(s.Value, "Ycb", "updated");
		});

		Console.WriteLine("== Circular dependencies ==");
		Run("self dependency rejected", () =>
		{
			var f = new ModifiedFloat(1);
			T.Throws<CircularDependencyException>(() => f.AddDependency(f), "AddDependency(self)");
			T.Throws<CircularDependencyException>(() => f.AddDynamic(f), "AddDynamic(self)");
			T.Eq(f.Modifiers.Count, 0, "nothing attached");
			T.Eq(f.Dependencies.Count, 0, "no deps");
			T.Eq(f.Value, 1f, "value fine");
			T.True(new CircularDependencyException("x") is InvalidOperationException, "is InvalidOperationException");
		});

		Run("direct and transitive manual cycles rejected, state unchanged", () =>
		{
			var a = new ModifiedFloat(1); var b = new ModifiedFloat(2); var c = new ModifiedFloat(3);
			a.AddDependency(b);
			T.Throws<CircularDependencyException>(() => b.AddDependency(a), "a<->b");
			T.Eq(b.Dependencies.Count, 0, "b untouched");
			b.AddDependency(c);
			T.Throws<CircularDependencyException>(() => c.AddDependency(a), "a->b->c->a");
			T.Eq(c.Dependencies.Count, 0, "c untouched");
			T.True(a.DependsOn(c) && a.DependsOn(b) && !c.DependsOn(a) && !a.DependsOn(a) && !a.DependsOn(null), "DependsOn");
			a.RemoveDependency(b);
			c.AddDependency(a); // no longer a cycle
			T.True(c.DependsOn(a), "allowed after removal");
		});

		Run("dynamic modifier cycles rejected", () =>
		{
			var a = new ModifiedFloat(1); var b = new ModifiedFloat(2);
			b.AddDynamic(a);
			T.Throws<CircularDependencyException>(() => a.AddDynamic(b), "a.AddDynamic(b)");
			T.Eq(a.Modifiers.Count, 0, "not attached");
			var m = ModifiedFloat.TemplateMulDynamic(b);
			T.Throws<CircularDependencyException>(() => a.Attach(m), "Attach template");
			T.Eq(m.GetAttachedModValues().Count, 0, "no subscriptions");
			T.Throws<CircularDependencyException>(() => a.AddDependency(b), "manual dep");
			T.Eq(a.Value + b.Value, 4f, "values fine");
			// mixed: a depends on c via a modifier, c on b manually, b on a dynamically
			var c = new ModifiedFloat(5);
			a.AddDynamic(c);
			T.Throws<CircularDependencyException>(() => c.AddDependency(b), "c->b->a->c");
		});

		Run("Modifier.AddDependency while attached: cycle rejected atomically", () =>
		{
			var a = new ModifiedFloat(1); var other = new ModifiedFloat(10); var b = new ModifiedFloat(2);
			b.AddDependency(a);
			var m = ModifiedFloat.TemplateAdd(1);
			a.Attach(m); other.Attach(m);
			T.Throws<CircularDependencyException>(() => m.AddDependency(b), "m on a depends on b which depends on a");
			T.Eq(m.Dependencies.Count, 0, "modifier untouched");
			T.Eq(other.Dependencies.Count, 0, "other value untouched");
		});

		Run("ModifierGroup.Attach with a cyclic modifier attaches nothing", () =>
		{
			var a = new ModifiedFloat(1); var b = new ModifiedFloat(2);
			b.AddDependency(a);
			var grp = new ModifierGroup { ModifiedFloat.TemplateAdd(1), ModifiedFloat.TemplateAddDynamic(b) };
			T.Throws<CircularDependencyException>(() => grp.Attach(a), "group");
			T.Eq(a.Modifiers.Count, 0, "atomic");
		});

		Run("diamond (shared dependency) is not a cycle", () =>
		{
			var a = new ModifiedFloat(1);
			var b = new ModifiedFloat(0); b.AddDynamic(a);
			var c = new ModifiedFloat(0); c.MulDynamic(a); c.BaseValue = 10;
			var d = new ModifiedFloat(0); d.AddDynamic(b); d.AddDynamic(c);
			T.Eq(d.Value, 11f, "1 + 10");
			a.BaseValue = 2;
			T.True(d.IsDirty, "dirty");
			T.Eq(d.Value, 22f, "2 + 20");
		});

		Run("undeclared self-reads throw instead of stack overflow, value recovers", () =>
		{
			var f = new ModifiedFloat(0);
			f.BaseValueGetter = () => f.Value + 1;
			T.Throws<CircularDependencyException>(() => _ = f.Value, "getter reads own Value");
			f.BaseValue = 5;
			T.Eq(f.Value, 5f, "recovers");
			var m = f.ModifyFromLatest(l => l + f.Value);
			T.Throws<CircularDependencyException>(() => _ = f.Value, "op reads own Value");
			f.Detach(m);
			T.Eq(f.Value, 5f, "recovers after detach");
			var x = new ModifiedFloat(0);
			var y = new ModifiedFloat(() => x.Value);
			x.BaseValueGetter = () => y.Value;
			T.Throws<CircularDependencyException>(() => _ = x.Value, "x<->y getters");
		});

		Run("legit reentrancy: BecameDirty handler reads Value during calculation", () =>
		{
			float ext = 1;
			var bonus = new ModifiedFloat(() => ext);
			var f = new ModifiedFloat(10);
			f.AddDynamic(bonus);
			float seen = -1;
			f.BecameDirty += (s, e) => seen = f.Value;
			T.Eq(f.Value, 11f, "first");
			ext = 5; // bonus detects the change only when read, from inside f's calculation
			f.SetDirty();
			T.Eq(f.Value, 15f, "value");
			T.Eq(seen, 15f, "handler saw updated value");
		});

		Console.WriteLine("== Edge cases ==");
		Run("UseSavedBaseValue restores saved value after a getter", () =>
		{
			var f = new ModifiedFloat(10);
			f.Add(1);
			f.BaseValueGetter = () => 99;
			T.Eq(f.Value, 100f, "getter in use");
			int n = 0; f.BecameDirty += (s, e) => n++;
			f.UseSavedBaseValue();
			T.True(f.IsDirty && n == 1, "dirtied + event");
			T.Eq(f.BaseValue, 10f, "base value after UseSavedBaseValue");
			T.Eq(f.Value, 11f, "value after UseSavedBaseValue");
			f.BaseValue = 20; f.BaseValueGetter = () => 5; f.UseSavedBaseValue();
			T.Eq(f.BaseValue, 20f, "latest saved value kept");
			var g = new ModifiedFloat(() => 7f);
			g.UseSavedBaseValue();
			T.Eq(g.BaseValue, 0f, "getter-constructed value has default saved value");
		});

		Run("attaching a modifier of the wrong type fails at Attach, not later", () =>
		{
			var f = new ModifiedFloat(10);
			var im = ModifiedInt.TemplateAdd(1);
			T.True(!f.CanAttach(im), "CanAttach wrong type");
			T.True(f.CanAttach(ModifiedFloat.TemplateAdd(1)), "CanAttach right type");
			T.True(!f.CanAttach(null), "CanAttach null");
			_ = f.Value;
			T.Throws<ArgumentException>(() => f.Attach(im), "Attach wrong type");
			T.Eq(f.Modifiers.Count, 0, "nothing attached");
			T.True(!f.IsDirty, "not dirtied");
			T.Eq(im.GetAttachedModValues().Count, 0, "no subscriptions");
			T.Eq(f.Value, 10f, "value intact");
			T.Throws<ArgumentNullException>(() => f.Attach(null), "Attach null");
			T.Throws<ArgumentException>(() => f.PreviewValue(im), "Preview wrong type");
			// subclass/base typed values share Modifier<T>
			ModifiedValue<float> generic = new ModifiedValue<float>(1f);
			generic.Attach(ModifiedFloat.TemplateMul(3));
			T.Eq(generic.Value, 3f, "ModifiedValue<float> accepts ModifiedFloat templates");
		});

		Run("ModifierGroup.Attach with a mismatched modifier attaches nothing", () =>
		{
			var f = new ModifiedFloat(10);
			var grp = new ModifierGroup { ModifiedFloat.TemplateAdd(1), ModifiedInt.TemplateAdd(1), ModifiedFloat.TemplateMul(2) };
			T.Throws<ArgumentException>(() => grp.Attach(f), "group attach");
			T.Eq(f.Modifiers.Count, 0, "atomic");
			T.Eq(f.Value, 10f, "value");
		});

		Run("mutating modifiers from a BecameDirty handler during DetachAll", () =>
		{
			var f = new ModifiedFloat(10);
			var a = f.Add(1); var b = f.Add(2); var c = f.Add(3);
			bool once = false;
			f.BecameDirty += (s, e) => { if (!once) { once = true; f.Detach(c); } };
			f.DetachAll();
			T.Eq(f.Modifiers.Count, 0, "all gone");
		});

		Run("SetDirty from inside an operation doesn't recurse forever", () =>
		{
			var f = new ModifiedFloat(10);
			f.ModifyFromLatest(l => { f.SetDirty(); return l + 1; });
			T.Eq(f.Value, 11f, "value");
		});

		Run("equal Order ties apply in attach order (later Set wins)", () =>
		{
			var f = new ModifiedFloat(0);
			f.Set(1); f.Set(2);
			T.Eq(f.Value, 2f, "later set wins");
		});

		Run("tie order stays attach order after detach/attach churn", () =>
		{
			var f = new ModifiedFloat(0);
			var s1 = f.Set(1); f.Set(2); f.Set(3);
			f.Detach(s1);
			f.Set(4); //a HashSet would reuse s1's slot and iterate this first
			T.Eq(f.Value, 4f, "newest set wins");
			var names = f.Modifiers.Select(m => ((Modifier<float>)m).Operation(0, 0, 0)).ToArray();
			T.True(names.SequenceEqual(new[] { 2f, 3f, 4f }), "Modifiers in attach order");
		});

		Run("conflicting MinCap/MaxCap: the one attached last wins", () =>
		{
			var a = new ModifiedFloat(7);
			a.MinCap(10); a.MaxCap(5);
			T.Eq(a.Value, 5f, "max last");
			var b = new ModifiedFloat(7);
			b.MaxCap(5); b.MinCap(10);
			T.Eq(b.Value, 10f, "min last");
		});

		Run("re-attaching moves a modifier to the end of ties", () =>
		{
			var f = new ModifiedFloat(0);
			var s1 = f.Set(1); f.Set(2);
			T.Eq(f.Value, 2f, "before");
			f.Detach(s1); f.Attach(s1);
			T.Eq(f.Value, 1f, "re-attached s1 now last");
		});

		Run("changing Order and back keeps the attach position", () =>
		{
			var f = new ModifiedFloat(0);
			var s1 = f.Set(1); var s2 = f.Set(2);
			s1.Order = DefaultOrders.Set + 1; T.Eq(f.Value, 1f, "s1 moved after");
			s1.Order = DefaultOrders.Set; T.Eq(f.Value, 2f, "back to attach order");
		});

		Run("ModifierGroup attaches in insertion order", () =>
		{
			for (int n = 0; n < 5; n++)
			{
				var f = new ModifiedFloat(0);
				var grp = new ModifierGroup();
				var mods = Enumerable.Range(1, 6).Select(i => ModifiedFloat.TemplateSet(i)).ToList();
				foreach (var m in mods) grp.Add(m);
				grp -= mods[n]; grp += mods[n]; //moves mods[n] to the end of the group
				grp.Attach(f);
				T.Eq(f.Value, (float)(n + 1), $"last added wins ({n})");
				T.True(grp.Modifiers.Last() == mods[n], "group order");
			}
		});

		Run("Preview: previewed modifiers tie after attached ones", () =>
		{
			var f = new ModifiedFloat(0);
			var s1 = f.Set(1);
			T.Eq(f.PreviewValue(ModifiedFloat.TemplateSet(5)), 5f, "previewed set last");
			T.Eq(f.PreviewValue(new Modifier[] { ModifiedFloat.TemplateSet(5), ModifiedFloat.TemplateSet(6) }), 6f, "in given order");
			T.Eq(f.PreviewValue(s1), 1f, "already attached: no change");
			T.Eq(f.Value, 1f, "value untouched");
		});

		Run("base value getter is called once per calculation", () =>
		{
			int calls = 0;
			var f = new ModifiedFloat(() => { calls++; return 10f; });
			f.Add(1); f.Mul(2); f.AddFractionBase(0.5f); f.Add(3, layer: 1);
			calls = 0;
			T.Eq(f.Value, 34f, "value"); //layer 0: (10 + 0.5*10) * 2 + 1 = 31, layer 1: +3
			T.Eq(calls, 1, "getter calls for a recalculation");
			calls = 0;
			T.Eq(f.ValueUpToLayer(0), 31f, "up to layer 0");
			T.Eq(calls, 1, "getter calls for ValueUpToLayer");
			calls = 0;
			f.PreviewValue(ModifiedFloat.TemplateAdd(1));
			T.Eq(calls, 1, "getter calls for PreviewValue");
		});

		Run("every modifier sees the same base value, even with a changing getter", () =>
		{
			float b = 0;
			var f = new ModifiedFloat(() => b += 10); //returns a new value on every call
			f.AddFractionBase(1); f.AddFractionBase(1);
			float v = f.Value;
			T.Eq(v, 3 * b, "base + base + base from one read");
		});

		Run("modifier changes invalidate the cached order", () =>
		{
			var f = new ModifiedFloat(10);
			var add = f.Add(5); var mul = f.Mul(2);
			T.Eq(f.Value, 25f, "mul then add");
			add.Order = DefaultOrders.Mul - 1; T.Eq(f.Value, 30f, "order change");
			add.Layer = 1; add.Order = DefaultOrders.Add; T.Eq(f.Value, 25f, "layer change");
			mul.Priority = -1; f.Add(0); T.Eq(f.Value, 15f, "priority change drops mul");
			mul.Priority = 0; mul.Active = false; T.Eq(f.Value, 15f, "inactive");
			mul.Active = true; T.Eq(f.Value, 25f, "active again");
		});

		Run("generated classes and drawers are up to date with Dev/Templates", () =>
		{
			var stale = new List<string>();
			foreach (var (path, content) in ModifiedValues.Dev.TemplateRenderer.RenderAll(T.PackageRoot))
			{
				if (!System.IO.File.Exists(path) || System.IO.File.ReadAllText(path) != content) stale.Add(System.IO.Path.GetFileName(path));
			}
			T.True(stale.Count == 0, "out of date (edit the template, then run `dotnet run -- --generate` or the Unity menu item): " + string.Join(", ", stale));
		});

		Run("template renderer: placeholders only, unknown placeholders throw", () =>
		{
			string r = ModifiedValues.Dev.TemplateRenderer.Render("class Modified{{TypeName}} : ModifiedValue<{{type}}> { int priority; float MulFloat; }\n", "t.txt", "Long", "long", "\r\n");
			T.True(r.EndsWith("class ModifiedLong : ModifiedValue<long> { int priority; float MulFloat; }\r\n"), "only placeholders replaced: " + r);
			T.True(r.StartsWith("// Generated from Dev/Templates/t.txt"), "header");
			T.True(!r.Replace("\r\n", "").Contains("\n"), "line endings normalized");
			T.Throws<InvalidOperationException>(() => ModifiedValues.Dev.TemplateRenderer.Render("{{Typo}}", "t.txt", "Long", "long", "\n"), "unknown placeholder");
		});

		Run("ValueChanged: without subscribers Value stays lazy", () =>
		{
			int calcs = 0;
			var f = new ModifiedFloat(10);
			f.ModifyFromLatest(l => { calcs++; return l; });
			_ = f.Value; calcs = 0;
			f.Add(1); f.Add(2);
			T.Eq(calcs, 0, "no eager recalculation"); T.True(f.IsDirty, "dirty");
		});

		Run("ValueChanged reports old and new value for each kind of change", () =>
		{
			var dep = new ModifiedFloat(1);
			var f = new ModifiedFloat(10);
			var events = new List<(object sender, float oldV, float newV)>();
			f.ValueChanged += (s, e) => events.Add((s, e.OldValue, e.NewValue));
			var add = f.Add(5);
			T.Eq(events.Count, 1, "attach"); T.True(events[0].sender == f, "sender");
			T.Eq(events[0].oldV, 10f, "old"); T.Eq(events[0].newV, 15f, "new");
			T.True(!f.IsDirty, "recalculated eagerly");
			f.Add(0); T.Eq(events.Count, 1, "no event when value doesn't change");
			f.BaseValue = 20; T.Eq(events.Last().newV, 25f, "BaseValue");
			add.Active = false; T.Eq(events.Last().newV, 20f, "modifier change");
			f.MulDynamic(dep); dep.BaseValue = 3; T.Eq(events.Last().newV, 60f, "through dependency");
			T.Eq(events.Count, 4, "MulDynamic by 1 didn't change the value");
			f.Detach(add); T.Eq(events.Count, 4, "detaching inactive modifier: no change, no event");
			f.DetachAll(); T.Eq(events.Last().newV, 20f, "detach all");
		});

		Run("ValueChanged: unnotified getter changes are reported on the next read", () =>
		{
			float src = 1;
			var f = new ModifiedFloat(() => src);
			float reported = float.NaN;
			f.ValueChanged += (s, e) => reported = e.NewValue;
			src = 7;
			T.True(float.IsNaN(reported), "nobody notified yet");
			T.Eq(f.Value, 7f, "read");
			T.Eq(reported, 7f, "reported on read");
		});

		Run("ValueChanged: a group attach reports each step, ending at the final value", () =>
		{
			var f = new ModifiedFloat(10);
			var news = new List<float>();
			f.ValueChanged += (s, e) => news.Add(e.NewValue);
			var g = new ModifierGroup { ModifiedFloat.TemplateAdd(1), ModifiedFloat.TemplateAdd(2), ModifiedFloat.TemplateMul(2) };
			g.Attach(f);
			T.True(news.SequenceEqual(new[] { 11f, 13f, 23f }), string.Join(",", news)); //Mul applies before Add
		});

		Run("ValueChanged: changes made by handlers are reported too, without recursion", () =>
		{
			var f = new ModifiedFloat(10);
			var news = new List<float>();
			f.ValueChanged += (s, e) => { news.Add(e.NewValue); if (e.NewValue > 100) f.BaseValue = 100; };
			f.Mul(20); //200 -> handler sets base 100 -> 2000 -> base already 100: no further change
			T.True(news.SequenceEqual(new[] { 200f, 2000f }), string.Join(",", news));
			T.Eq(f.Value, 2000f, "consistent");
		});

		Run("ValueChanged: handlers that keep changing the value throw", () =>
		{
			var f = new ModifiedFloat(0);
			bool on = true;
			f.ValueChanged += (s, e) => { if (on) f.BaseValue = f.BaseValue + 1; };
			T.Throws<CircularDependencyException>(() => f.BaseValue = 1, "endless");
			on = false;
		});

		Run("ValueChanged: a change during a calculation is reported with the settled value", () =>
		{
			var f = new ModifiedFloat(10);
			var news = new List<float>();
			f.ValueChanged += (s, e) => news.Add(e.NewValue);
			bool once = false;
			f.ModifyFromLatest(l => { if (!once) { once = true; f.Add(100); } return l + 1; });
			T.Eq(news.Last(), 111f, "final value reported");
			T.True(!news.Contains(11f) || news.IndexOf(11f) < news.Count - 1, "no stale value reported last");
			T.Eq(f.Value, 111f, "value");
		});

		Run("ValueChanged: unsubscribing makes Value lazy again", () =>
		{
			var f = new ModifiedFloat(10);
			int n = 0;
			EventHandler<ValueChangedEventArgs<float>> h = (s, e) => n++;
			f.ValueChanged += h; f.Add(1); T.Eq(n, 1, "subscribed");
			f.ValueChanged -= h; f.Add(1); T.Eq(n, 1, "unsubscribed"); T.True(f.IsDirty, "lazy again");
			f.ValueChanged += h; T.Eq(n, 1, "subscribing doesn't report"); f.Add(1); T.Eq(n, 2, "reports from the value at subscription");
		});

		Run("attached list stays in sync through attach/detach/DetachFromAll/Dispose/groups", () =>
		{
			var a = new ModifiedFloat(1); var b = new ModifiedFloat(2); var c = new ModifiedFloat(3);
			var m = ModifiedFloat.TemplateAdd(1);
			bool Is(params ModifiedValue[] expected) => new HashSet<ModifiedValue>(m.GetAttachedModValues()).SetEquals(expected);
			a.Attach(m); b.Attach(m); c.Attach(m); a.Attach(m);
			T.True(Is(a, b, c), "attached to three (no duplicates)");
			b.Detach(m); T.True(Is(a, c), "detach");
			a.Dispose(); T.True(Is(c), "dispose");
			var g = new ModifierGroup { m };
			g.Attach(a); g.Attach(b); T.True(Is(a, b, c), "group attach");
			g.Detach(a); T.True(Is(b, c), "group detach");
			m.DetachFromAll(); T.True(Is(), "DetachFromAll");
			T.Eq(b.Modifiers.Count + c.Modifiers.Count, 0, "values agree");
			var list = m.GetAttachedModValues(); list.Add(a);
			T.True(Is(), "returned list is a copy");
		});

		Run("external Changed subscribers can't affect the wiring", () =>
		{
			var f = new ModifiedFloat(10);
			var m = f.Add(1);
			int seen = 0; bool dirtyWhenRaised = false;
			m.Changed += (s, e) => { seen++; dirtyWhenRaised = f.IsDirty; };
			_ = f.Value;
			m.Order = 5;
			T.Eq(seen, 1, "Changed raised");
			T.True(dirtyWhenRaised, "value already dirty when Changed is raised");
			T.Eq(f.Value, 11f, "value");
			m.DetachFromAll();
			T.Eq(f.Value, 10f, "detached");
			m.Order = 6;
			T.Eq(seen, 2, "Changed still raised when unattached");
			T.True(!f.IsDirty, "detached value not affected");
		});

		Run("BecameDirty handler detaching values while a modifier reports a change", () =>
		{
			var a = new ModifiedFloat(1); var b = new ModifiedFloat(2); var c = new ModifiedFloat(3);
			var m = ModifiedFloat.TemplateAdd(1);
			a.Attach(m); b.Attach(m); c.Attach(m);
			_ = a.Value; _ = b.Value; _ = c.Value;
			int handled = 0;
			EventHandler h = null;
			h = (s, e) => { handled++; m.DetachFromAll(); m.Order = 1; }; //detaches all and changes again, mid-notification
			a.BecameDirty += (s, e) => h?.Invoke(s, e);
			b.BecameDirty += (s, e) => h?.Invoke(s, e);
			c.BecameDirty += (s, e) => h?.Invoke(s, e);
			m.Order = 5;
			h = null;
			T.Eq(m.GetAttachedModValues().Count, 0, "all detached");
			T.Eq(a.Value + b.Value + c.Value, 6f, "values are just their base values");
			T.True(handled >= 1, "handler ran");
		});

		Run("modifier lists are cached snapshots, rebuilt only on change", () =>
		{
			var f = new ModifiedFloat(10);
			var a = f.Add(1); var b = f.Mul(2);
			var all = f.Modifiers; var act = f.ActiveModifiers; var inact = f.InactiveModifiers;
			T.True(ReferenceEquals(all, f.Modifiers) && ReferenceEquals(act, f.ActiveModifiers) && ReferenceEquals(inact, f.InactiveModifiers), "same objects while unchanged");
			_ = f.Value; f.SetDirty(); a.Order = 5;
			T.True(ReferenceEquals(all, f.Modifiers), "Order change keeps Modifiers");

			b.Active = false;
			T.True(ReferenceEquals(all, f.Modifiers), "Active change keeps Modifiers");
			T.True(!ReferenceEquals(act, f.ActiveModifiers), "Active change rebuilds ActiveModifiers");
			T.Eq(act.Count, 2, "old snapshot unchanged");
			T.Eq(f.ActiveModifiers.Count, 1, "new active"); T.Eq(f.InactiveModifiers.Count, 1, "new inactive");

			var c = f.Add(3);
			T.Eq(all.Count, 2, "old Modifiers snapshot unchanged after attach");
			T.Eq(f.Modifiers.Count, 3, "new snapshot");
			T.True(f.Modifiers[2] == c, "attach order");
			f.Detach(a);
			T.Eq(f.Modifiers.Count, 2, "after detach");

			T.Throws<NotSupportedException>(() => ((IList<Modifier>)f.Modifiers).Add(a), "read-only");
			T.True(!(f.Modifiers is Modifier[]), "not castable to the cached array");

			//Iterating a snapshot while detaching is safe
			foreach (var m in f.Modifiers) f.Detach(m);
			T.Eq(f.Modifiers.Count, 0, "all detached while iterating");
		});

		Run("dependency lists are cached snapshots, rebuilt only on change", () =>
		{
			var x = new ModifiedFloat(1); var y = new ModifiedFloat(2);
			var f = new ModifiedFloat(0);
			f.AddDependency(x);
			var deps = f.Dependencies;
			T.True(ReferenceEquals(deps, f.Dependencies), "same object");
			var m = f.AddDynamic(y);
			T.Eq(deps.Count, 1, "old snapshot unchanged"); T.Eq(f.Dependencies.Count, 2, "modifier dep added");
			var md = m.Dependencies;
			T.True(ReferenceEquals(md, m.Dependencies), "modifier deps same object");
			m.AddDependency(x);
			T.Eq(md.Count, 1, "old modifier snapshot"); T.Eq(m.Dependencies.Count, 2, "new modifier snapshot");
			T.Eq(f.Dependencies.Count, 2, "x refcounted, not duplicated");
			f.Detach(m); T.Eq(f.Dependencies.Count, 1, "y released, x kept (manual)");
			f.RemoveDependency(x); T.Eq(f.Dependencies.Count, 0, "none");
			m.RemoveDependency(y); T.Eq(m.Dependencies.Count, 1, "modifier remove");
		});

		Run("ModifierGroup is an ICollection<Modifier>: typed foreach and LINQ", () =>
		{
			var a = ModifiedFloat.TemplateAdd(1); var b = ModifiedFloat.TemplateMul(2); var c = ModifiedFloat.TemplateAdd(3);
			var g = new ModifierGroup { a, b, c };
			b.Active = false;
			foreach (var m in g) { Modifier typed = m; T.True(typed != null, "typed element"); }
			T.Eq(g.Count(m => m.Active), 2, "LINQ without Cast");
			T.True(g.First() == a && g.Last() == c, "insertion order");
			T.Eq(g.Count, 3, "Count");
			T.True(g.Contains(b) && !g.Contains(ModifiedFloat.TemplateAdd(1)) && !g.Contains(null), "Contains");
			var arr = new Modifier[4]; g.CopyTo(arr, 1);
			T.True(arr[0] == null && arr[1] == a && arr[2] == b && arr[3] == c, "CopyTo");
			T.True(g.Remove(b), "Remove"); T.True(!g.Remove(b), "Remove again"); T.True(!g.Remove(null), "Remove null");
			T.Eq(g.Count, 2, "Count after remove");
			ICollection<Modifier> col = g;
			T.True(!col.IsReadOnly, "not read-only");
			col.Add(a); T.Eq(g.Count, 2, "no duplicates through interface");
			col.Add(b); T.True(g.Last() == b, "added at end");
			T.Throws<ArgumentNullException>(() => g.Add(null), "null rejected");
			var list = new List<Modifier>(g); T.Eq(list.Count, 3, "List from group");
			col.Clear(); T.Eq(g.Count, 0, "Clear"); T.True(g.IsEmpty, "IsEmpty");
		});

		Run("ModifierGroup: removing and adding while iterating is safe", () =>
		{
			var a = ModifiedFloat.TemplateAdd(1); var b = ModifiedFloat.TemplateAdd(2);
			var g = new ModifierGroup { a, b };
			int n = 0;
			foreach (var m in g) { n++; g.Remove(m); g.Add(ModifiedFloat.TemplateAdd(5)); }
			T.Eq(n, 2, "iterated the original two");
			T.Eq(g.Count, 2, "two new ones");
			T.True(!g.Contains(a) && !g.Contains(b), "originals removed");
		});

		Run("ModifierGroup.Modifiers is a cached snapshot", () =>
		{
			var a = ModifiedFloat.TemplateAdd(1); var b = ModifiedFloat.TemplateAdd(2);
			var g = new ModifierGroup { a, b };
			var s = g.Modifiers;
			T.True(ReferenceEquals(s, g.Modifiers), "same object");
			g -= a; T.Eq(s.Count, 2, "old unchanged"); T.Eq(g.Modifiers.Count, 1, "removed");
			g += a; T.True(g.Modifiers.Last() == a, "re-added at end");
			int n = 0; g.ForEach(m => { n++; g -= m; }); T.Eq(n, 2, "ForEach iterates a snapshot");
			g += a; g.Clear(); T.Eq(g.Modifiers.Count, 0, "clear");
			g += b; g.RemoveAndDetachWhere(m => true); T.Eq(g.Modifiers.Count, 0, "remove where");
		});

		Run("reading lists and recalculating doesn't allocate once caches are built", () =>
		{
			var dep = new ModifiedFloat(2);
			var f = new ModifiedFloat(10);
			f.Add(1); f.Mul(2, layer: 1); f.AddDynamic(dep, priority: 1); f.MaxCap(1000);
			_ = f.Value; _ = f.Modifiers; _ = f.ActiveModifiers; _ = f.InactiveModifiers; _ = f.Dependencies;
			long before = GC.GetAllocatedBytesForCurrentThread();
			float sum = 0;
			for (int i = 0; i < 1000; i++)
			{
				sum += f.Value;
				sum += f.Modifiers.Count + f.ActiveModifiers.Count + f.InactiveModifiers.Count + f.Dependencies.Count;
				f.SetDirty();
				sum += f.Value; //full recalculation
				dep.SetDirty(); //propagates through the dependency
				sum += f.Value;
			}
			long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
			T.Eq(allocated, 0L, $"bytes allocated (sum {sum})");
		});

		Run("Dispose detaches all modifiers and removes all dependencies", () =>
		{
			var dep = new ModifiedFloat(1);
			var manual = new ModifiedFloat(2);
			var f = new ModifiedFloat(10);
			var shared = ModifiedFloat.TemplateAdd(5);
			var other = new ModifiedFloat(0);
			other.Attach(shared); f.Attach(shared);
			f.AddDynamic(dep); f.Mul(2);
			f.AddDependency(manual);
			T.Eq(f.Value, 26f, "before"); //Mul before Add: 10 * 2 + 5 + 1
			T.Eq(f.Dependencies.Count, 2, "deps before");

			f.Dispose();
			T.Eq(f.Modifiers.Count, 0, "no modifiers");
			T.Eq(f.Dependencies.Count, 0, "no dependencies");
			T.Eq(f.Value, 10f, "base value only");
			dep.BaseValue = 100; manual.BaseValue = 100;
			T.True(!f.IsDirty, "no longer notified by dependencies");
			T.Eq(shared.GetAttachedModValues().Count, 1, "shared modifier only on other now");
			T.Eq(other.Value, 5f, "other unaffected");
			shared.Order = 1; T.True(!f.IsDirty, "modifier changes no longer reach it");

			f.Dispose(); //idempotent
			f.Add(1); T.Eq(f.Value, 11f, "still usable");
		});

		Run("Dispose doesn't affect values depending on the disposed one", () =>
		{
			var src = new ModifiedFloat(3);
			var user = new ModifiedFloat(0);
			user.AddDynamic(src);
			src.Add(1);
			T.Eq(user.Value, 4f, "before");
			src.Dispose();
			T.True(user.IsDirty, "notified that src changed");
			T.Eq(user.Value, 3f, "after");
			src.BaseValue = 7;
			T.Eq(user.Value, 7f, "still tracks src");
		});

		Run("without Dispose a dependency keeps its dependents alive; Dispose lets them be collected", () =>
		{
			var longLived = new ModifiedFloat(1);
			var longLivedModifier = ModifiedFloat.TemplateAdd(1);
			T.True(!IsCollected(MakeDependent(longLived, longLivedModifier, dispose: false)), "kept alive (the leak)");
			T.True(IsCollected(MakeDependent(longLived, longLivedModifier, dispose: true)), "collected after Dispose");
			GC.KeepAlive(longLived); GC.KeepAlive(longLivedModifier);
		});

		Run("parameterless constructors create fully initialized values", () =>
		{
			void Check<TV, TValue>(TV mv) where TV : ModifiedValue<TValue>
			{
				T.True(mv.Init, $"{typeof(TV).Name} Init");
				T.True(EqualityComparer<TValue>.Default.Equals(mv.Value, default), $"{typeof(TV).Name} default value");
				T.Eq(mv.Modifiers.Count, 0, $"{typeof(TV).Name} no modifiers");
			}
			Check<ModifiedFloat, float>(new ModifiedFloat());
			Check<ModifiedDouble, double>(new ModifiedDouble());
			Check<ModifiedDecimal, decimal>(new ModifiedDecimal());
			Check<ModifiedInt, int>(new ModifiedInt());
			Check<ModifiedUint, uint>(new ModifiedUint());
			Check<ModifiedLong, long>(new ModifiedLong());
			Check<ModifiedUlong, ulong>(new ModifiedUlong());
			Check<ModifiedBool, bool>(new ModifiedBool());
			Check<ModifiedValue<string>, string>(new ModifiedValue<string>());

			var f = new ModifiedFloat();
			f.BaseValue = 5; f.Add(2);
			T.Eq(f.Value, 7f, "usable");
			var b = new ModifiedBool(); b.Not();
			T.True(b.Value, "bool usable");
		});

		Run("parameterless constructor works like Unity deserialization (fields set afterwards)", () =>
		{
			//Unity calls the parameterless constructor, then writes serialized fields via reflection.
			var f = (ModifiedFloat)Activator.CreateInstance(typeof(ModifiedFloat));
			typeof(ModifiedValue<float>).GetField("_savedBaseValue", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(f, 8f);
			T.Eq(f.Value, 8f, "saved base value from serialization is used");
			f.Mul(2);
			T.Eq(f.Value, 16f, "modifiers work");
		});

		Run("Modifier setters with an unchanged value don't make values dirty", () =>
		{
			var f = new ModifiedFloat(10);
			var g = new ModifiedFloat(() => f.Value, f);
			var m = f.Add(1, priority: 2, layer: 3, order: 4);
			_ = g.Value;
			int dirtied = 0;
			f.BecameDirty += (s, e) => dirtied++;
			m.Active = true; m.Priority = 2; m.Layer = 3; m.Order = 4; m.Operation = m.Operation;
			T.Eq(dirtied, 0, "no events");
			T.True(!f.IsDirty && !g.IsDirty, "not dirty");
			m.Priority = 5; T.Eq(dirtied, 1, "priority change");
			m.Active = false; T.Eq(dirtied, 2, "active change");
			m.Layer = 0; m.Order = 0; T.Eq(dirtied, 4, "layer, order changes");
			m.SetOperationFromLatest(l => l); T.Eq(dirtied, 5, "new operation");
		});

		Run("ToString reads Value once and handles null", () =>
		{
			int calls = 0;
			var f = new ModifiedFloat(() => { calls++; return 2.5f; });
			calls = 0;
			T.Eq(f.ToString(), 2.5f.ToString(), "float");
			T.Eq(calls, 1, "one read");
			var s = new ModifiedValue<string>((string)null);
			T.True(s.ToString() == null, "null");
			s.BaseValue = "hi"; T.Eq(s.ToString(), "hi", "string");
		});

		Run("a dependency changed by an operation after it was read keeps the value dirty", () =>
		{
			var x = new ModifiedFloat(1);
			var f = new ModifiedFloat(0);
			f.AddDynamic(x); //order 3000
			bool once = false;
			f.ModifyFromLatest(l => { if (!once) { once = true; x.BaseValue = 5; } return l; }, order: 5000);
			T.Eq(f.Value, 1f, "first read used x before the change");
			T.True(f.IsDirty, "still dirty");
			T.Eq(f.Value, 5f, "next read sees the change");
			T.True(!f.IsDirty, "clean now");
		});

		Run("lazily detected dependency changes during a read don't leave the value dirty", () =>
		{
			float source = 1;
			var x = new ModifiedFloat(() => source);
			var y = new ModifiedFloat(() => x.Value * 10, x);
			var f = new ModifiedFloat(0);
			f.AddDynamic(y);
			T.Eq(f.Value, 10f, "initial");
			source = 2; //nobody notified: x notices lazily when read
			T.True(!f.IsDirty, "not notified yet");
			T.Eq(f.Value, 10f, "f doesn't know yet (documented: use AddDependency/notify)");
			x.SetDirty();
			T.Eq(f.Value, 20f, "after notify");
			T.True(!f.IsDirty, "clean after transitive read");
			source = 3;
			T.Eq(y.Value, 30f, "reading y directly notices lazily");
			T.True(f.IsDirty, "f notified through y");
			T.Eq(f.Value, 30f, "f updated");
			T.True(!f.IsDirty, "clean");
		});

		Run("an exception in an operation leaves the value dirty, then recovers", () =>
		{
			var f = new ModifiedFloat(10);
			bool fail = true;
			f.ModifyFromLatest(l => fail ? throw new InvalidOperationException() : l + 1);
			T.Throws<InvalidOperationException>(() => _ = f.Value, "throws");
			T.True(f.IsDirty, "still dirty");
			fail = false;
			T.Eq(f.Value, 11f, "recovers without SetDirty");
		});

		Run("attaching a modifier from inside an operation doesn't break the calculation", () =>
		{
			var f = new ModifiedFloat(10);
			bool once = false;
			f.ModifyFromLatest(l => { if (!once) { once = true; f.Add(100); } return l + 1; });
			f.Add(1);
			float first = f.Value;
			T.True(first == 12f || first == 112f, $"first read sane ({first})");
			T.Eq(f.Value, 112f, "next read includes new modifier");
		});

		Run("integer Add/Mul wrap on overflow (documented), *Float variants clamp", () =>
		{
			var i = new ModifiedInt(int.MaxValue);
			i.Add(1); T.Eq(i.Value, int.MinValue, "int add wraps");
			i.MaxCap(100); T.Eq(i.Value, int.MinValue, "cap applies after the wrap");
			var u = new ModifiedUint(uint.MaxValue);
			u.Mul(2); T.Eq(u.Value, uint.MaxValue - 1, "uint mul wraps");
			var c = new ModifiedInt(int.MaxValue);
			c.MulFloat(2f); T.Eq(c.Value, int.MaxValue, "MulFloat clamps");
		});

		Console.WriteLine("== Performance ==");
		Run("a Value read calls the base value getter once, with or without ValueChanged subscribers", () =>
		{
			int calls = 0;
			float source = 5;
			var f = new ModifiedFloat(() => { calls++; return source; });
			f.Add(1);
			_ = f.Value;
			calls = 0; _ = f.Value; T.Eq(calls, 1, "clean read, no subscribers");
			f.ValueChanged += (s, e) => { };
			calls = 0; _ = f.Value; T.Eq(calls, 1, "clean read, subscribed");
			source = 7;
			calls = 0; T.Eq(f.Value, 8f, "getter change seen"); T.Eq(calls, 1, "read after getter change, subscribed");
		});

		Run("saved base value is read without a getter and switches correctly", () =>
		{
			var f = new ModifiedFloat(3);
			T.Eq(f.BaseValueGetter(), 3f, "BaseValueGetter still returns the saved value");
			f.BaseValueGetter = () => 10;
			T.Eq(f.Value, 10f, "getter used");
			f.UseSavedBaseValue();
			T.Eq(f.Value, 3f, "saved value used again");
			f.BaseValue = 4;
			T.Eq(f.Value, 4f, "BaseValue setter");
			T.Eq(f.BaseValueGetter(), 4f, "BaseValueGetter reflects new saved value");
		});

		Run("DependsOn doesn't allocate and stays correct across reuses of its buffers", () =>
		{
			var a = new ModifiedFloat(1); var b = new ModifiedFloat(2); var c = new ModifiedFloat(3); var d = new ModifiedFloat(4);
			c.AddDependency(b); b.AddDependency(a); d.AddDynamic(c);
			T.True(d.DependsOn(a), "transitive");
			T.True(!a.DependsOn(d), "not reverse");
			long before = GC.GetAllocatedBytesForCurrentThread();
			for (int i = 0; i < 100; i++) { _ = d.DependsOn(a); _ = a.DependsOn(d); }
			T.Eq(GC.GetAllocatedBytesForCurrentThread() - before, 0L, "no allocations");
			T.Throws<CircularDependencyException>(() => a.AddDependency(d), "cycle still detected after reuse");
			T.True(d.DependsOn(b) && !b.DependsOn(c), "still correct after the throw");
		});

		Run("ModifierGroup Active/InactiveModifiers are cached snapshots that follow changes", () =>
		{
			var m1 = ModifiedFloat.TemplateAdd(1); var m2 = ModifiedFloat.TemplateAdd(2); var m3 = ModifiedFloat.TemplateAdd(3);
			var g = new ModifierGroup(); g += m1; g += m2; g += m3;
			var active = g.ActiveModifiers;
			T.True(active.SequenceEqual(new Modifier[] { m1, m2, m3 }) && g.InactiveModifiers.Count == 0, "all active");
			T.True(ReferenceEquals(active, g.ActiveModifiers), "same object while nothing changes");
			long before = GC.GetAllocatedBytesForCurrentThread();
			for (int i = 0; i < 100; i++) { _ = g.ActiveModifiers; _ = g.InactiveModifiers; }
			T.Eq(GC.GetAllocatedBytesForCurrentThread() - before, 0L, "no allocations while unchanged");
			m2.Active = false;
			T.True(g.ActiveModifiers.SequenceEqual(new Modifier[] { m1, m3 }), "follows Active change");
			T.True(g.InactiveModifiers.SequenceEqual(new Modifier[] { m2 }), "inactive follows too");
			T.True(active.SequenceEqual(new Modifier[] { m1, m2, m3 }), "old snapshot unchanged");
			g.Remove(m1); g.Add(m1);
			T.True(g.ActiveModifiers.SequenceEqual(new Modifier[] { m3, m1 }), "follows remove/add order");
			g.Clear();
			T.True(g.ActiveModifiers.Count == 0 && g.InactiveModifiers.Count == 0, "empty after Clear");
		});
	}
}
