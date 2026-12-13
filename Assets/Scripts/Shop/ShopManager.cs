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

    public event Action OnShopClosed;
    public event Action OnPurchaseMade; // Útil luego para la animación de salto del NPC 3D

    private void Awake()
    {
        if (damageUpgradeButton != null)
            damageUpgradeButton.onClick.AddListener(BuyDamage);

        if (healthUpgradeButton != null)
            healthUpgradeButton.onClick.AddListener(BuyHealth);

        if (potionUpgradeButton != null)
            potionUpgradeButton.onClick.AddListener(BuyPotion);

        if (nextBattleButton != null)
            nextBattleButton.onClick.AddListener(NextBattle);
    }

    private void OnEnable()
    {
        if (RunManager.Instance != null)
            RunManager.Instance.OnStatsChanged += RefreshUI;

        RefreshUI();
    }

    private void OnDisable()
    {
        if (RunManager.Instance != null)
            RunManager.Instance.OnStatsChanged -= RefreshUI;
    }

    public void RefreshUI()
    {
        if (RunManager.Instance == null) return;

        int coins = RunManager.Instance.Coins;

        if (shopCoinsText != null)
            shopCoinsText.text = $"Monedas: {coins}";

        if (damageUpgradeButton != null)
            damageUpgradeButton.interactable = coins >= damageCost;

        if (healthUpgradeButton != null)
            healthUpgradeButton.interactable = coins >= healthCost;

        if (potionUpgradeButton != null)
            potionUpgradeButton.interactable = coins >= potionCost;
    }

    private void BuyDamage()
    {
        if (RunManager.Instance == null) return;

        if (RunManager.Instance.TrySpendCoins(damageCost))
        {
            RunManager.Instance.UpgradeAttack(damageBonus);
            OnPurchaseMade?.Invoke();
        }
    }

    private void BuyHealth()
    {
        if (RunManager.Instance == null) return;

        if (RunManager.Instance.TrySpendCoins(healthCost))
        {
            RunManager.Instance.UpgradeMaxHP(healthBonus);
            OnPurchaseMade?.Invoke();
        }
    }

    private void BuyPotion()
    {
        if (RunManager.Instance == null) return;

        if (RunManager.Instance.TrySpendCoins(potionCost))
        {
            RunManager.Instance.AddPotions(potionBonus);
            OnPurchaseMade?.Invoke();
        }
    }

    private void NextBattle()
    {
        gameObject.SetActive(false);
        OnShopClosed?.Invoke();

        if (RunManager.Instance != null)
            RunManager.Instance.StartNextBattle();
    }
}