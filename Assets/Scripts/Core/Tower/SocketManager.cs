using System;
using System.Collections.Generic;
using UnityEngine;

public class EquippedGemEntry
{
    public GemCardData CardData { get; }
    public IGemEffect Effect { get; }

    public EquippedGemEntry(GemCardData cardData, IGemEffect effect)
    {
        CardData = cardData;
        Effect = effect;
    }
}

[RequireComponent(typeof(BasicTower))]
public class SocketManager : MonoBehaviour
{
    [Header("Configuration des Sockets")]
    [Tooltip("Nombre de sockets ouverts dès la pose de la tour (ex: 2).")]
    public int startingUnlockedSockets = 2;

    [Tooltip("Nombre maximum de sockets atteignable sur cette tour (ex: 3, ou 4/5 plus tard).")]
    public int maxSockets = 3;

    [Header("Coût de Déblocage en Or")]
    [Tooltip("Coût en Or du premier socket acheté.")]
    public int baseUnlockCost = 15;
    [Tooltip("Augmentation du coût pour chaque socket supplémentaire acheté.")]
    public int unlockCostIncrement = 15;

    public int UnlockedSockets { get; private set; }
    public int MaxSockets => maxSockets;
    public bool CanUnlockMoreSockets => UnlockedSockets < maxSockets;
    public IReadOnlyList<EquippedGemEntry> EquippedGems => equippedGems;

    public event Action OnSocketsChanged;

    private List<EquippedGemEntry> equippedGems = new List<EquippedGemEntry>();
    private BasicTower tower;
    private TowerVisuals visuals;

    void Awake()
    {
        tower = GetComponent<BasicTower>();
        visuals = GetComponentInChildren<TowerVisuals>();
        UnlockedSockets = Mathf.Clamp(startingUnlockedSockets, 1, Mathf.Max(1, maxSockets));
    }

    void Update()
    {
        if (tower == null || !tower.hasCore || tower.isStunned) return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.ActionPhase) return;

        // Tick pour les futures gemmes passives à chrono ou à aura
        for (int i = 0; i < equippedGems.Count; i++)
        {
            if (equippedGems[i].Effect is IUpdatableGemEffect updatable)
            {
                updatable.OnUpdate(tower, Time.deltaTime);
            }
        }
    }

    public int GetNextSocketUnlockCost()
    {
        int alreadyBought = Mathf.Max(0, UnlockedSockets - startingUnlockedSockets);
        return baseUnlockCost + (alreadyBought * unlockCostIncrement);
    }

    public bool TryUnlockNextSocket()
    {
        // Verrouillé en combat
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.PreparationPhase)
        {
            Debug.LogWarning("[SocketManager] Impossible d'ajouter un socket pendant le combat.");
            return false;
        }

        if (!CanUnlockMoreSockets)
        {
            Debug.LogWarning($"[SocketManager] {gameObject.name} a déjà atteint son maximum de sockets ({maxSockets}).");
            return false;
        }

        int cost = GetNextSocketUnlockCost();
        if (GoldManager.Instance == null || !GoldManager.Instance.TrySpendGold(cost))
        {
            return false;
        }

        UnlockedSockets++;
        Debug.Log($"[SocketManager] Nouveau socket débloqué sur {gameObject.name} ({UnlockedSockets}/{maxSockets}) pour {cost} Or.");
        OnSocketsChanged?.Invoke();
        return true;
    }

    public bool HasCore()
    {
        for (int i = 0; i < equippedGems.Count; i++)
        {
            if (equippedGems[i].Effect.Category == GemCategory.Noyau)
                return true;
        }
        return false;
    }

    public bool HasGemId(string gemId)
    {
        for (int i = 0; i < equippedGems.Count; i++)
        {
            if (equippedGems[i].Effect.GemId == gemId)
                return true;
        }
        return false;
    }

    public bool CanInsertGem(GemCardData gemCard)
    {
        if (gemCard == null) return false;

        if (equippedGems.Count >= UnlockedSockets)
        {
            Debug.LogWarning($"[SocketManager] Plus d'emplacement libre dans {gameObject.name} ({equippedGems.Count}/{UnlockedSockets}).");
            return false;
        }

        if (gemCard.gemCategory == GemCategory.Noyau && HasCore())
        {
            Debug.LogWarning($"[SocketManager] {gameObject.name} possède déjà un Noyau ! Supprimez-le d'abord si vous voulez en changer.");
            return false;
        }

        if (!gemCard.CanEquipOn(tower, this))
        {
            Debug.LogWarning($"[SocketManager] La gemme {gemCard.nomCarte} ne peut pas être équipée sur {gameObject.name}.");
            return false;
        }

        return true;
    }

    public bool InsertGem(GemCardData gemCard, IGemEffect gemEffect)
    {
        if (!CanInsertGem(gemCard) || gemEffect == null) return false;

        EquippedGemEntry entry = new EquippedGemEntry(gemCard, gemEffect);
        equippedGems.Add(entry);
        gemEffect.Equip(tower);

        RefreshCoreState();
        OnSocketsChanged?.Invoke();
        tower.NotifyStateChanged();

        Debug.Log($"[SocketManager] Gemme '{gemCard.nomCarte}' ({gemEffect.Category}) insérée dans {gameObject.name}.");
        return true;
    }

    public bool RemoveGemAt(int index)
    {
        // Verrouillé en combat
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.PreparationPhase)
        {
            Debug.LogWarning("[SocketManager] Impossible de supprimer une gemme pendant le combat.");
            return false;
        }

        if (index < 0 || index >= equippedGems.Count) return false;

        EquippedGemEntry entry = equippedGems[index];
        entry.Effect.Unequip(tower);
        equippedGems.RemoveAt(index);

        Debug.Log($"[SocketManager] Gemme '{entry.CardData.nomCarte}' supprimée définitivement de {gameObject.name}.");

        RefreshCoreState();
        OnSocketsChanged?.Invoke();
        tower.NotifyStateChanged();
        return true;
    }

    private void RefreshCoreState()
    {
        bool foundCore = false;
        ElementType coreElement = ElementType.Normal;

        for (int i = 0; i < equippedGems.Count; i++)
        {
            if (equippedGems[i].Effect.Category == GemCategory.Noyau)
            {
                foundCore = true;
                coreElement = equippedGems[i].Effect.Element;
                break;
            }
        }

        tower.hasCore = foundCore;
        tower.ActiveElement = foundCore ? coreElement : ElementType.Normal;

        if (visuals != null)
        {
            if (foundCore) visuals.TurnOn(coreElement);
            else visuals.TurnOff();
        }
    }

    void OnDestroy()
    {
        for (int i = 0; i < equippedGems.Count; i++)
        {
            equippedGems[i].Effect.Unequip(tower);
        }
        equippedGems.Clear();
    }
}