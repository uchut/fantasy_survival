using UnityEngine;
using System.Collections.Generic;

public static class MonsterStatManager {
    // 기본 스탯
    private struct BaseStats {
        public float health;
        public float damage;
        public BaseStats(float h, float d) { health = h; damage = d; }
    }


    // 몬스터 이름을 Key로 사용하는 기본 스탯 데이터베이스
    private static readonly Dictionary<string, BaseStats> monsterDatabase = new Dictionary<string, BaseStats>
    {
        // --- Tier 1 ---
        { "flowerQueen_1", new BaseStats(90f, 8f) },
        { "leafFox_1", new BaseStats(75f, 10f) },
        { "mushroomNinja_1", new BaseStats(65f, 13f) },
        { "poisonMonster_1", new BaseStats(110f, 7f) },
        { "tree_1", new BaseStats(140f, 4f) },

        // --- Tier 2 ---
        { "flowerQueen_2", new BaseStats(180f, 18f) },
        { "leafFox_2", new BaseStats(140f, 22f) },
        { "mushroomNinja_2", new BaseStats(120f, 28f) },
        { "poisonMonster_2", new BaseStats(220f, 15f) },
        { "tree_2", new BaseStats(280f, 10f) },

        // --- Tier 3 ---
        { "flowerQueen_3", new BaseStats(350f, 35f) },
        { "leafFox_3", new BaseStats(280f, 45f) },
        { "mushroomNinja_3", new BaseStats(250f, 55f) },
        { "poisonMonster_3", new BaseStats(450f, 30f) },
        { "tree_3", new BaseStats(600f, 20f) }
    };



    // 몬스터의 '최종 스탯'을 계산하여 반환
    public static (float maxHealth, float damage) GetFinalStats(string monsterName, int chapter, int stage) {
        if (!monsterDatabase.TryGetValue(monsterName, out BaseStats baseStats)) {
            Debug.LogError($"MonsterStatManager: '{monsterName}'의 기본 스탯을 DB에서 찾을 수 없습니다! 기본값(50/5)을 반환합니다.");
            // 조회 실패 시 부여
            baseStats = new BaseStats(50f, 5f);
        }
        // 스테이지 기반 보너스 스탯
        int validChapter = Mathf.Max(1, chapter);
        int validStage = Mathf.Max(1, stage);
        int baseDifficulty = ((validChapter - 1) * 18 + (validStage - 1));

        float bonusHealth = baseDifficulty * 5;
        float bonusDamage = baseDifficulty * 1;

        // 최종 스탯 합산 및 반환
        float finalHealth = baseStats.health + bonusHealth;
        float finalDamage = baseStats.damage + bonusDamage;

        return (finalHealth, finalDamage);
    }
}