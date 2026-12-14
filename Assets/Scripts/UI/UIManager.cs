using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("Referencias de Combate")]
    [SerializeField] private BattleManager battleManager;

    [Header("Paneles")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private ShopManager shopManager;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject victoryPanel;

    [Header("HUD - Jugador")]
    [SerializeField] private Slider playerHealthBar;
    [SerializeField] private TMP_Text playerHealthText;

    [Header("HUD - Enemigo")]
    [SerializeField] private Slider enemyHealthBar;
    [SerializeField] private TMP_Text enemyHealthText;
    [SerializeField] private TMP_Text enemyNameText;

    [Header("HUD - Información de Run")]
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text potionsText;
    [SerializeField] private TMP_Text damageText;

    [Header("Botones de Combate")]
    [SerializeField] private Button attackButton;
    [SerializeField] private Button healButton;

    [Header("Botones de Fin de Run")]
    [SerializeField] private Button restartButton;
    [SerializeField] private Button playAgainButton;

    private bool isPlayerTurn = true;

    private void Awake()
    {
        if (attackButton != null)
            attackButton.onClick.AddListener(HandleAttackClicked);

        if (healButton != null)
            healButton.onClick.AddListener(HandleHealClicked);

        if (restartButton != null)
            restartButton.onClick.AddListener(HandleRestartRun);

        if (playAgainButton != null)
            playAgainButton.onClick.AddListener(HandleRestartRun);

        ShowHUD();
    }

    private void Start()
    {
        if (battleManager == null)
            battleManager = FindAnyObjectByType<BattleManager>();

        if (RunManager.Instance != null)
            RunManager.Instance.OnStatsChanged += RefreshPlayerStats;

        if (battleManager != null)
        {
            battleManager.OnTurnChanged += HandleTurnChanged;
            battleManager.OnBattleUpdated += RefreshBattleUI;
            battleManager.OnOpenShop += ShowShop;
            battleManager.OnGameOver += ShowGameOver;
            battleManager.OnRunVictory += ShowVictory;

            isPlayerTurn = battleManager.State == BattleState.PlayerTurn;
        }
        else
        {
            Debug.LogWarning("UIManager: No se encontró BattleManager en la escena.");
        }

        if (shopManager != null)
            shopManager.OnShopClosed += ShowHUD;

        // Refresco inicial garantizado por si RunManager.Start() se ejecutó antes
        RefreshPlayerStats();
        RefreshBattleUI();
        RefreshActionButtons();
    }

    private void OnDestroy()
    {
        if (RunManager.Instance != null)
            RunManager.Instance.OnStatsChanged -= RefreshPlayerStats;

        if (battleManager != null)
        {
            battleManager.OnTurnChanged -= HandleTurnChanged;
            battleManager.OnBattleUpdated -= RefreshBattleUI;
            battleManager.OnOpenShop -= ShowShop;
            battleManager.OnGameOver -= ShowGameOver;
            battleManager.OnRunVictory -= ShowVictory;
        }

        if (shopManager != null)
            shopManager.OnShopClosed -= ShowHUD;
    }

    private void HandleAttackClicked()
    {
        if (battleManager != null)
            battleManager.OnAttackButton();
    }

    private void HandleHealClicked()
    {
        if (battleManager != null)
            battleManager.OnHealButton();
    }

    private void HandleRestartRun()
    {
        ShowHUD();

        if (RunManager.Instance != null)
            RunManager.Instance.ResetRun();
    }

    private void HandleTurnChanged(bool playerTurn)
    {
        isPlayerTurn = playerTurn;
        RefreshActionButtons();
    }

    private void RefreshPlayerStats()
    {
        if (RunManager.Instance == null) return;

        int currentHp = RunManager.Instance.CurrentHP;
        int maxHp = RunManager.Instance.MaxHP;

        if (playerHealthBar != null)
            playerHealthBar.value = maxHp > 0 ? Mathf.Clamp01((float)currentHp / maxHp) : 0f;

        if (playerHealthText != null)
            playerHealthText.text = $"{currentHp} / {maxHp}";

        if (coinsText != null)
            coinsText.text = $"Monedas: {RunManager.Instance.Coins}";

        if (potionsText != null)
            potionsText.text = $"Pociones: {RunManager.Instance.Potions}";

        if (damageText != null)
            damageText.text = $"Daño: {RunManager.Instance.AttackDamage}";

        if (roundText != null)
            roundText.text = $"Combate {RunManager.Instance.CurrentBattleIndex + 1} / {RunManager.Instance.TotalBattles}";

        RefreshActionButtons();
    }

    private void RefreshBattleUI()
    {
        RefreshPlayerStats();

        if (battleManager == null) return;

        int enemyHp = battleManager.EnemyCurrentHP;
        int enemyMaxHp = battleManager.EnemyMaxHP;

        if (enemyHealthBar != null)
            enemyHealthBar.value = enemyMaxHp > 0 ? Mathf.Clamp01((float)enemyHp / enemyMaxHp) : 0f;

        if (enemyHealthText != null)
            enemyHealthText.text = $"{enemyHp} / {enemyMaxHp}";

        if (enemyNameText != null && battleManager.CurrentEnemy != null)
            enemyNameText.text = battleManager.CurrentEnemy.enemyName;
    }

    private void RefreshActionButtons()
    {
        bool hasPotions = RunManager.Instance != null && RunManager.Instance.Potions > 0;

        if (attackButton != null)
            attackButton.interactable = isPlayerTurn;

        if (healButton != null)
            healButton.interactable = isPlayerTurn && hasPotions;
    }

    public void ShowHUD()
    {
        SetPanels(hud: true, shop: false, gameOver: false, victory: false);
    }

    public void ShowShop()
    {
        SetPanels(hud: false, shop: true, gameOver: false, victory: false);

        if (shopManager != null)
            shopManager.RefreshUI();
    }

    public void ShowGameOver()
    {
        SetPanels(hud: false, shop: false, gameOver: true, victory: false);
    }

    public void ShowVictory()
    {
        SetPanels(hud: false, shop: false, gameOver: false, victory: true);
    }

    private void SetPanels(bool hud, bool shop, bool gameOver, bool victory)
    {
        if (hudPanel != null) hudPanel.SetActive(hud);
        if (shopManager != null) shopManager.gameObject.SetActive(shop);
        if (gameOverPanel != null) gameOverPanel.SetActive(gameOver);
        if (victoryPanel != null) victoryPanel.SetActive(victory);
    }
}