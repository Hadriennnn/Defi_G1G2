using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/*
 * RÉSUMÉ : Contrôleur complet de l'onglet d'inspection de tour (fixé à droite de l'écran)
 * et de son tiroir latéral de détail de gemme (qui s'ouvre à gauche du panneau).
 * IMPORTANT : À placer sur un GameObject parent TOUJOURS ACTIF (ex: TowerInspectorManager).
 */
public class TowerInspectorUI : MonoBehaviour
{
    [Header("Panneaux")]
    [SerializeField] private GameObject inspectorPanel;
    [SerializeField] private GameObject gemDetailPanel;

    [Header("En-tête & État de la Tour")]
    [SerializeField] private TextMeshProUGUI towerNameText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI descriptionText;

    [Header("Les 4 Statistiques")]
    [SerializeField] private TextMeshProUGUI damageText;
    [SerializeField] private TextMeshProUGUI fireRateText;
    [SerializeField] private TextMeshProUGUI attackTypeText;
    [SerializeField] private TextMeshProUGUI elementTypeText;

    [Header("Ciblage (Bouton externe gauche)")]
    [SerializeField] private Button targetingButton;
    [SerializeField] private TextMeshProUGUI targetingButtonText;

    [Header("Sockets & Achat en Or")]
    [SerializeField] private Button addSocketButton;
    [SerializeField] private TextMeshProUGUI addSocketButtonText;
    [SerializeField] private TextMeshProUGUI socketCountText;
    [SerializeField] private Transform socketsContainer;
    [SerializeField] private GameObject gemSlotPrefab;

    [Header("Tags d'Effets Spéciaux (Haut du panneau - Optionnel)")]
    [SerializeField] private Transform effectBadgesContainer;
    [SerializeField] private GameObject effectBadgePrefab;

    [Header("Tiroir Latéral de Gemme (à gauche)")]
    [SerializeField] private Image gemDetailIcon;
    [SerializeField] private TextMeshProUGUI gemDetailNameText;
    [SerializeField] private TextMeshProUGUI gemDetailArchetypeText;
    [SerializeField] private TextMeshProUGUI gemDetailCategoryText;
    [SerializeField] private TextMeshProUGUI gemDetailDescriptionText;
    [SerializeField] private Button deleteGemButton;

    [Header("Couleurs d'Affichage")]
    [SerializeField] private Color statNormalColor = Color.white;
    [SerializeField] private Color statBoostedColor = new Color(0.4f, 1f, 0.45f);
    [SerializeField] private Color statReducedColor = new Color(1f, 0.4f, 0.4f);
    [SerializeField] private Color statusActiveColor = new Color(0.4f, 1f, 0.45f);
    [SerializeField] private Color statusWarningColor = new Color(1f, 0.65f, 0.2f);
    [SerializeField] private Color socketMaxColor = new Color(1f, 0.35f, 0.35f);

    private BasicTower currentTower;
    private SocketManager currentSockets;
    private int selectedGemIndex = -1;

    void Awake()
    {
        if (inspectorPanel == gameObject)
        {
            Debug.LogError("[TowerInspectorUI] Ne place pas ce script directement sur Panel_TowerInspector ! Place-le sur un GameObject parent toujours actif (ex: TowerInspectorManager).");
            return;
        }

        HideInspector();
    }

    void OnEnable()
    {
        GameEvents.OnTowerSelected += OpenInspector;
        GameEvents.OnTowerDeselected += HideInspector;
        GameEvents.OnGoldChanged += HandleGoldChanged;
        GameEvents.OnGameStateChanged += HandleGameStateChanged;
    }

    void OnDisable()
    {
        GameEvents.OnTowerSelected -= OpenInspector;
        GameEvents.OnTowerDeselected -= HideInspector;
        GameEvents.OnGoldChanged -= HandleGoldChanged;
        GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        UnsubscribeFromCurrentTower();
    }

    private void OpenInspector(BasicTower tower)
    {
        if (tower == null)
        {
            HideInspector();
            return;
        }

        // Si on change de tour, on ferme l'ancien tiroir de gemme
        if (currentTower != tower)
        {
            UnsubscribeFromCurrentTower();
            currentTower = tower;
            currentSockets = tower.GetComponent<SocketManager>();
            selectedGemIndex = -1;
            CloseGemDetailPanel();

            if (currentTower != null) currentTower.OnTowerStateChanged += RefreshAll;
            if (currentSockets != null) currentSockets.OnSocketsChanged += RefreshAll;
        }

        if (inspectorPanel != null) inspectorPanel.SetActive(true);
        RefreshAll();
    }

    private void HideInspector()
    {
        UnsubscribeFromCurrentTower();
        currentTower = null;
        selectedGemIndex = -1;

        CloseGemDetailPanel();
        if (inspectorPanel != null) inspectorPanel.SetActive(false);
    }

