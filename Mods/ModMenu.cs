using System.Collections.Generic;
using UnityEngine;

// Mod menu v2 pour Samurai vs Zombies 2.
// Place dans : Assets/Scripts/Assembly-CSharp/ModMenu.cs (avec ModConfig.cs)
// Ouvrir : bouton "MOD" en haut a gauche, ou F1 sur PC.
public class ModMenu : MonoBehaviour
{
	private class Track
	{
		public float melee;
		public float bow;
		public float meleeFreq;
		public float bowFreq;
		public float meleeRange;
		public float bowRange;
		public float maxHealth;
		public float speed;
		public float regen;
		public Vector3 scale;
		public bool setInvuln;
		public ModGroup own; // reglages propres a cette unite (spawn custom / equilibre)
	}

	private const string PrefInvuln = "ModMenu_Invuln";

	private static readonly float[] MultSteps = { 0f, 0.1f, 0.25f, 0.5f, 1f, 2f, 3f, 5f, 10f, 30f, 50f, 100f, 250f, 1000f, 5000f };
	private static readonly float[] SpawnSteps = { 1f, 2f, 3f, 5f, 10f, 15f, 20f };
	private static readonly float[] CountSteps = { 1f, 2f, 3f, 5f, 10f, 20f, 50f, 100f, 250f, 500f };
	private static readonly float[] MaxAliveSteps = { 10f, 25f, 50f, 100f, 250f, 1000f, 9999f };
	private static readonly float[] CooldownSteps = { 1f, 2f, 5f, 10f, 100f, 100000f };
	private static readonly float[] SlowSteps = { 0.1f, 0.5f, 1f, 3f, 10f, 100f };
	private static readonly float[] RegenSteps = { 0f, 1f, 5f, 10f, 50f, 100f };
	private static readonly string[] TabNames = { "Argent", "Vagues", "Ennemis", "Allies", "Heros", "Spawn", "Outils" };

	private static ModMenu instance;

	private bool open;
	private int tab;
	private bool dirty;
	private float saveTimer;
	private bool heroInvuln;
	private float invulnTimer;
	private Vector2 scroll;
	private Rect window = new Rect(5f, 45f, 420f, 600f);
	private string status = string.Empty;
	private string customText = "7";

	private string coinsText = string.Empty;
	private string gemsText = string.Empty;
	private string soulsText = string.Empty;
	private string waveText = "100";
	private string heroLvlText = string.Empty;
	private string swordLvlText = string.Empty;
	private string bowLvlText = string.Empty;
	private string armorLvlText = string.Empty;

	// Spawn
	private int spawnMode; // 0 ennemi (cote ennemi), 1 ennemi -> allie, 2 allie (helper)
	private string spawnFilter = string.Empty;
	private string spawnId = string.Empty;
	private string spawnCountText = "1";
	private bool balanced = true;
	private ModGroup custom = new ModGroup();
	private readonly List<string> enemyIds = new List<string>();
	private readonly List<string> helperIds = new List<string>();
	private bool idsLoaded;

	// Suivi des unites
	private readonly Dictionary<Character, Track> tracks = new Dictionary<Character, Track>();
	private float cleanTimer;

	[RuntimeInitializeOnLoadMethod]
	private static void Bootstrap()
	{
		if (instance != null)
		{
			return;
		}
		GameObject gameObject = new GameObject("ModMenu");
		Object.DontDestroyOnLoad(gameObject);
		instance = gameObject.AddComponent<ModMenu>();
	}

	private void Awake()
	{
		heroInvuln = PlayerPrefs.GetInt(PrefInvuln, 0) == 1;
	}

	private bool ProfileReady()
	{
		return Singleton<Profile>.Exists && Singleton<Profile>.Instance.Initialized && !Singleton<Profile>.Instance.Loading;
	}

	private bool InGame()
	{
		return WeakGlobalMonoBehavior<InGameImpl>.Instance != null && WeakGlobalInstance<CharactersManager>.Instance != null;
	}

