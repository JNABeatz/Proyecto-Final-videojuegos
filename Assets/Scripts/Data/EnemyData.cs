using UnityEngine;

[CreateAssetMenu(fileName = "NewEnemy", menuName = "Game/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Identidad")]
    public string enemyName = "Enemigo";
    public GameObject enemyPrefab;

    [Header("Estadísticas")]
    public int maxHP = 15;
    public int attackDamage = 3;
    public int coinReward = 10;
}
