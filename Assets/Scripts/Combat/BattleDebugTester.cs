using UnityEngine;
using UnityEngine.InputSystem;

public class BattleDebugTester : MonoBehaviour
{
    [SerializeField] private BattleManager battleManager;

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || battleManager == null) return;

        // 1: Atacar
        if (kb.digit1Key.wasPressedThisFrame)
            battleManager.OnAttackButton();

        // 2: Curar (Poción)
        if (kb.digit2Key.wasPressedThisFrame)
            battleManager.OnHealButton();

        // 3: Simular compra en tienda (+2 Daño por 10 monedas)
        if (kb.digit3Key.wasPressedThisFrame && battleManager.State == BattleState.Won)
        {
            if (RunManager.Instance.TrySpendCoins(10))
            {
                RunManager.Instance.UpgradeAttack(2);
                Debug.Log($"[TIENDA TEST] +2 Daño comprado. Daño: {RunManager.Instance.AttackDamage} | Monedas: {RunManager.Instance.Coins}");
            }
            else
            {
                Debug.Log("[TIENDA TEST] No tienes monedas suficientes.");
            }
        }

        // N: Siguiente combate (al ganar al Slime)
        if (kb.nKey.wasPressedThisFrame && battleManager.State == BattleState.Won && !RunManager.Instance.IsLastBattle)
            RunManager.Instance.StartNextBattle();

        // R: Reiniciar Run completa
        if (kb.rKey.wasPressedThisFrame)
            RunManager.Instance.ResetRun();
    }
}