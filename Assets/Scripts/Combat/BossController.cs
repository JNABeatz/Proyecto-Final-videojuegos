using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Controla las animaciones reactivas (Práctica 2.3 Ani-mate) y ataques del Boss final:
/// - Combo doble de ataques normales
/// - Ataque en 2 turnos: Turno 1 Charging -> Turno 2 Salto Aplastante (Jump -> In_Air -> Land)
/// - Reacción Stagger si el jugador interrumpe la carga con Ataque Fuerte
/// </summary>
public class BossController : MonoBehaviour
{
    [Header("Componentes")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Combo Doble (Ataque Normal)")]
    [SerializeField] private int comboHits = 2;
    [SerializeField] private int comboMinDamage = 4;
    [SerializeField] private int comboMaxDamage = 5;
    [SerializeField] private float comboHitWindup = 0.28f;
    [SerializeField] private float delayBetweenHits = 0.32f;

    [Header("Salto Aplastante (2 Turnos)")]
    [SerializeField] private int slamMinDamage = 14;
    [SerializeField] private int slamMaxDamage = 18;
    [SerializeField, Range(0f, 1f)] private float chargeChance = 0.45f;
    [SerializeField] private float chargeWaitDelay = 0.7f;
    [SerializeField] private float jumpHeight = 1.15f;
    [SerializeField] private float jumpDuration = 0.72f;
    [SerializeField] private float landRecoveryDelay = 0.55f;

    [Header("Fase 2 (< 50% HP)")]
    [SerializeField, Range(0f, 1f)] private float enragedHPPercent = 0.5f;

    [Header("Ajuste de Posición en Arena")]
    [SerializeField] private float spawnXOffset = -0.35f;
    [SerializeField] private float spawnYOffset = 0.16f;

    private static readonly int IsChargingHash = Animator.StringToHash("IsCharging");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int IsEnragedHash = Animator.StringToHash("IsEnraged");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int StaggerHash = Animator.StringToHash("Stagger");
    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int DieHash = Animator.StringToHash("Die");

    public bool IsCharging { get; private set; }
    public bool IsEnraged { get; private set; }

    private Vector3 groundLocalPos;
    private bool justChargedLastTurn;

    private string PlayerName =>
        (RunManager.Instance != null && !string.IsNullOrEmpty(RunManager.Instance.PlayerName))
            ? RunManager.Instance.PlayerName
            : "Héroe";

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        transform.localPosition += new Vector3(spawnXOffset, spawnYOffset, 0f);
        groundLocalPos = transform.localPosition;

        if (animator != null)
        {
            animator.SetBool(IsGroundedHash, true);
            animator.SetBool(IsChargingHash, false);
            animator.SetBool(IsEnragedHash, false);
        }
    }

    /// <summary>
    /// Reacción del Boss según lo que haga el jugador (Práctica 2.3 Ani-mate).
    /// Devuelve true si el Ataque Fuerte del jugador interrumpió la carga del Boss.
    /// </summary>
    public bool OnPlayerAttackReaction(bool isHeavyAttack, int enemyCurrentHP, int enemyMaxHP, Action<string> onLog)
    {
        if (!IsEnraged && enemyCurrentHP > 0 && enemyMaxHP > 0 &&
            (float)enemyCurrentHP / enemyMaxHP <= enragedHPPercent)
        {
            IsEnraged = true;
            if (animator != null) animator.SetBool(IsEnragedHash, true);
            onLog?.Invoke("¡El Coloso Abisal entra en Furia!");
        }

        if (enemyCurrentHP <= 0)
        {
            IsCharging = false;
            if (animator != null) animator.SetBool(IsChargingHash, false);
            return false;
        }

        if (isHeavyAttack && IsCharging)
        {
            IsCharging = false;
            if (animator != null)
            {
                animator.SetBool(IsChargingHash, false);
                animator.SetTrigger(StaggerHash);
            }
            return true;
        }

        if (animator != null)
            animator.SetTrigger(HitHash);

        return false;
    }

    public void PlayDeath()
    {
        IsCharging = false;
        transform.localPosition = groundLocalPos;

        if (animator != null)
        {
            animator.SetBool(IsChargingHash, false);
            animator.SetBool(IsGroundedHash, true);
            animator.SetTrigger(DieHash);
        }
    }

    public IEnumerator ExecuteBossTurn(Action<int, string> onDealDamage, Action<string> onLog)
    {
        if (IsCharging)
        {
            yield return StartCoroutine(ExecuteJumpSlamRoutine(onDealDamage));
            justChargedLastTurn = false;
            yield break;
        }

        float effectiveChargeChance = IsEnraged ? Mathf.Min(0.65f, chargeChance + 0.15f) : chargeChance;
        bool shouldCharge = !justChargedLastTurn && UnityEngine.Random.value < effectiveChargeChance;

        if (shouldCharge)
        {
            IsCharging = true;
            justChargedLastTurn = true;
            if (animator != null) animator.SetBool(IsChargingHash, true);

            onLog?.Invoke("¡Coloso Abisal se agacha y prepara un Salto Aplastante! (Cúrate o interrúmpelo con Ataque Fuerte)");
            yield return new WaitForSeconds(chargeWaitDelay);
        }
        else
        {
            justChargedLastTurn = false;
            yield return StartCoroutine(ExecuteDoubleAttackRoutine(onDealDamage));
        }
    }

    private IEnumerator ExecuteDoubleAttackRoutine(Action<int, string> onDealDamage)
    {
        for (int i = 0; i < comboHits; i++)
        {
            if (animator != null) animator.SetTrigger(AttackHash);

            yield return new WaitForSeconds(comboHitWindup);

            int dmg = UnityEngine.Random.Range(comboMinDamage, comboMaxDamage + 1);
            onDealDamage?.Invoke(dmg, $"Coloso Abisal golpea a {PlayerName} ({i + 1}/{comboHits}) por {dmg} de daño.");

            if (RunManager.Instance != null && RunManager.Instance.CurrentHP <= 0)
                break;

            if (i < comboHits - 1)
                yield return new WaitForSeconds(delayBetweenHits);
        }

        yield return new WaitForSeconds(0.45f);
    }

    private IEnumerator ExecuteJumpSlamRoutine(Action<int, string> onDealDamage)
    {
        IsCharging = false;
        if (animator != null)
        {
            animator.SetBool(IsChargingHash, false);
            animator.SetBool(IsGroundedHash, false);
            animator.SetTrigger(JumpHash);
        }

        // Trayectoria parabólica real en Y: Jump -> In_Air -> Land
        float elapsed = 0f;
        while (elapsed < jumpDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / jumpDuration);
            float yOffset = 4f * jumpHeight * t * (1f - t);
            transform.localPosition = groundLocalPos + new Vector3(0f, yOffset, 0f);
            yield return null;
        }

        transform.localPosition = groundLocalPos;
        if (animator != null)
            animator.SetBool(IsGroundedHash, true);

        int slamDamage = UnityEngine.Random.Range(slamMinDamage, slamMaxDamage + 1);
        onDealDamage?.Invoke(slamDamage, $"¡Coloso Abisal cae sobre {PlayerName} con Salto Aplastante por {slamDamage} de daño!");

        yield return new WaitForSeconds(landRecoveryDelay);
    }
}
