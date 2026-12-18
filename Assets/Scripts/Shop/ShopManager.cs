using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum ShopUpgradeType
{
    Attack,
    MaxHP,
    Potion,
    HealAmount,
    FullHeal
}

[Serializable]
public class ShopUpgrade
{
    public string upgradeName;
    public string description;
    public int cost;
    public int value;
    public ShopUpgradeType type;
}

[Serializable]
public class ShopSlotUI
{
    public Button button;
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public TMP_Text priceText;
}

public class ShopManager : MonoBehaviour
{
    [Header("Interfaz de Tienda")]
    [SerializeField] private TMP_Text shopCoinsText;
    [SerializeField] private ShopSlotUI[] upgradeSlots = new ShopSlotUI[3];
    [SerializeField] private Button nextBattleButton;

    [Header("Colores de Precio")]
    [SerializeField] private Color affordableColor = Color.white;
    [SerializeField] private Color unaffordableColor = new Color(1f, 0.35f, 0.35f, 1f);

    [Header("Catálogo de Mejoras (6-8 opciones)")]
    [SerializeField] private List<ShopUpgrade> catalog = new List<ShopUpgrade>
    {
        new ShopUpgrade { upgradeName = "Filo Afilado",      description = "+2 Daño",              cost = 10, value = 2,  type = ShopUpgradeType.Attack },
        new ShopUpgrade { upgradeName = "Espada Rúnica",     description = "+4 Daño",              cost = 18, value = 4,  type = ShopUpgradeType.Attack },
        new ShopUpgrade { upgradeName = "Coraza Ligera",     description = "+5 Vida Máx.",         cost = 10, value = 5,  type = ShopUpgradeType.MaxHP },
        new ShopUpgrade { upgradeName = "Vitalidad Férrea",  description = "+10 Vida Máx.",        cost = 18, value = 10, type = ShopUpgradeType.MaxHP },
        new ShopUpgrade { upgradeName = "Frasco Rojo",       description = "+1 Poción",            cost = 8,  value = 1,  type = ShopUpgradeType.Potion },
        new ShopUpgrade { upgradeName = "Alquimia Superior", description = "+5 Potencia Curación", cost = 12, value = 5,  type = ShopUpgradeType.HealAmount },
        new ShopUpgrade { upgradeName = "Bendición Total",   description = "Curación completa",    cost = 14, value = 0,  type = ShopUpgradeType.FullHeal }
    };

    // Eventos para UIManager y para el Tendero 2D (Práctica 2.3)
    public event Action OnShopOpened;
    public event Action OnShopClosing;
    public event Action OnShopClosed;
    public event Action OnPurchaseMade;
    public event Action OnPurchaseFailed;

    private ShopUpgrade[] currentOffers;
    private bool[] slotPurchased;
    private bool isClosing;

    private void Awake()
    {
        EnsureArraysInitialized();

        for (int i = 0; i < upgradeSlots.Length; i++)
        {
            int slotIndex = i; // Copia local necesaria para que cada botón recuerde su propio índice
            if (upgradeSlots[i] != null && upgradeSlots[i].button != null)
                upgradeSlots[i].button.onClick.AddListener(() => TryBuySlot(slotIndex));
        }

        if (nextBattleButton != null)
            nextBattleButton.onClick.AddListener(NextBattle);
    }

    private void OnEnable()
    {
        isClosing = false;
        if (nextBattleButton != null)
            nextBattleButton.interactable = true;
        if (RunManager.Instance != null)
            RunManager.Instance.OnStatsChanged += RefreshUI;

        RollRandomOffers();
        RefreshUI();
        OnShopOpened?.Invoke();
    }

    private void OnDisable()
    {
        if (RunManager.Instance != null)
            RunManager.Instance.OnStatsChanged -= RefreshUI;
    }

    private void EnsureArraysInitialized()
    {
        int slotCount = upgradeSlots != null ? upgradeSlots.Length : 0;
        if (currentOffers == null || currentOffers.Length != slotCount)
            currentOffers = new ShopUpgrade[slotCount];

        if (slotPurchased == null || slotPurchased.Length != slotCount)
            slotPurchased = new bool[slotCount];
    }

