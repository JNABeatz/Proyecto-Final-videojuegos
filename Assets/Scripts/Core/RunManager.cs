using UnityEngine;
using System;

public class RunManager : MonoBehaviour
{
    public static RunManager Instance { get; private set; }

    [Header("Stats Iniciales del Jugador")]
    [SerializeField] private int initialMaxHP = 30;
    [SerializeField] private int initialAttackDamage = 6;
    [SerializeField] private int initialCoins = 0;
    [SerializeField] private int initialPotions = 2;
    [SerializeField] private int initialHealAmount = 12;

    [Header("Progresión de Combates")]
    [SerializeField] private EnemyData[] enemies;

    [Header("Referencias")]
    [SerializeField] private BattleManager battleManager;

    public int MaxHP { get; private set; }
    public int CurrentHP { get; private set; }
    public int AttackDamage { get; private set; }
    public int Coins { get; private set; }
    public int Potions { get; private set; }
    public int HealAmount { get; private set; }
    public int CurrentBattleIndex { get; private set; }

    public int TotalBattles => enemies != null ? enemies.Length : 0;
    public bool IsLastBattle => CurrentBattleIndex >= TotalBattles - 1;
    public EnemyData CurrentEnemyData =>
        (enemies != null && CurrentBattleIndex < enemies.Length) ? enemies[CurrentBattleIndex] : null;

    public event Action OnStatsChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        ResetRun();
    }

    public void ResetRun()
    {
        MaxHP = initialMaxHP;
        CurrentHP = initialMaxHP;
        AttackDamage = initialAttackDamage;
        Coins = initialCoins;
        Potions = initialPotions;
        HealAmount = initialHealAmount;
        CurrentBattleIndex = 0;

        OnStatsChanged?.Invoke();
        StartCurrentBattle();
    }

    public void StartNextBattle()
    {
        CurrentBattleIndex++;
        if (CurrentBattleIndex < TotalBattles)
        {
            StartCurrentBattle();
        }
    }

    private void StartCurrentBattle()
    {
        if (battleManager != null && CurrentEnemyData != null)
        {
            battleManager.StartBattle(CurrentEnemyData);
        }
        else
        {
            Debug.LogWarning("Falta asignar BattleManager o enemigos en RunManager.");
        }
    }

    public void TakeDamage(int amount)
    {
        CurrentHP = Mathf.Max(0, CurrentHP - amount);
        OnStatsChanged?.Invoke();
    }

    public bool TryUsePotion()
    {
        if (Potions <= 0) return false;

        Potions--;
        CurrentHP = Mathf.Min(MaxHP, CurrentHP + HealAmount);
        OnStatsChanged?.Invoke();
        return true;
    }

    public void AddCoins(int amount)
    {
        Coins += amount;
        OnStatsChanged?.Invoke();
    }

    public bool TrySpendCoins(int cost)
    {
        if (Coins < cost) return false;

        Coins -= cost;
        OnStatsChanged?.Invoke();
        return true;
    }

    public void UpgradeAttack(int bonus)
    {
        AttackDamage += bonus;
        OnStatsChanged?.Invoke();
    }

    public void UpgradeMaxHP(int bonus)
    {
        MaxHP += bonus;
        CurrentHP = Mathf.Min(MaxHP, CurrentHP + bonus);
        OnStatsChanged?.Invoke();
    }

    public void AddPotions(int amount)
    {
        Potions += amount;
        OnStatsChanged?.Invoke();
    }
}