	// ------------------------------------------------------------------ boucle

	private void Update()
	{
		try
		{
			if (Input.GetKeyDown(KeyCode.F1))
			{
				open = !open;
			}
		}
		catch (System.Exception)
		{
		}

		if (dirty)
		{
			saveTimer -= Time.unscaledDeltaTime;
			if (saveTimer <= 0f)
			{
				ModConfig.Save();
				dirty = false;
			}
		}

		if (!InGame())
		{
			if (tracks.Count > 0)
			{
				tracks.Clear();
			}
			idsLoaded = false;
			return;
		}

		if (heroInvuln)
		{
			invulnTimer -= Time.unscaledDeltaTime;
			if (invulnTimer <= 0f)
			{
				invulnTimer = 1f;
				WeakGlobalMonoBehavior<InGameImpl>.Instance.SetHeroInvulnByDefault(true);
			}
		}

		Sweep();
	}

	private ModGroup GroupOf(Character c)
	{
		if (c.isPlayer)
		{
			return ModConfig.Hero;
		}
		if (c.ownerId == 1)
		{
			return ModConfig.Enemies;
		}
		if (c.ownerId == 0)
		{
			return ModConfig.Allies;
		}
		return null;
	}

	private void Sweep()
	{
		CharactersManager cm = WeakGlobalInstance<CharactersManager>.Instance;
		List<Character> all = cm.allAlive;
		for (int i = 0; i < all.Count; i++)
		{
			Character c = all[i];
			if (c == null || c.isBase || c.controller == null || c.controlledObject == null || c.health <= 0f)
			{
				continue;
			}
			ModGroup g = GroupOf(c);
			if (g == null)
			{
				continue;
			}
			Track t;
			if (!tracks.TryGetValue(c, out t))
			{
				t = Capture(c);
				tracks[c] = t;
			}
			Apply(c, t, g);
		}

		cleanTimer -= Time.unscaledDeltaTime;
		if (cleanTimer <= 0f)
		{
			cleanTimer = 2f;
			HashSet<Character> alive = new HashSet<Character>(all);
			List<Character> remove = new List<Character>();
			foreach (KeyValuePair<Character, Track> kv in tracks)
			{
				if (!alive.Contains(kv.Key))
				{
					remove.Add(kv.Key);
				}
			}
			for (int k = 0; k < remove.Count; k++)
			{
				tracks.Remove(remove[k]);
			}
		}
	}

	private Track Capture(Character c)
	{
		Track t = new Track();
		CharacterStats s = c.stats;
		t.melee = s.meleeAttackDamage;
		t.bow = s.bowAttackDamage;
		t.meleeFreq = c.meleeAttackFrequency;
		t.bowFreq = c.bowAttackFrequency;
		t.meleeRange = c.meleeAttackRange;
		t.bowRange = c.bowAttackRange;
		t.maxHealth = c.maxHealth;
		t.speed = c.controller.speed;
		t.regen = c.autoHealthRecovery;
		t.scale = c.controlledObject.transform.localScale;
		return t;
	}

