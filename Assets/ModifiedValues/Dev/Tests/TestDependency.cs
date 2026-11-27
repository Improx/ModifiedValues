using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ModifiedValues.Dev.Tests
{
	public class TestDependency : MonoBehaviour
	{
		public ModifiedFloat GeneralSpeed = 10;
		public ModifiedFloat AttackSpeed;
		public ModifiedFloat MoveSpeed;

		private void Awake()
		{
			AttackSpeed = new ModifiedFloat(() => GeneralSpeed, GeneralSpeed);
			MoveSpeed = new ModifiedFloat(() => GeneralSpeed, GeneralSpeed);

			Debug.Log("<color=green>Initial values:</color>");
			Debug.Log("AttackSpeed speed:" + AttackSpeed);
			Debug.Log("MoveSpeed speed:" + MoveSpeed);
			Debug.Log("General speed:" + GeneralSpeed);

			Debug.Log("Adding dirty subscriptions.");

			//Subscribing to BecameDirty events, like a UI would
			GeneralSpeed.BecameDirty += (s, e) => Debug.Log("Just modded General speed: " + GeneralSpeed);
			AttackSpeed.BecameDirty += (s, e) => Debug.Log("Just modded Attack speed: " + AttackSpeed);
			MoveSpeed.BecameDirty += (s, e) => Debug.Log("Just modded Move speed: " + MoveSpeed);

			Debug.Log("<color=green>Modifying</color>");

			GeneralSpeed.Add(5);

			Debug.Log("<color=green>Testing that a disposed ModifiedValues ubsibscribes from dependency, by setting a new object:</color>");
			AttackSpeed = new ModifiedFloat(() => GeneralSpeed, GeneralSpeed);
			AttackSpeed.BecameDirty += (s, e) => Debug.Log("Just modded Attack speed: " + AttackSpeed);

			GeneralSpeed.Add(5);

			Debug.Log("<color=green>Testing that detaching a dynamic modifier releases its dependency:</color>");
			ModifiedFloat bonus = 1;
			ModifiedFloat damage = 10;
			int damageDirtyCount = 0;
			damage.BecameDirty += (s, e) => damageDirtyCount++;
			var dyn1 = damage.AddDynamic(bonus);
			var dyn2 = damage.MulDynamic(bonus);
			Debug.Log("Dependencies after 2 dynamic mods on the same source (expect 1): " + damage.Dependencies.Count);
			dyn1.DetachFromAll();
			damageDirtyCount = 0;
			bonus.Add(1);
			Debug.Log("One mod detached, damage still follows bonus (expect 1): " + damageDirtyCount);
			dyn2.DetachFrom(damage);
			damageDirtyCount = 0;
			bonus.Add(1);
			Debug.Log("Both detached, damage no longer follows bonus (expect 0 dirty, 0 deps): " + damageDirtyCount + ", " + damage.Dependencies.Count);

			damage.AddDependency(bonus);
			var dyn3 = damage.AddDynamic(bonus);
			dyn3.DetachFromAll();
			Debug.Log("Manual dependency survives detaching a dynamic mod on the same source (expect 1): " + damage.Dependencies.Count);
			damage.RemoveAllDependencies();
			damageDirtyCount = 0;
			bonus.Add(1);
			Debug.Log("RemoveAllDependencies unsubscribes (expect 0 dirty, 0 deps): " + damageDirtyCount + ", " + damage.Dependencies.Count);

			var template = ModifiedFloat.TemplateAddDynamic(bonus);
			damage.Attach(template);
			damageDirtyCount = 0;
			bonus.Add(1);
			Debug.Log("Template dynamic mod attached manually follows bonus (expect 1): " + damageDirtyCount);
			damage.Detach(template);
		}
	}
}