    private void UnsubscribeFromCurrentTower()
    {
        if (currentTower != null) currentTower.OnTowerStateChanged -= RefreshAll;
        if (currentSockets != null) currentSockets.OnSocketsChanged -= RefreshAll;
        currentSockets = null;
    }

    private void HandleGoldChanged(int newGold)
    {
        if (currentTower != null) RefreshSocketPurchaseUI();
    }

    private void HandleGameStateChanged(GameState state)
    {
        if (state == GameState.GameOver)
        {
            HideInspector();
            return;
        }

        if (currentTower != null)
        {
            RefreshAll();
        }
    }

    private bool IsPreparationPhase()
    {
        return GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.PreparationPhase;
    }

    // --- RAFRAÎCHISSEMENT COMPLET DE L'INTERFACE ---

    private void RefreshAll()
    {
        if (currentTower == null)
        {
            HideInspector();
            return;
        }

        bool isPrep = IsPreparationPhase();

        // 1. Identité & État
        if (towerNameText != null) towerNameText.text = currentTower.towerName;
        if (descriptionText != null) descriptionText.text = currentTower.towerDescription;

        if (statusText != null)
        {
            statusText.text = currentTower.GetStatusText();
            statusText.color = (currentTower.hasCore && !currentTower.isStunned) ? statusActiveColor : statusWarningColor;
        }

        // 2. Les 4 Statistiques
        if (damageText != null && currentTower.Damage != null)
        {
            float dmg = currentTower.Damage.Value;
            damageText.text = $"Dégâts : {dmg:0.##}";
            damageText.color = GetStatColor(dmg, currentTower.Damage.baseValue);
        }

        if (fireRateText != null && currentTower.FireRate != null)
        {
            float rate = currentTower.FireRate.Value;
            fireRateText.text = $"Vitesse : {rate:0.##}/s";
            fireRateText.color = GetStatColor(rate, currentTower.FireRate.baseValue);
        }

        if (attackTypeText != null)
        {
            attackTypeText.text = currentTower.attackType.ToString();
        }

        if (elementTypeText != null)
        {
            elementTypeText.text = currentTower.ActiveElement.ToString();
            elementTypeText.color = GetElementColor(currentTower.ActiveElement);
        }

        // 3. Priorité de ciblage (verrouillée en combat)
        if (targetingButton != null) targetingButton.interactable = isPrep;
        if (targetingButtonText != null) targetingButtonText.text = currentTower.GetTargetingModeLabel();

        // 4. Sockets, Achat en Or & Tags d'effets spéciaux
        RefreshSocketPurchaseUI();
        RefreshSocketSlots();
        RefreshEffectBadges();
        RefreshGemDetailPanel();
    }

    private void RefreshSocketPurchaseUI()
    {
        if (currentSockets == null) return;

        bool isPrep = IsPreparationPhase();
        bool canUnlockMore = currentSockets.CanUnlockMoreSockets;

        if (socketCountText != null)
        {
            socketCountText.text = $"{currentSockets.UnlockedSockets}/{currentSockets.MaxSockets}";
            socketCountText.color = canUnlockMore ? statNormalColor : socketMaxColor;
        }

        if (addSocketButton != null)
        {
            if (!canUnlockMore)
            {
                addSocketButton.interactable = false;
                if (addSocketButtonText != null) addSocketButtonText.text = "Sockets MAX";
            }
            else
            {
                int cost = currentSockets.GetNextSocketUnlockCost();
                bool hasGold = GoldManager.Instance != null && GoldManager.Instance.HasEnoughGold(cost);

                addSocketButton.interactable = isPrep && hasGold;

                if (addSocketButtonText != null)
                {
                    if (!isPrep) addSocketButtonText.text = $"Verrouillé en combat ({cost} Or)";
                    else addSocketButtonText.text = $"+1 Socket ({cost} Or)";
                }
            }
        }
    }

    private void RefreshSocketSlots()
    {
        if (socketsContainer == null || gemSlotPrefab == null || currentSockets == null) return;

        // Nettoie les anciens cercles
        for (int i = socketsContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(socketsContainer.GetChild(i).gameObject);
        }

        int unlockedCount = currentSockets.UnlockedSockets;
        IReadOnlyList<EquippedGemEntry> equipped = currentSockets.EquippedGems;

        // Si la gemme qui était inspectée n'existe plus, on referme le tiroir
        if (selectedGemIndex >= equipped.Count)
        {
            selectedGemIndex = -1;
        }

        for (int i = 0; i < unlockedCount; i++)
        {
            GameObject slotObj = Instantiate(gemSlotPrefab, socketsContainer);
            GemSlotUI slotUI = slotObj.GetComponent<GemSlotUI>();

            if (slotUI == null) continue;

            if (i < equipped.Count)
            {
                bool isSelected = (i == selectedGemIndex);
                slotUI.SetupFilled(i, equipped[i], isSelected, HandleGemSlotClicked);
            }
            else
            {
                slotUI.SetupEmpty(i, HandleGemSlotClicked);
            }
        }
    }