	private void Apply(Character c, Track t, ModGroup g)
	{
		ModGroup o = t.own;
		float dmg = g.Damage * ((o != null) ? o.Damage : 1f);
		float hp = g.Health * ((o != null) ? o.Health : 1f);
		float spd = g.Speed * ((o != null) ? o.Speed : 1f);
		float atk = Mathf.Max(0.01f, g.AttackSpeed * ((o != null) ? o.AttackSpeed : 1f));
		float rng = g.Range * ((o != null) ? o.Range : 1f);
		float size = Mathf.Max(0.05f, g.Size * ((o != null) ? o.Size : 1f));
		float regen = g.Regen + ((o != null) ? o.Regen : 0f);
		bool immortal = g.Immortal || (o != null && o.Immortal);

		c.meleeDamage = t.melee * dmg;
		c.bowDamage = t.bow * dmg;

		if (t.meleeFreq > 0f)
		{
			c.meleeAttackFrequency = Mathf.Max(0.02f, t.meleeFreq / atk);
		}
		if (t.bowFreq > 0f)
		{
			c.bowAttackFrequency = Mathf.Max(0.02f, t.bowFreq / atk);
		}
		c.meleeAttackRange = t.meleeRange * rng;
		c.bowAttackRange = t.bowRange * rng;

		float targetMax = Mathf.Max(1f, t.maxHealth * hp);
		if (Mathf.Abs(c.maxHealth - targetMax) > 0.01f)
		{
			float ratio = (c.maxHealth > 0f) ? Mathf.Clamp01(c.health / c.maxHealth) : 1f;
			c.maxHealth = targetMax;
			c.health = Mathf.Max(0.1f, targetMax * ratio);
		}

		if (t.regen >= 0f)
		{
			c.autoHealthRecovery = t.regen + c.maxHealth * regen * 0.01f;
		}

		if (t.speed > 0f)
		{
			c.controller.speed = t.speed * spd;
		}

		Vector3 ns = t.scale * size;
		if ((c.controlledObject.transform.localScale - ns).sqrMagnitude > 0.000001f)
		{
			c.controlledObject.transform.localScale = ns;
		}

		if (immortal)
		{
			c.invuln = true;
			t.setInvuln = true;
		}
		else if (t.setInvuln)
		{
			c.invuln = false;
			t.setInvuln = false;
		}
	}

	// ------------------------------------------------------------------ outils UI

	private static string Fmt(float v)
	{
		if (v >= 100000f)
		{
			return "INSTANT";
		}
		return (v >= 100f) ? v.ToString("0") : v.ToString("0.##");
	}

	private static float ParseFloat(string text, float fallback)
	{
		float r;
		return float.TryParse(text, out r) ? r : fallback;
	}

	private static int ParseInt(string text, int fallback)
	{
		int r;
		return int.TryParse(text, out r) ? r : fallback;
	}

	private static int NearestIndex(float v, float[] steps)
	{
		int best = 0;
		float bd = float.MaxValue;
		for (int i = 0; i < steps.Length; i++)
		{
			float d = Mathf.Abs(steps[i] - v);
			if (d < bd)
			{
				bd = d;
				best = i;
			}
		}
		return best;
	}

	private float Row(string label, float value, float[] steps)
	{
		float old = value;
		int idx = NearestIndex(value, steps);
		GUILayout.BeginHorizontal();
		GUILayout.Label(label + "  x" + Fmt(value), GUILayout.Width(165f));
		if (GUILayout.Button("<", GUILayout.Width(30f)))
		{
			value = steps[Mathf.Max(0, idx - 1)];
		}
		float f = GUILayout.HorizontalSlider(idx, 0f, steps.Length - 1, GUILayout.MinWidth(50f));
		int ni = Mathf.RoundToInt(f);
		if (ni != idx)
		{
			value = steps[ni];
		}
		if (GUILayout.Button(">", GUILayout.Width(30f)))
		{
			value = steps[Mathf.Min(steps.Length - 1, idx + 1)];
		}
		if (GUILayout.Button("P", GUILayout.Width(28f)))
		{
			value = Mathf.Max(0f, ParseFloat(customText, value));
		}
		GUILayout.EndHorizontal();
		if (value != old)
		{
			dirty = true;
			saveTimer = 0.5f;
		}
		return value;
	}

	private bool Tog(string label, bool value)
	{
		bool nv = GUILayout.Toggle(value, label);
		if (nv != value)
		{
			dirty = true;
			saveTimer = 0.5f;
		}
		return nv;
	}

	private void Persist(Profile p, string message)
	{
		p.Save();
		status = message + " (sauvegarde)";
	}

