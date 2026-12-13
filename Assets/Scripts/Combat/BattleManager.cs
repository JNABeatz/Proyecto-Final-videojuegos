using UnityEngine;
using System;
using System.Collections;


public enum BattleState
{
    Idle,
    PlayerTurn,
    EnemyTurn,
    Won,
    Lost
}

public class BattleManager : MonoBehaviour
{
    [Header("Escena y Animaciones")]
    [SerializeField] private Transform enemySpawnPoint;
    [SerializeField] private Animator playerAnimator;

    [Header("Tiempos")]
    [SerializeField] private float turnDelay = 0.7f;

    public BattleState State { get; private set; } = BattleState.Idle;
    public EnemyData CurrentEnemy { get; private set; }
    public int EnemyCurrentHP { get; private set; }
    public int EnemyMaxHP => CurrentEnemy != null ? CurrentEnemy.maxHP : 0;

    private GameObject currentEnemyInstance;
    private Animator enemyAnimator;

    // Eventos para conectar luego con la UI y Tienda de Lázaro
    public event Action<bool> OnTurnChanged;
    public event Action OnBattleUpdated;
    public event Action OnOpenShop;
    public event Action OnGameOver;
    public event Action OnRunVictory;

    public void StartBattle(EnemyData enemyData)
    {
        StopAllCoroutines();

        CurrentEnemy = enemyData;
        EnemyCurrentHP = enemyData.maxHP;

        SpawnEnemyVisual(enemyData);

        State = BattleState.PlayerTurn;
        OnBattleUpdated?.Invoke();
        OnTurnChanged?.Invoke(true);

        Debug.Log($"[COMBATE {RunManager.Instance.CurrentBattleIndex + 1}/{RunManager.Instance.TotalBattles}] " +
                  $"¡Aparece {CurrentEnemy.enemyName} ({EnemyCurrentHP} HP)! Tu turno.");
    }

    private void SpawnEnemyVisual(EnemyData enemyData)
    {
        if (currentEnemyInstance != null)
            Destroy(currentEnemyInstance);

        enemyAnimator = null;

        if (enemyData.enemyPrefab != null && enemySpawnPoint != null)
        {
            currentEnemyInstance = Instantiate(
                enemyData.enemyPrefab,
                enemySpawnPoint.position,
                Quaternion.identity,
                enemySpawnPoint
            );
            enemyAnimator = currentEnemyInstance.GetComponentInChildren<Animator>();
        }
    }

    // Llamar desde el botón "Atacar"
    public void OnAttackButton()
    {
        if (State != BattleState.PlayerTurn) return;
        StartCoroutine(PlayerAttackRoutine());
    }

    // Llamar desde el botón "Curar"
    public void OnHealButton()
    {
        if (State != BattleState.PlayerTurn) return;

        if (!RunManager.Instance.TryUsePotion())
        {
            Debug.Log("No te quedan pociones.");
            return;
        }

        OnBattleUpdated?.Invoke();
        Debug.Log($"Te curas. HP: {RunManager.Instance.CurrentHP}/{RunManager.Instance.MaxHP} | " +
                  $"Pociones: {RunManager.Instance.Potions}");

        StartCoroutine(EndPlayerTurnRoutine());
    }

    private IEnumerator PlayerAttackRoutine()
    {
        State = BattleState.EnemyTurn;
        OnTurnChanged?.Invoke(false);

        if (playerAnimator != null) playerAnimator.SetTrigger("Attack");

        int damage = RunManager.Instance.AttackDamage;
        EnemyCurrentHP = Mathf.Max(0, EnemyCurrentHP - damage);

        if (enemyAnimator != null) enemyAnimator.SetTrigger("Hit");

        OnBattleUpdated?.Invoke();
        Debug.Log($"Atacas por {damage} de daño. {CurrentEnemy.enemyName}: {EnemyCurrentHP}/{EnemyMaxHP} HP");

        yield return new WaitForSeconds(turnDelay);

        if (EnemyCurrentHP <= 0)
        {
            HandleBattleWon();
        }
        else
        {
            StartCoroutine(EnemyTurnRoutine());
        }
    }

    private IEnumerator EndPlayerTurnRoutine()
    {
        State = BattleState.EnemyTurn;
        OnTurnChanged?.Invoke(false);

        yield return new WaitForSeconds(turnDelay);
        StartCoroutine(EnemyTurnRoutine());
    }

    private IEnumerator EnemyTurnRoutine()
    {
        if (enemyAnimator != null) enemyAnimator.SetTrigger("Attack");

        int enemyDamage = CurrentEnemy.attackDamage;
        RunManager.Instance.TakeDamage(enemyDamage);

        if (playerAnimator != null) playerAnimator.SetTrigger("Hit");

        OnBattleUpdated?.Invoke();
        Debug.Log($"{CurrentEnemy.enemyName} te ataca por {enemyDamage}. Tu HP: {RunManager.Instance.CurrentHP}/{RunManager.Instance.MaxHP}");

        yield return new WaitForSeconds(turnDelay);

        if (RunManager.Instance.CurrentHP <= 0)
        {
            HandleBattleLost();
        }
        else
        {
            State = BattleState.PlayerTurn;
            OnTurnChanged?.Invoke(true);
            Debug.Log("Tu turno.");
        }
    }

    private void HandleBattleWon()
    {
        State = BattleState.Won;
        if (enemyAnimator != null) enemyAnimator.SetTrigger("Die");

        RunManager.Instance.AddCoins(CurrentEnemy.coinReward);
        OnBattleUpdated?.Invoke();

        if (RunManager.Instance.IsLastBattle)
        {
            Debug.Log("¡VICTORIA FINAL! Has completado todos los combates.");
            OnRunVictory?.Invoke();
        }
        else
        {
            Debug.Log($"¡Combate ganado! +{CurrentEnemy.coinReward} monedas (Total: {RunManager.Instance.Coins}).");
            OnOpenShop?.Invoke();
        }
    }

    private void HandleBattleLost()
    {
        State = BattleState.Lost;
        if (playerAnimator != null) playerAnimator.SetTrigger("Die");

        Debug.Log("Has muerto... Fin de la run.");
        OnGameOver?.Invoke();
    }
}
