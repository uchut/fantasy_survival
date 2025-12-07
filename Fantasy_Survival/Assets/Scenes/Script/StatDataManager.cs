using System.Collections.Generic;
using UnityEngine;

public static class StatDataManager {
    // 각 직업별 기본 스탯
    private static readonly Dictionary<JobType, Status> baseStats = new()
    {                                       // 체력, 공격력, 방어력(사용x), 공속, 이속, 사거리
        { JobType.Knight,  new Status(JobType.Knight,  150f, 8f,  10f, 1.0f, 3.0f, 1.0f) },
        { JobType.Warrior, new Status(JobType.Warrior, 120f, 15f, 6f,  1.2f, 3.5f, 1.0f) },
        { JobType.Archer,  new Status(JobType.Archer,  90f,  12f, 3f,  1.5f, 4.0f, 4.0f) },
        { JobType.Rogue,   new Status(JobType.Rogue,   80f,  10f, 3f,  1.8f, 4.5f, 1.0f) }
    };

    public static Status GetBaseStats(JobType job) {
        if (baseStats.TryGetValue(job, out Status stats)) {
            return stats;
        } else {
            Debug.LogError($"직업 타입에 대한 기본 스탯을 찾을 수 없습니다: {job}");
            return null;
        }
    }


    public static Status GetStatsForLevel(JobType job, int level) {
        Status initialStats = GetBaseStats(job);
        if (initialStats == null) {
            return null;
        }

        // 레벨 1일 경우 기본 스탯 그대로 반환
        if (level <= 1) {
            return new Status(job, initialStats.baseHealth, initialStats.baseDamage,
                initialStats.baseDefense, initialStats.attackSpeed, initialStats.speed, initialStats.range);
        }

        // 레벨 1 이후 성장치 계산 (level-1 만큼 성장)
        int growthLevels = level - 1;
        float finalHealth = initialStats.baseHealth;
        float finalDamage = initialStats.baseDamage;
        float finalDefense = initialStats.baseDefense;

        switch (job) {
            case JobType.Knight:
                finalHealth += growthLevels * 20f;
                finalDamage += growthLevels * 2.0f;
                finalDefense += growthLevels * 2.0f;
                break;
            case JobType.Warrior:
                finalHealth += growthLevels * 16f;
                finalDamage += growthLevels * 4.0f;
                finalDefense += growthLevels * 1.2f;
                break;
            case JobType.Archer:
                finalHealth += growthLevels * 10f;
                finalDamage += growthLevels * 3.5f;
                finalDefense += growthLevels * 0.6f;
                break;
            case JobType.Rogue:
                finalHealth += growthLevels * 8f;
                finalDamage += growthLevels * 3.0f;
                finalDefense += growthLevels * 0.6f;
                break;
        }

        // 최종 계산된 스탯으로 새 객체 생성하여 반환
        return new Status(
            job,
            Mathf.Round(finalHealth), // 반올림 처리
            Mathf.Round(finalDamage * 10f) / 10f, // 소수점 한 자리까지 반올림
            Mathf.Round(finalDefense * 10f) / 10f, // 소수점 한 자리까지 반올림
            initialStats.attackSpeed,
            initialStats.speed,
            initialStats.range
        );
    }
}