    private void RollRandomOffers()
    {
        EnsureArraysInitialized();

        List<ShopUpgrade> pool = new List<ShopUpgrade>(catalog);

        // Barajado Fisher-Yates para sacar 3 ofertas distintas sin repetidos
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        for (int i = 0; i < upgradeSlots.Length; i++)
        {
            slotPurchased[i] = false;
            currentOffers[i] = i < pool.Count ? pool[i] : null;
        }
    }

    public void RefreshUI()
    {
        if (RunManager.Instance == null) return;
        EnsureArraysInitialized();

        int coins = RunManager.Instance.Coins;

        if (shopCoinsText != null)
            shopCoinsText.text = $"Monedas: {coins}";

        for (int i = 0; i < upgradeSlots.Length; i++)
        {
            ShopSlotUI slot = upgradeSlots[i];
            ShopUpgrade offer = i < currentOffers.Length ? currentOffers[i] : null;

            if (slot == null || slot.button == null) continue;

            if (offer == null)
            {
                slot.button.gameObject.SetActive(false);
                continue;
            }

            slot.button.gameObject.SetActive(true);

            if (slot.titleText != null)
                slot.titleText.text = offer.upgradeName;

            if (slot.descriptionText != null)
                slot.descriptionText.text = offer.description;

            if (slotPurchased[i])
            {
                slot.button.interactable = false;
                if (slot.priceText != null)
                {
                    slot.priceText.text = "COMPRADO";
                    slot.priceText.color = affordableColor;
                }
            }
            else
            {
                slot.button.interactable = true;
                if (slot.priceText != null)
                {
                    slot.priceText.text = $"{offer.cost} monedas";
                    slot.priceText.color = coins >= offer.cost ? affordableColor : unaffordableColor;
                }
            }
        }
    }

    private void TryBuySlot(int index)
    {
        if (isClosing) return;
        if (RunManager.Instance == null) return;
        if (index < 0 || index >= currentOffers.Length) return;
        if (slotPurchased[index] || currentOffers[index] == null) return;

        ShopUpgrade offer = currentOffers[index];

        if (!RunManager.Instance.TrySpendCoins(offer.cost))
        {
            Debug.Log($"No tienes monedas suficientes para {offer.upgradeName} ({offer.cost}).");
            OnPurchaseFailed?.Invoke();
            return;
        }

        ApplyUpgrade(offer);
        slotPurchased[index] = true;
        RefreshUI();
        OnPurchaseMade?.Invoke();
    }

    private void ApplyUpgrade(ShopUpgrade offer)
    {
        switch (offer.type)
        {
            case ShopUpgradeType.Attack:
                RunManager.Instance.UpgradeAttack(offer.value);
                break;

            case ShopUpgradeType.MaxHP:
                RunManager.Instance.UpgradeMaxHP(offer.value);
                break;

            case ShopUpgradeType.Potion:
                RunManager.Instance.AddPotions(offer.value);
                break;

            case ShopUpgradeType.HealAmount:
                // [SPRINT 2 JUAN] Descomentar cuando exista UpgradeHealAmount en RunManager:
                // RunManager.Instance.UpgradeHealAmount(offer.value);
                Debug.Log($"[Pendiente Sprint 2] +{offer.value} potencia de curación.");
                break;

            case ShopUpgradeType.FullHeal:
                // [SPRINT 2 JUAN] Descomentar cuando exista FullHeal en RunManager:
                // RunManager.Instance.FullHeal();
                Debug.Log("[Pendiente Sprint 2] Curación completa aplicada.");
                break;
        }
    }

    private void NextBattle()
    {
        if (isClosing) return;
        StartCoroutine(CloseShopRoutine());
    }

    private System.Collections.IEnumerator CloseShopRoutine()
    {
        isClosing = true;
        if (nextBattleButton != null)
            nextBattleButton.interactable = false;

        // 1. Avisa a la tendera para que haga Farewell durante 0,75 s
        OnShopClosing?.Invoke();

        yield return new WaitForSeconds(0.75f);

        isClosing = false;

        // 2. Arranca el siguiente combate ANTES de mostrar el HUD (así el HUD ya sale actualizado)
        if (RunManager.Instance != null)
            RunManager.Instance.StartNextBattle();

        // 3. Ahora sí avisa a UIManager para que muestre el HUD y oculte Shop_Panel
        OnShopClosed?.Invoke();

        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }
}