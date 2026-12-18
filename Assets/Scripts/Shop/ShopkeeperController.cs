using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ShopkeeperController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private ShopManager shopManager;
    [SerializeField] private Animator animator;
    [SerializeField] private RectTransform visualRect;
    [SerializeField] private RectTransform nextBattleButtonRect;

    [Header("Umbrales de Distancia en Canvas (Práctica 2.3)")]
    [Tooltip("Distancia al cursor (unidades de Shop_Panel) para pasar a Greet (walk_to_player)")]
    [SerializeField] private float detectionThreshold = 460f;
    [Tooltip("Distancia al cursor (unidades de Shop_Panel) para pasar a NoMoney (interact_player)")]
    [SerializeField] private float interactionThreshold = 190f;
    [SerializeField] private bool useCursorDistanceThresholds = true;

    [Header("Tiempos de Reacción a Eventos de Tienda")]
    [SerializeField] private float openGreetDuration = 1.8f;
    [SerializeField] private float noMoneyDuration = 1.2f;

    [Header("Física del Salto de Celebración (jump / in_air / land)")]
    [SerializeField] private float jumpAnticipationDelay = 0.17f; // Duración de Celebrate_Start
    [SerializeField] private float jumpForce = 450f;
    [SerializeField] private float gravity = 1500f;
    [SerializeField] private float groundTolerance = 0.5f;

    // Hashes de parámetros del Animator
    private static readonly int IsGreetingHash = Animator.StringToHash("IsGreeting");
    private static readonly int IsNoMoneyHash  = Animator.StringToHash("IsNoMoney");
    private static readonly int IsFarewellHash = Animator.StringToHash("IsFarewell");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int JumpHash       = Animator.StringToHash("Jump");

    private RectTransform selfRect;
    private RectTransform referenceSpace;
    private Canvas parentCanvas;
    private Vector2 baseAnchoredPos;

    private float greetTimer;
    private float noMoneyTimer;
    private bool isClosingShop;

    // Estado físico vertical para jump / in_air / land
    private float verticalVelocity;
    private bool isGrounded = true;
    private bool isPreparingJump;
    private float jumpDelayTimer;

    private void Awake()
    {
        selfRect = (RectTransform)transform;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (visualRect == null && animator != null)
            visualRect = animator.GetComponent<RectTransform>();

        if (shopManager == null)
            shopManager = GetComponentInParent<ShopManager>();

        parentCanvas = GetComponentInParent<Canvas>();
        referenceSpace = transform.parent as RectTransform;

        if (visualRect != null)
            baseAnchoredPos = visualRect.anchoredPosition;
    }

    private void OnEnable()
    {
        if (shopManager != null)
        {
            shopManager.OnShopOpened += HandleShopOpened;
            shopManager.OnShopClosing += HandleShopClosing;
            shopManager.OnPurchaseMade += HandlePurchaseMade;
            shopManager.OnPurchaseFailed += HandlePurchaseFailed;
        }

        ResetShopkeeperState();
        HandleShopOpened();
    }

    private void OnDisable()
    {
        if (shopManager != null)
        {
            shopManager.OnShopOpened -= HandleShopOpened;
            shopManager.OnShopClosing -= HandleShopClosing;
            shopManager.OnPurchaseMade -= HandlePurchaseMade;
            shopManager.OnPurchaseFailed -= HandlePurchaseFailed;
        }
    }

    private void ResetShopkeeperState()
    {
        isClosingShop = false;
        noMoneyTimer = 0f;
        greetTimer = 0f;
        verticalVelocity = 0f;
        isGrounded = true;
        isPreparingJump = false;
        jumpDelayTimer = 0f;

        if (visualRect != null)
            visualRect.anchoredPosition = baseAnchoredPos;

        if (animator != null)
        {
            animator.SetBool(IsFarewellHash, false);
            animator.SetBool(IsNoMoneyHash, false);
            animator.SetBool(IsGreetingHash, false);
            animator.SetBool(IsGroundedHash, true);
        }
    }

    private void Update()
    {
        if (animator == null || visualRect == null) return;

        Camera canvasCam = GetCanvasCamera();
        Vector2 pointerScreenPos = GetPointerScreenPosition();

        // 1. Criterio de Farewell (walk_away): cursor sobre "Siguiente combate" o cierre en curso.
        bool hoveringExit = nextBattleButtonRect != null &&
                            RectTransformUtility.RectangleContainsScreenPoint(nextBattleButtonRect, pointerScreenPos, canvasCam);
        bool isFarewell = isClosingShop || hoveringExit;

        if (isFarewell)
            isPreparingJump = false;

        // 2. Física vertical real del salto (jump -> in_air -> land) y detección de suelo
        UpdateJumpPhysics();

        // 3. Bloqueo de Farewell hasta que el criterio deje de cumplirse
        if (isFarewell)
        {
            animator.SetBool(IsFarewellHash, true);
            animator.SetBool(IsGreetingHash, false);
            animator.SetBool(IsNoMoneyHash, false);
            animator.SetBool(IsGroundedHash, isGrounded);
            return;
        }

        // 4. Temporizadores de eventos de la tienda
        if (greetTimer > 0f) greetTimer -= Time.deltaTime;
        if (noMoneyTimer > 0f) noMoneyTimer -= Time.deltaTime;

        // 5. Evaluación de umbrales de distancia respecto al centro real de la tendera
        bool inInteractionRange = false;
        bool inDetectionRange = false;

        if (useCursorDistanceThresholds)
        {
            float distance = GetCursorDistanceToShopkeeper(pointerScreenPos, canvasCam);
            inInteractionRange = distance < interactionThreshold;
            inDetectionRange = distance < detectionThreshold;
        }

        bool isNoMoney = (noMoneyTimer > 0f) || inInteractionRange;
        bool isGreeting = !isNoMoney && ((greetTimer > 0f) || inDetectionRange);

        animator.SetBool(IsFarewellHash, false);
        animator.SetBool(IsNoMoneyHash, isNoMoney);
        animator.SetBool(IsGreetingHash, isGreeting);
        animator.SetBool(IsGroundedHash, isGrounded);
    }

    private void UpdateJumpPhysics()
    {
        if (isPreparingJump)
        {
            jumpDelayTimer -= Time.deltaTime;
            if (jumpDelayTimer <= 0f)
            {
                isPreparingJump = false;
                verticalVelocity = jumpForce;
                isGrounded = false;

                Vector2 pos = visualRect.anchoredPosition;
                pos.y = baseAnchoredPos.y + groundTolerance + 0.5f;
                visualRect.anchoredPosition = pos;
            }
            return;
        }

        Vector2 currentPos = visualRect.anchoredPosition;
        float heightAboveGround = currentPos.y - baseAnchoredPos.y;

        if (heightAboveGround > groundTolerance || verticalVelocity > 0f)
        {
            verticalVelocity -= gravity * Time.deltaTime;
            currentPos.y += verticalVelocity * Time.deltaTime;

            if (currentPos.y <= baseAnchoredPos.y)
            {
                currentPos.y = baseAnchoredPos.y;
                verticalVelocity = 0f;
                isGrounded = true;
            }
            else
            {
                isGrounded = false;
            }

            visualRect.anchoredPosition = currentPos;
        }
        else
        {
            isGrounded = true;
            verticalVelocity = 0f;
        }
    }

    private void HandleShopOpened()
    {
        if (isClosingShop) return;
        greetTimer = openGreetDuration;
    }

    private void HandleShopClosing()
    {
        isClosingShop = true;
        isPreparingJump = false;
    }

    private void HandlePurchaseFailed()
    {
        if (isClosingShop) return;
        noMoneyTimer = noMoneyDuration;
    }

    private void HandlePurchaseMade()
    {
        if (isClosingShop || !isGrounded || isPreparingJump) return;

        noMoneyTimer = 0f;
        isPreparingJump = true;
        jumpDelayTimer = jumpAnticipationDelay;
        animator.SetTrigger(JumpHash);
    }

    private float GetCursorDistanceToShopkeeper(Vector2 pointerScreenPos, Camera canvasCam)
    {
        if (referenceSpace == null || selfRect == null) return float.MaxValue;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                referenceSpace, pointerScreenPos, canvasCam, out Vector2 cursorLocalPos))
            return float.MaxValue;

        // Centro visual real de la tendera en el mismo espacio de coordenadas que el cursor
        Vector3 worldCenter = selfRect.TransformPoint(selfRect.rect.center);
        Vector2 shopkeeperCenterLocal = referenceSpace.InverseTransformPoint(worldCenter);

        return Vector2.Distance(cursorLocalPos, shopkeeperCenterLocal);
    }

    private Camera GetCanvasCamera()
    {
        if (parentCanvas == null) return null;
        Canvas root = parentCanvas.rootCanvas;
        if (root.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        return root.worldCamera != null ? root.worldCamera : Camera.main;
    }

    private Vector2 GetPointerScreenPosition()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
            return Mouse.current.position.ReadValue();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.mousePosition;
#else
        return Vector2.zero;
#endif
    }

    private void OnDrawGizmosSelected()
    {
        RectTransform rect = transform as RectTransform;
        RectTransform parentRect = transform.parent as RectTransform;
        if (rect == null || parentRect == null) return;

        Vector3 centerWorld = rect.TransformPoint(rect.rect.center);
        float scale = parentRect.lossyScale.x;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(centerWorld, detectionThreshold * scale);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(centerWorld, interactionThreshold * scale);
    }

    [ContextMenu("Probar Salto de Celebración")]
    private void DebugTestJump()
    {
        HandlePurchaseMade();
    }
}