	private void Field(string label, int current, ref string text, System.Action<int> setter)
	{
		GUILayout.BeginHorizontal();
		GUILayout.Label(label + " : " + current, GUILayout.MinWidth(140f));
		text = GUILayout.TextField(text, GUILayout.MinWidth(80f));
		if (GUILayout.Button("OK", GUILayout.Width(45f)))
		{
			int v = ParseInt(text, -1);
			if (v >= 0)
			{
				setter(v);
				Persist(Singleton<Profile>.Instance, label + " modifie");
			}
		}
		GUILayout.EndHorizontal();
	}

	private void GroupPanel(ModGroup g, bool showImmortal)
	{
		g.Damage = Row("Degats", g.Damage, MultSteps);
		g.Health = Row("Vie", g.Health, MultSteps);
		g.Speed = Row("Vitesse", g.Speed, MultSteps);
		g.AttackSpeed = Row("Vit. attaque", g.AttackSpeed, MultSteps);
		g.Range = Row("Portee", g.Range, MultSteps);
		g.Size = Row("Taille", g.Size, MultSteps);
		g.Regen = Row("Regen %vie/s", g.Regen, RegenSteps);
		if (showImmortal)
		{
			g.Immortal = Tog("Immortels", g.Immortal);
		}
		if (GUILayout.Button("Reset ce groupe"))
		{
			g.Reset();
			dirty = true;
			saveTimer = 0.2f;
		}
	}

	// ------------------------------------------------------------------ fenetre

	private void OnGUI()
	{
		float scale = (Screen.dpi > 0f) ? Mathf.Clamp(Screen.dpi / 160f, 1f, 3f) : 1f;
		GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

		if (GUI.Button(new Rect(5f, 5f, 60f, 34f), open ? "X" : "MOD"))
		{
			open = !open;
		}
		if (!open)
		{
			return;
		}
		window.width = Mathf.Min(460f, Screen.width / scale - 10f);
		window.height = Mathf.Min(640f, Screen.height / scale - 50f);
		window = GUI.Window(98765, window, DrawWindow, "Mod Menu");
	}

	private void DrawWindow(int id)
	{
		if (!ProfileReady())
		{
			GUILayout.Label("Profil pas encore charge...");
			GUI.DragWindow();
			return;
		}

		tab = GUILayout.SelectionGrid(tab, TabNames, 4);
		scroll = GUILayout.BeginScrollView(scroll);

		switch (tab)
		{
		case 0:
			TabMoney();
			break;
		case 1:
			TabWaves();
			break;
		case 2:
			GUILayout.Label("--- ENNEMIS (en direct, permanent) ---");
			GroupPanel(ModConfig.Enemies, true);
			GUILayout.Label("(Immortels = la vague ne finit jamais)");
			break;
		case 3:
			GUILayout.Label("--- ALLIES (en direct, permanent) ---");
			GroupPanel(ModConfig.Allies, true);
			break;
		case 4:
			TabHero();
			break;
		case 5:
			TabSpawn();
			break;
		default:
			TabTools();
			break;
		}

		GUILayout.Space(6f);
		GUILayout.BeginHorizontal();
		GUILayout.Label("Valeur perso (bouton P) :", GUILayout.Width(150f));
		customText = GUILayout.TextField(customText, GUILayout.MinWidth(60f));
		GUILayout.EndHorizontal();
		if (!string.IsNullOrEmpty(status))
		{
			GUILayout.Label(status);
		}
		GUILayout.EndScrollView();
		GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
	}

	// ------------------------------------------------------------------ onglets

