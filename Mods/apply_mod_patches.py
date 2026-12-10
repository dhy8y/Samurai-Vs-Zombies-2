#!/usr/bin/env python3
"""
Installe le mod menu dans ta copie de Samurai-Vs-Zombies-2.

Usage :  python3 apply_mod_patches.py /chemin/vers/Samurai-Vs-Zombies-2

- copie ModConfig.cs et ModMenu.cs (a cote de ce script) dans Assets/Scripts/Assembly-CSharp/
- applique de petits patchs sur Profile, WaveManager, Leadership, HUDAbilities, Character
- cree un .bak de chaque fichier modifie ; ne repatche pas un fichier deja patche
"""
import os, shutil, sys

if len(sys.argv) < 2:
    sys.exit(__doc__)

repo = sys.argv[1]
base = os.path.join(repo, "Assets", "Scripts", "Assembly-CSharp")
here = os.path.dirname(os.path.abspath(__file__))
T = "\t"

PATCHES = {
"Profile.cs": [
    ("if (index > 999)", "if (index > ModConfig.MaxWave)"),
    ("for (int i = 1; i <= 999; i++)", "for (int i = 1; i <= ModConfig.MaxWave; i++)"),
    ("mHighestUnlockedWave = 999;", "mHighestUnlockedWave = ModConfig.MaxWave;"),
],
"WaveManager.cs": [
    ("mSpawnDelayTimer -= Time.deltaTime;",
     "mSpawnDelayTimer -= Time.deltaTime * ModConfig.SpawnSpeed;"),
    ("enemiesCount < 10)", "enemiesCount < ModConfig.MaxEnemiesAlive)"),
    ("RunNextCommand();", "RunBurst();"),
    ("WeakGlobalInstance<CharactersManager>.Instance.AddCharacter(ConstructEnemy(command));",
     "SpawnWithMultiplier(command);"),
    ("public void SpawnRandomEnemy(Vector3 position, float spawnRange)",
     "private void SpawnWithMultiplier(string command)\n"
     + T + "{\n"
     + T + T + "int count = Mathf.Max(1, ModConfig.EnemyCountMult);\n"
     + T + T + "mTotalNumEnemies += count - 1;\n"
     + T + T + "for (int i = 0; i < count; i++)\n"
     + T + T + "{\n"
     + T + T + T + "Enemy enemy = ConstructEnemy(command);\n"
     + T + T + T + "if (enemy != null)\n"
     + T + T + T + "{\n"
     + T + T + T + T + "WeakGlobalInstance<CharactersManager>.Instance.AddCharacter(enemy);\n"
     + T + T + T + "}\n"
     + T + T + "}\n"
     + T + "}\n\n"
     + T + "private void RunBurst()\n"
     + T + "{\n"
     + T + T + "RunNextCommand();\n"
     + T + T + "if (!ModConfig.InstantSpawn)\n"
     + T + T + "{\n"
     + T + T + T + "return;\n"
     + T + T + "}\n"
     + T + T + "int guard = 400;\n"
     + T + T + "while (guard-- > 0 && !isDone && WeakGlobalInstance<CharactersManager>.Instance.enemiesCount < ModConfig.MaxEnemiesAlive)\n"
     + T + T + "{\n"
     + T + T + T + "mSpawnDelayTimer = 0f;\n"
     + T + T + T + "RunNextCommand();\n"
     + T + T + "}\n"
     + T + T + "mSpawnDelayTimer = 0f;\n"
     + T + "}\n\n"
     + T + "public void SpawnRandomEnemy(Vector3 position, float spawnRange)"),
],
"Leadership.cs": [
    ("public bool canAfford(int playerId)",
     "public bool canAfford(int playerId)\n"
     + T + T + "{\n"
     + T + T + T + "if (ModConfig.FreeAllies && playerId == 0)\n"
     + T + T + T + "{\n"
     + T + T + T + T + "return true;\n"
     + T + T + T + "}\n"
     + T + T + T + "return canAffordOriginal(playerId);\n"
     + T + T + "}\n\n"
     + T + T + "private bool canAffordOriginal(int playerId)"),
    ("public void Spend(int playerId)",
     "public void Spend(int playerId)\n"
     + T + T + "{\n"
     + T + T + T + "if (ModConfig.FreeAllies && playerId == 0)\n"
     + T + T + T + "{\n"
     + T + T + T + T + "return;\n"
     + T + T + T + "}\n"
     + T + T + T + "SpendOriginal(playerId);\n"
     + T + T + "}\n\n"
     + T + T + "private void SpendOriginal(int playerId)"),
    ("data.currentCooldown = Mathf.Min(data.totalCooldown, data.currentCooldown + Time.deltaTime);",
     "data.currentCooldown = Mathf.Min(data.totalCooldown, data.currentCooldown + Time.deltaTime * ModConfig.AllyCooldownSpeed);"),
    ("resources += Time.deltaTime * mIncreaseRate;",
     "resources += Time.deltaTime * mIncreaseRate * ((mOwnerId == 0) ? ModConfig.LeadershipRegen : 1f);"),
],
"HUDAbilities.cs": [
    ("mCooldownCurrent += Time.deltaTime;",
     "mCooldownCurrent += Time.deltaTime * ModConfig.AbilityCooldownSpeed;"),
],
"Character.cs": [
    ("int num = mBuffReceievedInfos.FindIndex((BuffInfo n) => n.source == source);",
     "if (speedModifier < 1f && ownerId == 1)\n"
     + T + T + "{\n"
     + T + T + T + "speedModifier = Mathf.Max(0f, 1f - (1f - speedModifier) * ModConfig.SlowStrength);\n"
     + T + T + T + "duration *= ModConfig.SlowStrength;\n"
     + T + T + "}\n"
     + T + T + "int num = mBuffReceievedInfos.FindIndex((BuffInfo n) => n.source == source);"),
    ("controller.speedModifier = Mathf.Clamp(num4, 0.3f, 2f);",
     "controller.speedModifier = Mathf.Clamp(num4, (ModConfig.SlowStrength > 1f) ? 0.001f : 0.3f, 2f);"),
],
}

ok = True
for name in ("ModConfig.cs", "ModMenu.cs"):
    src = os.path.join(here, name)
    if not os.path.exists(src):
        print("MANQUE :", src); ok = False; continue
    shutil.copyfile(src, os.path.join(base, name))
    print("copie :", name)

for name, edits in PATCHES.items():
    path = os.path.join(base, name)
    if not os.path.exists(path):
        print("introuvable :", path); ok = False; continue
    with open(path, "r", encoding="utf-8-sig", newline="") as f:
        raw = f.read()
    crlf = "\r\n" in raw
    text = raw.replace("\r\n", "\n")
    if "ModConfig." in text:
        print("deja patche :", name); continue
    problems = []
    for old, new in edits:
        n = text.count(old)
        if n != 1:
            problems.append((old[:60], n))
    if problems:
        ok = False
        print("ECHEC", name, "- occurrences attendues=1 :", problems)
        continue
    for old, new in edits:
        text = text.replace(old, new)
    shutil.copyfile(path, path + ".bak")
    if crlf:
        text = text.replace("\n", "\r\n")
    with open(path, "w", encoding="utf-8", newline="") as f:
        f.write(text)
    print("patche :", name, "(%d modifs)" % len(edits))

print("\nTERMINE" if ok else "\nTERMINE avec des erreurs (voir ci-dessus)")
