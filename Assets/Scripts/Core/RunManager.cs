using System;
using UnityEngine;

public class RunManager : MonoBehaviour
{
    public static RunManager Instance { get; private set; }

    [Header("Inicio de Partida")]
    [Tooltip("Desmarcar en TestUI (arranca desde Start_Panel). Marcar solo en escenas sin menú inicio.")]
    [SerializeField] private bool startRunOnStart = false;

    [Header("Identidad del Jugador")]
    [SerializeField] private string defaultPlayerName = "Héroe";

    [Header("Stats Iniciales del Jugador")]
    [SerializeField] private int initialMaxHP = 35;
    [SerializeField] private int initialAttackDamage = 7;
    [SerializeField] private int damageVariance = 1; // Daño random: AttackDamage +- variance
    [SerializeField] private float heavyAttackMultiplier = 2.2f;
    [SerializeField] private int initialCoins = 0;
    [SerializeField] private int initialPotions = 2;
    [SerializeField] private int initialHealAmount = 15;

    [Header("Fase de Furor")]
    [SerializeField] private int maxFury = 3;

    [Header("Progresión de Combates")]
    [SerializeField] private EnemyData[] enemies;

    [Header("Referencias")]
    [SerializeField] private BattleManager battleManager;

    public string PlayerName { get; private set; } = "Héroe";
    public int MaxHP { get; private set; }
    public int CurrentHP { get; private set; }
    public int AttackDamage { get; private set; }
    public int Coins { get; private set; }
    public int Potions { get; private set; }
    public int HealAmount { get; private set; }
    public int CurrentBattleIndex { get; private set; }

    public int Fury { get; private set; }
    public int MaxFury => maxFury;
    public bool HasFullFury => Fury >= maxFury;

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
        if (string.IsNullOrWhiteSpace(PlayerName))
            PlayerName = defaultPlayerName;
    }

    public void SetPlayerName(string rawName)
    {
        string trimmed = rawName != null ? rawName.Trim() : string.Empty;
        PlayerName = string.IsNullOrEmpty(trimmed) ? defaultPlayerName : trimmed;
    }

    private void Start()
    {
        if (startRunOnStart)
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
        Fury = 0;

        OnStatsChanged?.Invoke();
        if (battleManager != null)
            battleManager.ResetPlayerAnimator();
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

    public int GetRandomAttackDamage()
    {
        int min = Mathf.Max(1, AttackDamage - damageVariance);
        int max = Mathf.Max(min, AttackDamage + damageVariance);
        return UnityEngine.Random.Range(min, max + 1);
    }

    public int GetRandomHeavyAttackDamage()
    {
        return Mathf.Max(1, Mathf.RoundToInt(GetRandomAttackDamage() * heavyAttackMultiplier));
    }

    public void AddFury(int amount = 1)
    {
        Fury = Mathf.Clamp(Fury + amount, 0, maxFury);
    }

    public void ResetFury()
    {
        Fury = 0;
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

    public void UpgradeHealAmount(int bonus)
    {
        HealAmount += bonus;
        OnStatsChanged?.Invoke();
    }

    public void FullHeal()
    {
        CurrentHP = MaxHP;
        OnStatsChanged?.Invoke();
    }
}