    private void RefreshEffectBadges()
    {
        if (effectBadgesContainer == null || effectBadgePrefab == null || currentSockets == null) return;

        for (int i = effectBadgesContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(effectBadgesContainer.GetChild(i).gameObject);
        }

        IReadOnlyList<EquippedGemEntry> equipped = currentSockets.EquippedGems;
        for (int i = 0; i < equipped.Count; i++)
        {
            GemCardData cardData = equipped[i].CardData;
            if (cardData == null || cardData.specialEffectBadges == null) continue;

            foreach (GemEffectBadge badge in cardData.specialEffectBadges)
            {
                GameObject badgeObj = Instantiate(effectBadgePrefab, effectBadgesContainer);

                Image img = badgeObj.GetComponentInChildren<Image>();
                if (img != null && badge.icon != null) img.sprite = badge.icon;

                TextMeshProUGUI txt = badgeObj.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.text = badge.tagName;
            }
        }
    }

    private void HandleGemSlotClicked(int index)
    {
        // Re-cliquer sur la même gemme referme le tiroir
        if (selectedGemIndex == index)
        {
            selectedGemIndex = -1;
            CloseGemDetailPanel();
            RefreshSocketSlots();
            return;
        }

        selectedGemIndex = index;
        RefreshGemDetailPanel();
        RefreshSocketSlots();
    }

    private void RefreshGemDetailPanel()
    {
        if (gemDetailPanel == null) return;

        if (currentSockets == null || selectedGemIndex < 0 || selectedGemIndex >= currentSockets.EquippedGems.Count)
        {
            CloseGemDetailPanel();
            return;
        }

        EquippedGemEntry entry = currentSockets.EquippedGems[selectedGemIndex];
        GemCardData data = entry.CardData;

        gemDetailPanel.SetActive(true);

        if (gemDetailIcon != null)
        {
            bool hasIcon = data != null && data.icon != null;
            gemDetailIcon.sprite = hasIcon ? data.icon : null;
            gemDetailIcon.enabled = hasIcon;
        }

        if (gemDetailNameText != null)
        {
            gemDetailNameText.text = data != null ? data.nomCarte : entry.Effect.GemId;
        }

        if (gemDetailArchetypeText != null)
        {
            ElementType el = (data != null) ? data.gemElement : entry.Effect.Element;
            gemDetailArchetypeText.text = el.ToString();
            gemDetailArchetypeText.color = GetElementColor(el);
        }

        if (gemDetailCategoryText != null)
        {
            gemDetailCategoryText.text = (entry.Effect.Category == GemCategory.Noyau) ? "Noyau" : "Augment";
        }

        if (gemDetailDescriptionText != null)
        {
            gemDetailDescriptionText.text = data != null ? data.description : "";
        }

        if (deleteGemButton != null)
        {
            deleteGemButton.interactable = IsPreparationPhase();
        }
    }

    private void CloseGemDetailPanel()
    {
        if (gemDetailPanel != null) gemDetailPanel.SetActive(false);
    }

    // --- ACTIONS DES BOUTONS UI (À RELIER DANS L'INSPECTEUR) ---

    public void OnCloseInspectorClicked()
    {
        GameEvents.TriggerTowerDeselected();
    }

    public void OnCloseGemDetailClicked()
    {
        selectedGemIndex = -1;
        CloseGemDetailPanel();
        RefreshSocketSlots();
    }

    public void OnAddSocketClicked()
    {
        if (currentSockets != null)
        {
            currentSockets.TryUnlockNextSocket();
        }
    }

    public void OnTargetingCycleClicked()
    {
        if (currentTower != null)
        {
            currentTower.CycleTargetingMode();
        }
    }

    public void OnDeleteGemClicked()
    {
        if (currentSockets == null || selectedGemIndex < 0) return;

        if (currentSockets.RemoveGemAt(selectedGemIndex))
        {
            selectedGemIndex = -1;
            CloseGemDetailPanel();
        }
    }

    // --- OUTILS COULEURS ---

    private Color GetStatColor(float currentValue, float baseValue)
    {
        if (currentValue > baseValue + 0.001f) return statBoostedColor;
        if (currentValue < baseValue - 0.001f) return statReducedColor;
        return statNormalColor;
    }

    private Color GetElementColor(ElementType element)
    {
        switch (element)
        {
            case ElementType.Normal: return Color.white;
            case ElementType.Feu: return new Color(1f, 0.45f, 0.15f);
            case ElementType.Glace: return Color.cyan;
            case ElementType.Foudre: return Color.yellow;
            default: return Color.white;
        }
    }
}