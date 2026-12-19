using magus.battle;
using UnityEngine;
using magus.master;
using magus.ui;
using Cysharp.Threading.Tasks;


namespace magus.debug
{
    /// <summary>
    /// Starts a battle scene without the title flow, with M1's loadout (SPEC.md, Spells): the
    /// Mote, then Fireball (Q), Water Jet (E) and Bubble (R). Opens the combat HUD (falling back to
    /// the old battle view if it hasn't been built), and adds combat feedback and the sandbox spawn
    /// keys if the scene has none.
    /// </summary>
    public class DebugBattleBootstrapper : MonoBehaviour
    {
		private static readonly string[] Loadout =
		{
			"spell_mote",
			"spell_fireball_01",
			"spell_waterjet_01",
			"spell_bubble",
		};

		[SerializeField] private bool _addSandboxTools = true;

		private void Start()
		{
			Init().Forget();
		}

		private async UniTask Init()
		{
			await MasterData.LoadDataAsync();

			var playerController = BattleController.Instance.PlayerController;

			for (int i = 0; i < Loadout.Length; i++)
			{
				var data = MasterData.GetMasterData<SpellMasterData>(Loadout[i]);
				if (data == null)
				{
					Debug.LogError($"[DebugBattleBootstrapper] No spell '{Loadout[i]}'. Run Magus > Addressables > Apply Auto Addressing.");
					continue;
				}
				playerController.SetSpell(i, new UnitSpellInstance(new SpellInfo(data), playerController.Unit));
			}

			await OpenHud(playerController);

			if (_addSandboxTools)
			{
				if (FindAnyObjectByType<CombatFeedback>() == null)
					gameObject.AddComponent<CombatFeedback>();
				if (FindAnyObjectByType<SandboxSpawner>() == null)
					gameObject.AddComponent<SandboxSpawner>();
			}

			BattleController.Instance.InitRequired();
		}

		private static async UniTask OpenHud(magus.chara.PlayerController playerController)
		{
			// The old battle view, if the scene has one, stays closed: the combat HUD replaces it.
			UIManager.Instance.GetView<UIBattleView>()?.Close();
			try
			{
				var hud = await UIManager.Instance.GetOrLoadViewAsync<UICombatHudView>();
				hud.Bind(playerController);
				hud.Open();
			}
			catch (System.Exception e)
			{
				Debug.LogError($"[DebugBattleBootstrapper] No combat HUD: run Magus > UI > Build Combat HUD. ({e.Message})");
			}
		}
	}
}