	private void TabMoney()
	{
		Profile p = Singleton<Profile>.Instance;
		GUILayout.Label("--- ARGENT (sauvegarde permanente) ---");
		Field("Coins", p.coins, ref coinsText, delegate(int v) { p.coins = v; });
		Field("Gems", p.gems, ref gemsText, delegate(int v) { p.gems = v; });
		Field("Souls (max " + p.GetMaxSouls() + ")", p.souls, ref soulsText, delegate(int v) { p.souls = v; });
		GUILayout.BeginHorizontal();
		if (GUILayout.Button("+10k")) { p.coins += 10000; Persist(p, "+10k coins"); }
		if (GUILayout.Button("+1M")) { p.coins += 1000000; Persist(p, "+1M coins"); }
		if (GUILayout.Button("MAX tout")) { p.coins = 999999999; p.gems = 999999999; p.souls = p.GetMaxSouls(); Persist(p, "Tout au max"); }
		GUILayout.EndHorizontal();
	}

	private void TabWaves()
	{
		Profile p = Singleton<Profile>.Instance;
		GUILayout.Label("--- VAGUES ---");
		GUILayout.Label("Actuelle : " + p.wave_SinglePlayerGame + "   Max debloquee : " + p.highestUnlockedWave);
		GUILayout.BeginHorizontal();
		waveText = GUILayout.TextField(waveText, GUILayout.MinWidth(90f));
		if (GUILayout.Button("Definir"))
		{
			int w = ParseInt(waveText, -1);
			if (w > 0)
			{
				p.wave_SinglePlayerGame = Mathf.Min(w, ModConfig.MaxWave);
				Persist(p, (p.wave_SinglePlayerGame == w) ? ("Vague = " + w) : ("Refuse par le jeu, vague = " + p.wave_SinglePlayerGame));
			}
		}
		if (InGame() && GUILayout.Button("Aller"))
		{
			int w2 = ParseInt(waveText, -1);
			if (w2 > 0)
			{
				p.wave_SinglePlayerGame = Mathf.Min(w2, ModConfig.MaxWave);
				p.Save();
				WaveManager.LoadSceneForWave();
			}
		}
		GUILayout.EndHorizontal();
		GUILayout.BeginHorizontal();
		string[] presets = { "100", "1000", "20000", "100000" };
		for (int i = 0; i < presets.Length; i++)
		{
			if (GUILayout.Button(presets[i])) { waveText = presets[i]; }
		}
		GUILayout.EndHorizontal();
		if (GUILayout.Button("Debloquer 1 -> N (max 50000)"))
		{
			int n = Mathf.Min(ParseInt(waveText, 0), 50000);
			for (int i = 1; i <= n; i++)
			{
				p.SetWaveLevel(i, 2);
			}
			Persist(p, "Vagues 1-" + n + " debloquees");
		}
		GUILayout.Label("Note : une liste de vagues tres longue peut ramer dans l'ecran de selection. 'Definir' marche pour n'importe quel nombre.");

		GUILayout.Space(8f);
		GUILayout.Label("--- APPARITION DES ENNEMIS ---");
		ModConfig.SpawnSpeed = Row("Delai /", ModConfig.SpawnSpeed, SpawnSteps);
		ModConfig.InstantSpawn = Tog("Apparition INSTANTANEE (tous d'un coup)", ModConfig.InstantSpawn);
		ModConfig.EnemyCountMult = Mathf.Max(1, Mathf.RoundToInt(Row("Nombre d'ennemis", ModConfig.EnemyCountMult, CountSteps)));
		ModConfig.MaxEnemiesAlive = Mathf.Max(1, Mathf.RoundToInt(Row("Max en meme temps", ModConfig.MaxEnemiesAlive, MaxAliveSteps)));

		WaveManager wm = WeakGlobalInstance<WaveManager>.Instance;
		if (wm != null && InGame())
		{
			int total = wm.totalEnemies;
			int killed = wm.enemiesKilledSoFar;
			int alive = WeakGlobalInstance<CharactersManager>.Instance.enemiesCount;
			GUILayout.Label("Zombies restants : " + Mathf.Max(0, total - killed) + " / " + total + "   (en vie : " + alive + ")");
		}
		else
		{
			GUILayout.Label("(compteur de zombies visible pendant une vague)");
		}
	}

