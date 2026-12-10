using UnityEngine;

// Reglages d'un groupe d'unites (ennemis, allies, heros). 1 = valeur normale du jeu.
public class ModGroup
{
	public float Damage = 1f;
	public float Health = 1f;
	public float Speed = 1f;
	public float AttackSpeed = 1f;
	public float Range = 1f;
	public float Size = 1f;
	public float Regen = 0f; // % de la vie max regeneree par seconde
	public bool Immortal;

	public void Reset()
	{
		Damage = 1f;
		Health = 1f;
		Speed = 1f;
		AttackSpeed = 1f;
		Range = 1f;
		Size = 1f;
		Regen = 0f;
		Immortal = false;
	}

	public ModGroup Clone()
	{
		return (ModGroup)MemberwiseClone();
	}

	public void Save(string p)
	{
		PlayerPrefs.SetFloat(p + "_dmg", Damage);
		PlayerPrefs.SetFloat(p + "_hp", Health);
		PlayerPrefs.SetFloat(p + "_spd", Speed);
		PlayerPrefs.SetFloat(p + "_atk", AttackSpeed);
		PlayerPrefs.SetFloat(p + "_rng", Range);
		PlayerPrefs.SetFloat(p + "_size", Size);
		PlayerPrefs.SetFloat(p + "_regen", Regen);
		PlayerPrefs.SetInt(p + "_immortal", Immortal ? 1 : 0);
	}

	public void Load(string p)
	{
		Damage = PlayerPrefs.GetFloat(p + "_dmg", 1f);
		Health = PlayerPrefs.GetFloat(p + "_hp", 1f);
		Speed = PlayerPrefs.GetFloat(p + "_spd", 1f);
		AttackSpeed = PlayerPrefs.GetFloat(p + "_atk", 1f);
		Range = PlayerPrefs.GetFloat(p + "_rng", 1f);
		Size = PlayerPrefs.GetFloat(p + "_size", 1f);
		Regen = PlayerPrefs.GetFloat(p + "_regen", 0f);
		Immortal = PlayerPrefs.GetInt(p + "_immortal", 0) == 1;
	}
}

// Reglages globaux du mod. Sauvegardes dans PlayerPrefs : ils restent d'un lancement a l'autre
// tant que tu ne les modifies pas dans le menu.
public static class ModConfig
{
	public const int MaxWave = 1000000;

	public static ModGroup Enemies = new ModGroup();
	public static ModGroup Allies = new ModGroup();
	public static ModGroup Hero = new ModGroup();

	// Apparition des ennemis
	public static float SpawnSpeed = 1f;       // 1 = normal, 20 = delai divise par 20
	public static bool InstantSpawn;           // tous les ennemis d'un coup
	public static int EnemyCountMult = 1;      // multiplie le nombre d'ennemis de la vague
	public static int MaxEnemiesAlive = 10;    // limite d'ennemis en meme temps (10 de base)

	// Allies / capacites
	public static bool FreeAllies;             // 0 cout pour invoquer
	public static float AllyCooldownSpeed = 1f;
	public static float LeadershipRegen = 1f;
	public static float AbilityCooldownSpeed = 1f;

	// Ralentissement subi par les ennemis (glace, Lethargy...)
	public static float SlowStrength = 1f;

	static ModConfig()
	{
		Load();
	}

	public static void Load()
	{
		Enemies.Load("mod_enemies");
		Allies.Load("mod_allies");
		Hero.Load("mod_hero");
		SpawnSpeed = PlayerPrefs.GetFloat("mod_spawnSpeed", 1f);
		InstantSpawn = PlayerPrefs.GetInt("mod_instantSpawn", 0) == 1;
		EnemyCountMult = PlayerPrefs.GetInt("mod_enemyCount", 1);
		MaxEnemiesAlive = PlayerPrefs.GetInt("mod_maxAlive", 10);
		FreeAllies = PlayerPrefs.GetInt("mod_freeAllies", 0) == 1;
		AllyCooldownSpeed = PlayerPrefs.GetFloat("mod_allyCd", 1f);
		LeadershipRegen = PlayerPrefs.GetFloat("mod_leadRegen", 1f);
		AbilityCooldownSpeed = PlayerPrefs.GetFloat("mod_abilityCd", 1f);
		SlowStrength = PlayerPrefs.GetFloat("mod_slow", 1f);
	}

	public static void Save()
	{
		Enemies.Save("mod_enemies");
		Allies.Save("mod_allies");
		Hero.Save("mod_hero");
		PlayerPrefs.SetFloat("mod_spawnSpeed", SpawnSpeed);
		PlayerPrefs.SetInt("mod_instantSpawn", InstantSpawn ? 1 : 0);
		PlayerPrefs.SetInt("mod_enemyCount", EnemyCountMult);
		PlayerPrefs.SetInt("mod_maxAlive", MaxEnemiesAlive);
		PlayerPrefs.SetInt("mod_freeAllies", FreeAllies ? 1 : 0);
		PlayerPrefs.SetFloat("mod_allyCd", AllyCooldownSpeed);
		PlayerPrefs.SetFloat("mod_leadRegen", LeadershipRegen);
		PlayerPrefs.SetFloat("mod_abilityCd", AbilityCooldownSpeed);
		PlayerPrefs.SetFloat("mod_slow", SlowStrength);
		PlayerPrefs.Save();
	}

	public static void ResetAll()
	{
		Enemies.Reset();
		Allies.Reset();
		Hero.Reset();
		SpawnSpeed = 1f;
		InstantSpawn = false;
		EnemyCountMult = 1;
		MaxEnemiesAlive = 10;
		FreeAllies = false;
		AllyCooldownSpeed = 1f;
		LeadershipRegen = 1f;
		AbilityCooldownSpeed = 1f;
		SlowStrength = 1f;
		Save();
	}
}
