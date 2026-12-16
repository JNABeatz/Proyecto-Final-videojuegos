using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopManager : MonoBehaviour
{
    [Header("Interfaz de Tienda")]
    [SerializeField] private TMP_Text shopCoinsText;        
    [SerializeField] private Button damageUpgradeButton;    
    [SerializeField] private Button healthUpgradeButton;    
    [SerializeField] private Button potionUpgradeButton;    
    [SerializeField] private Button nextBattleButton;       

    [Header("Configuración de Mejoras (MVP)")]
    [SerializeField] private int damageCost = 10;
    [SerializeField] private int damageBonus = 2;

    [SerializeField] private int healthCost = 10;
    [SerializeField] private int healthBonus = 5;

    [SerializeField] private int potionCost = 8;
    [SerializeField] private int potionBonus = 1;

    public event Action OnShopClosed;   // Se dispara al cerrar la tienda
    public event Action OnPurchaseMade; // Se dispara tras cada compra válida

    private void Awake()
    {
        // Comprobaciones defensiva
        if (damageUpgradeButton != null)
            // AddListener conecta por código el clic del botón con el método BuyXXX
            damageUpgradeButton.onClick.AddListener(BuyDamage);

        if (healthUpgradeButton != null)
            healthUpgradeButton.onClick.AddListener(BuyHealth);

        if (potionUpgradeButton != null)
            potionUpgradeButton.onClick.AddListener(BuyPotion);

        if (nextBattleButton != null)
            nextBattleButton.onClick.AddListener(NextBattle);
    }

    // OnEnable se ejecuta CADA VEZ al entrar a la tienda
    private void OnEnable()
    {
        if (RunManager.Instance != null)
            // Nos suscribimos (+=) al evento OnStatsChanged: cada vez que cambie el oro o stats, se ejecutará RefreshUI
            RunManager.Instance.OnStatsChanged += RefreshUI;

        // Refrescamos manualmente al instante para que las monedas y botones aparezcan actualizados desde el primer frame
        RefreshUI();
    }

    // OnDisable se ejecuta CADA VEZ al cerrar la tienda
    private void OnDisable()
    {
        if (RunManager.Instance != null)
            // Nos desuscribimos (-=) para no acumular suscripciones repetidas ni intentar refrescar una tienda cerrada
            RunManager.Instance.OnStatsChanged -= RefreshUI;
    }

    // Sincroniza los textos y el estado clicable de los botones con las monedas actuales de la run
    // Es "public" para que UIManager también pueda invocarlo explícitamente si lo necesita
    public void RefreshUI()
    {
        if (RunManager.Instance == null) return;

        // Leemos una sola vez las monedas actuales y las guardamos en una variable local
        int coins = RunManager.Instance.Coins;

        if (shopCoinsText != null)
            // Interpolación de cadenas ($"...") para insertar el valor entero de "coins" dentro del texto
            shopCoinsText.text = $"Monedas: {coins}";

        // La expresión "coins >= coste" devuelve true o false; asignarlo a "interactable" activa o bloquea el botón
        if (damageUpgradeButton != null)
            damageUpgradeButton.interactable = coins >= damageCost;

        if (healthUpgradeButton != null)
            healthUpgradeButton.interactable = coins >= healthCost;

        if (potionUpgradeButton != null)
            potionUpgradeButton.interactable = coins >= potionCost;
    }

    // Se ejecuta al pulsar el botón de mejorar daño
    private void BuyDamage()
    {
        if (RunManager.Instance == null) return;

        // TrySpendCoins comprueba si hay saldo suficiente; si lo hay, resta las monedas y devuelve true
        if (RunManager.Instance.TrySpendCoins(damageCost))
        {
            // Aplica la subida de ataque en RunManager (esto además dispara OnStatsChanged -> llama a RefreshUI)
            RunManager.Instance.UpgradeAttack(damageBonus);
            // El operador "?." solo ejecuta Invoke() si hay al menos un suscriptor, evitando errores si nadie escucha aún
            OnPurchaseMade?.Invoke();
        }
    }

    // Se ejecuta al pulsar el botón de mejorar vida máxima.
    private void BuyHealth()
    {
        if (RunManager.Instance == null) return;

        if (RunManager.Instance.TrySpendCoins(healthCost))
        {
            // Sube la vida máxima (y suma esa diferencia a la vida actual dentro de RunManager)
            RunManager.Instance.UpgradeMaxHP(healthBonus);
            OnPurchaseMade?.Invoke();
        }
    }

    // Se ejecuta al pulsar el botón de comprar una poción
    private void BuyPotion()
    {
        if (RunManager.Instance == null) return;

        if (RunManager.Instance.TrySpendCoins(potionCost))
        {
            // Añade la poción al inventario del jugador en RunManager
            RunManager.Instance.AddPotions(potionBonus);
            OnPurchaseMade?.Invoke();
        }
    }

    // Se ejecuta al pulsar el botón "Siguiente combate"
    private void NextBattle()
    {
        // Desactiva este propio GameObject (Shop_Panel), lo que dispara automáticamente OnDisable()
        gameObject.SetActive(false);
        // Avisa a los oyentes (UIManager) de que la tienda se ha cerrado para que vuelvan a mostrar el HUD
        OnShopClosed?.Invoke();

        if (RunManager.Instance != null)
            // Ordena a RunManager incrementar el índice del combate y generar el siguiente enemigo
            RunManager.Instance.StartNextBattle();
    }
}