	private void TabHero()
	{
		Profile p = Singleton<Profile>.Instance;
		GUILayout.Label("--- HEROS (" + p.heroID + ") ---");
		Field("Niveau heros", p.heroLevel, ref heroLvlText, delegate(int v) { p.heroLevel = v; });
		Field("Epee", p.swordLevel, ref swordLvlText, delegate(int v) { p.swordLevel = v; });
		Field("Arc", p.bowLevel, ref bowLvlText, delegate(int v) { p.bowLevel = v; });
		Field("Armure", p.armorLevel, ref armorLvlText, delegate(int v) { p.armorLevel = v; });

		GUILayout.Space(8f);
		GUILayout.Label("--- STATS EN PARTIE (epee + arc) ---");
		GroupPanel(ModConfig.Hero, false);
		bool ni = GUILayout.Toggle(heroInvuln, "Heros invincible (conserve)");
		if (ni != heroInvuln)
		{
			heroInvuln = ni;
			PlayerPrefs.SetInt(PrefInvuln, heroInvuln ? 1 : 0);
			PlayerPrefs.Save();
			if (InGame()) { WeakGlobalMonoBehavior<InGameImpl>.Instance.SetHeroInvulnByDefault(heroInvuln); }
		}
	}

	private void TabTools()
	{
		GUILayout.Label("--- ALLIES : INVOCATION ---");
		ModConfig.FreeAllies = Tog("Invocation GRATUITE (0 cout)", ModConfig.FreeAllies);
		ModConfig.AllyCooldownSpeed = Row("Recharge allies", ModConfig.AllyCooldownSpeed, CooldownSteps);
		ModConfig.LeadershipRegen = Row("Regen leadership", ModConfig.LeadershipRegen, CooldownSteps);

		GUILayout.Space(8f);
		GUILayout.Label("--- CAPACITES (barre d'outils) ---");
		ModConfig.AbilityCooldownSpeed = Row("Recharge capacites", ModConfig.AbilityCooldownSpeed, CooldownSteps);

		GUILayout.Space(8f);
		GUILayout.Label("--- RALENTISSEMENT SUBI PAR LES ENNEMIS ---");
		ModConfig.SlowStrength = Row("Force / duree", ModConfig.SlowStrength, SlowSteps);

		if (InGame())
		{
			GUILayout.Space(8f);
			GUILayout.BeginHorizontal();
			if (GUILayout.Button("Tuer ennemis")) { WeakGlobalInstance<CharactersManager>.Instance.KillAllEnemies(); }
			if (GUILayout.Button("Gagner")) { WeakGlobalMonoBehavior<InGameImpl>.Instance.Win(); }
			GUILayout.EndHorizontal();
		}

		GUILayout.Space(8f);
		if (GUILayout.Button("TOUT remettre a zero (mods)"))
		{
			ModConfig.ResetAll();
			status = "Tous les mods remis par defaut";
		}
	}

	// ------------------------------------------------------------------ spawn

	private void LoadIds()
	{
		idsLoaded = true;
		enemyIds.Clear();
		helperIds.Clear();
		try
		{
			foreach (EnemySchema s in DataBundleRuntime.Instance.EnumerateRecords<EnemySchema>("Enemies"))
			{
				enemyIds.Add(s.id);
			}
		}
		catch (System.Exception)
		{
		}
		try
		{
			foreach (HelperSchema s2 in DataBundleRuntime.Instance.EnumerateRecords<HelperSchema>("Helpers"))
			{
				helperIds.Add(s2.id);
			}
		}
		catch (System.Exception)
		{
		}
		enemyIds.Sort();
		helperIds.Sort();
	}

