using UnityEngine;

[CreateAssetMenu(fileName = "NewEnemy", menuName = "Game/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Identidad")]
    public string enemyName = "Enemigo";
    public GameObject enemyPrefab;

    [Header("Estadísticas y Daño Random")]
    public int maxHP = 25;
    public int minAttackDamage = 3;
    public int maxAttackDamage = 5;
    public int coinReward = 10;

    [Header("Segundo Ataque (Fuerte) y Curación")]
    public int minHeavyDamage = 6;
    public int maxHeavyDamage = 8;
    [Range(0f, 1f)] public float heavyAttackChance = 0.3f;

    public int healAmount = 6;
    public int maxHealsPerBattle = 1;
    [Range(0f, 1f)] public float healWhenBelowHPPercent = 0.5f;

    [Header("Triggers de Animación (según Controller)")]
    public string attackTrigger = "Attack";
    public string heavyAttackTrigger = "Attack";
}