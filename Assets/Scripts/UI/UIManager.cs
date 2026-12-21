using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("Referencias de Combate")]
    [SerializeField] private BattleManager battleManager;

    [Header("Paneles")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private ShopManager shopManager;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject victoryPanel;

    [Header("Pantalla de Inicio")]
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;

    [Header("HUD - Jugador")]
    [SerializeField] private Slider playerHealthBar;
    [SerializeField] private TMP_Text playerHealthText;
    [SerializeField] private TMP_Text playerNameText;

    [Header("HUD - Furor")]
    [SerializeField] private Slider furyBar;
    [SerializeField] private TMP_Text furyText;
    [SerializeField] private Color heavyReadyColor = new Color(1f, 0.72f, 0.15f, 1f);
    [SerializeField] private Color heavyNormalColor = Color.white;

    [Header("HUD - Enemigo")]
    [SerializeField] private Slider enemyHealthBar;
    [SerializeField] private TMP_Text enemyHealthText;
    [SerializeField] private TMP_Text enemyNameText;

    [Header("HUD - Información de Run")]
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text potionsText;
    [SerializeField] private TMP_Text damageText;

    [Header("HUD - Historial de Combate")]
    [SerializeField] private TMP_Text combatLogText;
    [SerializeField] private int maxLogLines = 5;

    [Header("Botones de Combate")]
    [SerializeField] private Button attackButton;
    [SerializeField] private Button heavyAttackButton;
    [SerializeField] private Button healButton;

    [Header("Botones de Fin de Run")]
    [SerializeField] private Button restartButton;
    [SerializeField] private Button playAgainButton;

    private readonly Queue<string> logLines = new Queue<string>();
    private bool isPlayerTurn = true;
    private bool isFuryFull = false;

    private void Awake()
    {
        if (playerNameInput == null && startPanel != null)
            playerNameInput = startPanel.GetComponentInChildren<TMP_InputField>(true);

        if (playerNameText == null && hudPanel != null)
        {
            foreach (TMP_Text tmp in hudPanel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (tmp.gameObject.name == "PlayerNameText")
                {
                    playerNameText = tmp;
                    break;
                }
            }
        }

        if (playButton != null)
            playButton.onClick.AddListener(HandlePlayGame);

        if (quitButton != null)
            quitButton.onClick.AddListener(HandleQuitGame);

        if (attackButton != null)
            attackButton.onClick.AddListener(HandleAttackClicked);

        if (heavyAttackButton != null)
            heavyAttackButton.onClick.AddListener(HandleHeavyAttackClicked);

        if (healButton != null)
            healButton.onClick.AddListener(HandleHealClicked);

        if (restartButton != null)
            restartButton.onClick.AddListener(HandleRestartRun);

        if (playAgainButton != null)
            playAgainButton.onClick.AddListener(HandleRestartRun);

        ShowStart();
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

            battleManager.OnFuryChanged += UpdateFuryBar;
            battleManager.OnCombatLog += AddCombatLog;

            isPlayerTurn = battleManager.State == BattleState.PlayerTurn;
        }
        else
        {
            Debug.LogWarning("UIManager: No se encontró BattleManager en la escena.");
        }

        if (shopManager != null)
            shopManager.OnShopClosed += ShowHUD;

        UpdateFuryBar(0, 3);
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

            battleManager.OnFuryChanged -= UpdateFuryBar;
            battleManager.OnCombatLog -= AddCombatLog;
        }

        if (shopManager != null)
            shopManager.OnShopClosed -= ShowHUD;
    }

    private void HandlePlayGame()
    {
        ClearCombatLog();
        UpdateFuryBar(0, 3);
        ShowHUD();

        if (RunManager.Instance != null)
            RunManager.Instance.SetPlayerName(playerNameInput != null ? playerNameInput.text : string.Empty);

        if (playerNameText != null && RunManager.Instance != null)
            playerNameText.text = RunManager.Instance.PlayerName;

        string startMsg = RunManager.Instance != null
            ? $"¡Comienza la aventura de {RunManager.Instance.PlayerName}!"
            : "¡Comienza la aventura!";
        AddCombatLog(startMsg);

        if (RunManager.Instance != null)
            RunManager.Instance.ResetRun();
    }

    private void HandleQuitGame()
    {
        Debug.Log("Saliendo del juego...");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void HandleAttackClicked()
    {
        if (battleManager != null)
            battleManager.OnAttackButton();
    }

    private void HandleHeavyAttackClicked()
    {
        if (battleManager == null) return;

        battleManager.OnHeavyAttackButton();
    }

    private void HandleHealClicked()
    {
        if (battleManager != null)
            battleManager.OnHealButton();
    }

    private void HandleRestartRun()
    {
        ClearCombatLog();
        UpdateFuryBar(0, 3);
        ShowHUD();

        if (RunManager.Instance != null)
            RunManager.Instance.ResetRun();
    }

    private void HandleTurnChanged(bool playerTurn)
    {
        isPlayerTurn = playerTurn;
        RefreshActionButtons();
    }

    public void UpdateFuryBar(int current, int max)
    {
        isFuryFull = max > 0 && current >= max;

        if (furyBar != null)
        {
            furyBar.maxValue = max > 0 ? max : 3;
            furyBar.value = Mathf.Clamp(current, 0, furyBar.maxValue);
        }

        if (furyText != null)
            furyText.text = $"Furor: {current} / {max}";

        RefreshActionButtons();
    }

    public void AddCombatLog(string msg)
    {
        if (string.IsNullOrWhiteSpace(msg)) return;

        logLines.Enqueue(msg);
        while (logLines.Count > maxLogLines)
            logLines.Dequeue();

        if (combatLogText != null)
            combatLogText.text = string.Join("\n", logLines);
    }

    public void ClearCombatLog()
    {
        logLines.Clear();
        if (combatLogText != null)
            combatLogText.text = string.Empty;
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

        if (playerNameText != null)
            playerNameText.text = RunManager.Instance.PlayerName;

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

        bool canHeavyAttack = isPlayerTurn && RunManager.Instance != null && RunManager.Instance.HasFullFury;

        if (attackButton != null)
            attackButton.interactable = isPlayerTurn;

        if (heavyAttackButton != null)
        {
            heavyAttackButton.interactable = canHeavyAttack;
            if (heavyAttackButton.image != null)
                heavyAttackButton.image.color = canHeavyAttack ? heavyReadyColor : heavyNormalColor;
        }

        if (healButton != null)
            healButton.interactable = isPlayerTurn && hasPotions;
    }

    public void ShowStart()
    {
        SetPanels(start: true, hud: false, shop: false, gameOver: false, victory: false);
    }

    public void ShowHUD()
    {
        SetPanels(start: false, hud: true, shop: false, gameOver: false, victory: false);
    }

    public void ShowShop()
    {
        SetPanels(start: false, hud: false, shop: true, gameOver: false, victory: false);

        if (shopManager != null)
            shopManager.RefreshUI();
    }

    public void ShowGameOver()
    {
        SetPanels(start: false, hud: false, shop: false, gameOver: true, victory: false);
    }

    public void ShowVictory()
    {
        SetPanels(start: false, hud: false, shop: false, gameOver: false, victory: true);
    }

    private void SetPanels(bool start, bool hud, bool shop, bool gameOver, bool victory)
    {
        if (startPanel != null) startPanel.SetActive(start);
        if (hudPanel != null) hudPanel.SetActive(hud);
        if (shopManager != null) shopManager.gameObject.SetActive(shop);
        if (gameOverPanel != null) gameOverPanel.SetActive(gameOver);
        if (victoryPanel != null) victoryPanel.SetActive(victory);
    }
}