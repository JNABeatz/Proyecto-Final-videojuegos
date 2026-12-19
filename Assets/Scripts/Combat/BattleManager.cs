using System;
using System.Collections;
using UnityEngine;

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
    [SerializeField, Range(0f, 1f)] private float lowHealthThreshold = 0.3f;

    [Header("Pausas entre Animaciones")]
    [SerializeField] private float attackWindupDelay = 0.35f;
    [SerializeField] private float afterHitDelay = 0.65f;
    [SerializeField] private float beforeEnemyTurnDelay = 0.45f;
    [SerializeField] private float deathDelay = 1.1f;

    public BattleState State { get; private set; } = BattleState.Idle;
    public EnemyData CurrentEnemy { get; private set; }
    public int EnemyCurrentHP { get; private set; }
    public int EnemyMaxHP => CurrentEnemy != null ? CurrentEnemy.maxHP : 0;

    private GameObject currentEnemyInstance;
    private Animator enemyAnimator;
    private BossController bossController;
    private int enemyHealsRemaining;

    private string PlayerName =>
        (RunManager.Instance != null && !string.IsNullOrEmpty(RunManager.Instance.PlayerName))
            ? RunManager.Instance.PlayerName
            : "Héroe";

    // Eventos para UIManager (Lázaro)
    public event Action<bool> OnTurnChanged;
    public event Action OnBattleUpdated;
    public event Action<int, int> OnFuryChanged;
    public event Action<string> OnCombatLog;
    public event Action OnOpenShop;
    public event Action OnGameOver;
    public event Action OnRunVictory;

    public void ResetPlayerAnimator()
    {
        if (playerAnimator == null) return;
        playerAnimator.Rebind();
        playerAnimator.Update(0f);
    }

    public void StartBattle(EnemyData enemyData)
    {
        StopAllCoroutines();

        CurrentEnemy = enemyData;
        EnemyCurrentHP = enemyData.maxHP;
        enemyHealsRemaining = enemyData.maxHealsPerBattle;

        SpawnEnemyVisual(enemyData);
        UpdatePlayerLowHealthAnim();

        State = BattleState.PlayerTurn;
        OnBattleUpdated?.Invoke();
        NotifyFuryChanged();
        OnTurnChanged?.Invoke(true);

        LogCombat($"¡Aparece {CurrentEnemy.enemyName} ({EnemyCurrentHP} HP)!");
    }

    private void SpawnEnemyVisual(EnemyData enemyData)
    {
        if (currentEnemyInstance != null)
            Destroy(currentEnemyInstance);

        enemyAnimator = null;
        bossController = null;

        if (enemyData.enemyPrefab != null && enemySpawnPoint != null)
        {
            currentEnemyInstance = Instantiate(
                enemyData.enemyPrefab,
                enemySpawnPoint.position,
                Quaternion.identity,
                enemySpawnPoint
            );
            enemyAnimator = currentEnemyInstance.GetComponentInChildren<Animator>();
            bossController = currentEnemyInstance.GetComponentInChildren<BossController>();
        }
    }

    public void OnAttackButton()
    {
        if (State != BattleState.PlayerTurn) return;
        StartCoroutine(PlayerAttackRoutine(isHeavy: false));
    }

    public void OnHeavyAttackButton()
    {
        if (State != BattleState.PlayerTurn) return;
        if (!RunManager.Instance.HasFullFury) return;

        StartCoroutine(PlayerAttackRoutine(isHeavy: true));
    }

    public void OnHealButton()
    {
        if (State != BattleState.PlayerTurn) return;

        int hpBefore = RunManager.Instance.CurrentHP;
        if (!RunManager.Instance.TryUsePotion())
        {
            LogCombat($"{PlayerName} no tiene pociones.");
            return;
        }

        int healed = RunManager.Instance.CurrentHP - hpBefore;

        if (RunManager.Instance.Fury > 0)
        {
            RunManager.Instance.ResetFury();
            NotifyFuryChanged();
        }

        UpdatePlayerLowHealthAnim();
        OnBattleUpdated?.Invoke();
        LogCombat($"{PlayerName} se cura +{healed} HP (Furor reiniciado).");

        StartCoroutine(EndPlayerTurnRoutine());
    }

    private IEnumerator PlayerAttackRoutine(bool isHeavy)
    {
        State = BattleState.EnemyTurn;
        OnTurnChanged?.Invoke(false);

        int damage;
        if (isHeavy)
        {
            damage = RunManager.Instance.GetRandomHeavyAttackDamage();
            RunManager.Instance.ResetFury();
            TriggerAnim(playerAnimator, "JumpAttack", "Attack");
        }
        else
        {
            damage = RunManager.Instance.GetRandomAttackDamage();

            if (RunManager.Instance.HasFullFury)
                RunManager.Instance.ResetFury();
            else
                RunManager.Instance.AddFury(1);

            TriggerAnim(playerAnimator, "Attack");
        }

        NotifyFuryChanged();

        yield return new WaitForSeconds(attackWindupDelay);

        EnemyCurrentHP = Mathf.Max(0, EnemyCurrentHP - damage);

        bool interruptedBoss = false;
        if (bossController != null)
        {
            interruptedBoss = bossController.OnPlayerAttackReaction(isHeavy, EnemyCurrentHP, EnemyMaxHP, LogCombat);
        }
        else
        {
            TriggerAnim(enemyAnimator, "Hit");
        }

        OnBattleUpdated?.Invoke();

        if (interruptedBoss)
        {
            LogCombat($"¡ATAQUE FUERTE ({damage} daño)! ¡{PlayerName} aturde a {CurrentEnemy.enemyName} e interrumpe su ataque!");
        }
        else
        {
            LogCombat(isHeavy
                ? $"¡ATAQUE FUERTE! {PlayerName} hace {damage} de daño a {CurrentEnemy.enemyName}."
                : $"{PlayerName} ataca a {CurrentEnemy.enemyName} por {damage} de daño.");
        }

        yield return new WaitForSeconds(afterHitDelay);

        if (EnemyCurrentHP <= 0)
        {
            StartCoroutine(HandleBattleWonRoutine());
        }
        else
        {
            yield return new WaitForSeconds(beforeEnemyTurnDelay);
            StartCoroutine(EnemyTurnRoutine());
        }
    }

    private IEnumerator EndPlayerTurnRoutine()
    {
        State = BattleState.EnemyTurn;
        OnTurnChanged?.Invoke(false);

        yield return new WaitForSeconds(afterHitDelay + beforeEnemyTurnDelay);
        StartCoroutine(EnemyTurnRoutine());
    }

    private IEnumerator EnemyTurnRoutine()
    {
        if (bossController != null)
        {
            yield return StartCoroutine(bossController.ExecuteBossTurn(ApplyEnemyDamageToPlayer, LogCombat));
        }
        else
        {
            bool canHeal = enemyHealsRemaining > 0
                && EnemyCurrentHP < EnemyMaxHP
                && EnemyMaxHP > 0
                && (float)EnemyCurrentHP / EnemyMaxHP <= CurrentEnemy.healWhenBelowHPPercent;

            if (canHeal && UnityEngine.Random.value < 0.5f)
            {
                enemyHealsRemaining--;
                int hpBefore = EnemyCurrentHP;
                EnemyCurrentHP = Mathf.Min(EnemyMaxHP, EnemyCurrentHP + CurrentEnemy.healAmount);
                int healed = EnemyCurrentHP - hpBefore;

                OnBattleUpdated?.Invoke();
                LogCombat($"{CurrentEnemy.enemyName} se cura +{healed} HP.");

                yield return new WaitForSeconds(afterHitDelay);
            }
            else
            {
                bool useHeavy = UnityEngine.Random.value < CurrentEnemy.heavyAttackChance;
                int enemyDamage = useHeavy
                    ? UnityEngine.Random.Range(CurrentEnemy.minHeavyDamage, CurrentEnemy.maxHeavyDamage + 1)
                    : UnityEngine.Random.Range(CurrentEnemy.minAttackDamage, CurrentEnemy.maxAttackDamage + 1);

                string trigger = useHeavy ? CurrentEnemy.heavyAttackTrigger : CurrentEnemy.attackTrigger;
                TriggerAnim(enemyAnimator, trigger, "Attack", "Attack1");

                yield return new WaitForSeconds(attackWindupDelay);

                string hitMsg = useHeavy
                    ? $"¡{CurrentEnemy.enemyName} lanza ataque fuerte a {PlayerName} ({enemyDamage} daño)!"
                    : $"{CurrentEnemy.enemyName} ataca a {PlayerName} por {enemyDamage} de daño.";

                ApplyEnemyDamageToPlayer(enemyDamage, hitMsg);

                yield return new WaitForSeconds(afterHitDelay);
            }
        }

        if (RunManager.Instance.CurrentHP <= 0)
        {
            StartCoroutine(HandleBattleLostRoutine());
        }
        else
        {
            State = BattleState.PlayerTurn;
            OnTurnChanged?.Invoke(true);
        }
    }

    private void ApplyEnemyDamageToPlayer(int enemyDamage, string logMessage)
    {
        RunManager.Instance.TakeDamage(enemyDamage);
        TriggerAnim(playerAnimator, "Hit");
        UpdatePlayerLowHealthAnim();
        OnBattleUpdated?.Invoke();
        LogCombat(logMessage);
    }

    private IEnumerator HandleBattleWonRoutine()
    {
        State = BattleState.Won;
        if (bossController != null)
            bossController.PlayDeath();
        else
            TriggerAnim(enemyAnimator, "Die");

        RunManager.Instance.AddCoins(CurrentEnemy.coinReward);
        OnBattleUpdated?.Invoke();
        LogCombat($"¡{PlayerName} derrota a {CurrentEnemy.enemyName}! (+{CurrentEnemy.coinReward} monedas)");

        yield return new WaitForSeconds(deathDelay);

        if (currentEnemyInstance != null)
        {
            Destroy(currentEnemyInstance);
            currentEnemyInstance = null;
            enemyAnimator = null;
            bossController = null;
        }

        if (RunManager.Instance.IsLastBattle)
            OnRunVictory?.Invoke();
        else
            OnOpenShop?.Invoke();
    }

    private IEnumerator HandleBattleLostRoutine()
    {
        State = BattleState.Lost;
        TriggerAnim(playerAnimator, "Die");
        LogCombat($"{PlayerName} ha caído en combate...");

        yield return new WaitForSeconds(deathDelay);

        OnGameOver?.Invoke();
    }

    private void UpdatePlayerLowHealthAnim()
    {
        if (playerAnimator == null || RunManager.Instance == null) return;

        bool isLow = RunManager.Instance.MaxHP > 0
            && (float)RunManager.Instance.CurrentHP / RunManager.Instance.MaxHP <= lowHealthThreshold;

        if (HasParameter(playerAnimator, "IsLowHealth"))
            playerAnimator.SetBool("IsLowHealth", isLow);
    }

    private void TriggerAnim(Animator anim, params string[] candidateTriggers)
    {
        if (anim == null) return;

        foreach (string trig in candidateTriggers)
        {
            if (!string.IsNullOrEmpty(trig) && HasParameter(anim, trig))
            {
                anim.SetTrigger(trig);
                return;
            }
        }
    }

    private bool HasParameter(Animator anim, string paramName)
    {
        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            if (p.name == paramName) return true;
        }
        return false;
    }

    private void NotifyFuryChanged()
    {
        if (RunManager.Instance != null)
            OnFuryChanged?.Invoke(RunManager.Instance.Fury, RunManager.Instance.MaxFury);
    }

    private void LogCombat(string message)
    {
        Debug.Log(message);
        OnCombatLog?.Invoke(message);
    }
}
