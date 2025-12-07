using UnityEngine;

[System.Serializable]
public class Status {
    public JobType job;
    public float baseHealth;
    public float baseDamage;
    public float baseDefense;
    public float attackSpeed;
    public float speed;
    public float range;

    public Status(JobType job, float health, float damage,
        float defense, float atkSpd, float spd, float range) {
        this.job = job;
        this.baseHealth = health;
        this.baseDamage = damage;
        this.baseDefense = defense;
        this.attackSpeed = atkSpd;
        this.speed = spd;
        this.range = range;
    }
}