	private void TabSpawn()
	{
		if (!InGame())
		{
			GUILayout.Label("Lance une vague pour pouvoir spawn des unites.");
			return;
		}
		if (!idsLoaded)
		{
			LoadIds();
		}

		GUILayout.Label("--- SPAWN ---");
		spawnMode = GUILayout.SelectionGrid(spawnMode, new string[] { "Ennemi", "Ennemi -> Allie", "Allie" }, 3);
		GUILayout.BeginHorizontal();
		GUILayout.Label("ID :", GUILayout.Width(30f));
		spawnId = GUILayout.TextField(spawnId, GUILayout.MinWidth(100f));
		spawnCountText = GUILayout.TextField(spawnCountText, GUILayout.Width(50f));
		if (GUILayout.Button("SPAWN", GUILayout.Width(70f)))
		{
			DoSpawn(spawnId, spawnMode, Mathf.Clamp(ParseInt(spawnCountText, 1), 1, 500));
		}
		GUILayout.EndHorizontal();

		if (spawnMode != 0)
		{
			if (spawnMode == 1)
			{
				balanced = GUILayout.Toggle(balanced, "Equilibre (vie/degats comme les ennemis de la vague)");
			}
			GUILayout.Label("Stats custom du spawn (en plus du groupe Allies) :");
			GroupPanel(custom, true);
		}
		else
		{
			GUILayout.Label("Un ennemi spawn ici n'est pas compte dans la vague.");
		}

		GUILayout.Space(6f);
		GUILayout.BeginHorizontal();
		GUILayout.Label("Filtre :", GUILayout.Width(50f));
		spawnFilter = GUILayout.TextField(spawnFilter, GUILayout.MinWidth(80f));
		GUILayout.EndHorizontal();

		List<string> src = (spawnMode == 2) ? helperIds : enemyIds;
		string f = spawnFilter.ToLower();
		int shown = 0;
		for (int i = 0; i < src.Count && shown < 40; i++)
		{
			if (f.Length > 0 && !src[i].ToLower().Contains(f))
			{
				continue;
			}
			shown++;
			if (GUILayout.Button(src[i]))
			{
				spawnId = src[i];
			}
		}
		if (src.Count == 0)
		{
			GUILayout.Label("Liste vide : tape l'ID a la main.");
		}
	}

	private void DoSpawn(string id, int mode, int count)
	{
		if (string.IsNullOrEmpty(id))
		{
			status = "Choisis un ID.";
			return;
		}
		int spawned = 0;
		try
		{
			for (int i = 0; i < count; i++)
			{
				Character c = null;
				if (mode == 0)
				{
					WaveManager wm = WeakGlobalInstance<WaveManager>.Instance;
					if (wm == null)
					{
						status = "Pas de vague classique en cours.";
						return;
					}
					Singleton<EnemiesDatabase>.Instance.LoadInGameData(id);
					Enemy e = wm.ConstructEnemy(id, wm.enemiesSpawnArea.size.x, wm.enemiesSpawnArea.transform.position, true);
					if (e != null)
					{
						WeakGlobalInstance<CharactersManager>.Instance.AddCharacter(e);
						c = e;
					}
				}
				else
				{
					Leadership lead = WeakGlobalInstance<Leadership>.Instance;
					if (lead == null)
					{
						status = "Pas de leadership actif.";
						return;
					}
					if (mode == 1)
					{
						Singleton<EnemiesDatabase>.Instance.LoadInGameData(id);
					}
					else
					{
						Singleton<HelpersDatabase>.Instance.LoadInGameData(id);
					}
					c = lead.ForceSpawn(id);
					if (c != null)
					{
						ModGroup own = custom.Clone();
						if (mode == 1 && balanced)
						{
							WaveManager wm2 = WeakGlobalInstance<WaveManager>.Instance;
							if (wm2 != null)
							{
								own.Health *= wm2.multipliers.enemiesHealth;
								own.Damage *= wm2.multipliers.enemiesDamages;
							}
						}
						Track t = Capture(c);
						t.own = own;
						tracks[c] = t;
					}
				}
				if (c != null)
				{
					spawned++;
				}
			}
			status = spawned + " x " + id + " spawn.";
		}
		catch (System.Exception ex)
		{
			status = "Erreur spawn : " + ex.Message;
		}
	}
}
