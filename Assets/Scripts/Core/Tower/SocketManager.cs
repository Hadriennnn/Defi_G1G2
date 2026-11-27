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
            if (equippedGems[i].CardData != null && equippedGems[i].CardData.gemCategory == GemCategory.Noyau)
                return true;
            if (equippedGems[i].Effect != null && equippedGems[i].Effect.Category == GemCategory.Noyau)
                return true;
        }
        return false;
    }

    public bool HasGemId(string gemId)
    {
        for (int i = 0; i < equippedGems.Count; i++)
        {
            if (equippedGems[i].Effect != null && equippedGems[i].Effect.GemId == gemId)
                return true;
        }
        return false;
    }

    public bool HasGemCard(GemCardData requiredCard)
    {
        if (requiredCard == null) return false;

        for (int i = 0; i < equippedGems.Count; i++)
        {
            if (equippedGems[i].CardData == requiredCard)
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
            return false;
        }

        return true;
    }

    public bool InsertGem(GemCardData gemCard, IGemEffect gemEffect)
    {
        if (!CanInsertGem(gemCard) || gemEffect == null) return false;

        EquippedGemEntry entry = new EquippedGemEntry(gemCard, gemEffect);
        equippedGems.Add(entry);

        // 1. On applique automatiquement les modificateurs de stats configurés dans l'Inspecteur de la carte
        ApplyCardStatBonuses(entry);

        // 2. On applique la logique spéciale de la gemme (s'il y en a une)
        gemEffect.Equip(tower);

        RefreshCoreState();
        OnSocketsChanged?.Invoke();
        tower.NotifyStateChanged();

        Debug.Log($"[SocketManager] Gemme '{gemCard.nomCarte}' ({gemCard.gemCategory}) insérée dans {gameObject.name}.");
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

        // Sécurité : empêcher la suppression d'une gemme si une autre gemme équipée en dépend (ex: Onde Polaire I vs II)
        if (IsRequiredByAnotherGem(index, out string dependentGemName))
        {
            Debug.LogWarning($"[SocketManager] Impossible de supprimer '{equippedGems[index].CardData.nomCarte}' car '{dependentGemName}' en dépend !");
            return false;
        }

        EquippedGemEntry entry = equippedGems[index];
        entry.Effect?.Unequip(tower);
        RemoveCardStatBonuses(entry);
        equippedGems.RemoveAt(index);

        Debug.Log($"[SocketManager] Gemme '{entry.CardData.nomCarte}' supprimée définitivement de {gameObject.name}.");

        RefreshCoreState();
        OnSocketsChanged?.Invoke();
        tower.NotifyStateChanged();
        return true;
    }

    private bool IsRequiredByAnotherGem(int indexToRemove, out string dependentGemName)
    {
        dependentGemName = null;
        GemCardData targetCard = equippedGems[indexToRemove].CardData;
        if (targetCard == null) return false;

        // S'il existe un autre exemplaire identique de cette gemme sur la tour, la dépendance reste satisfaite
        int duplicateCount = 0;
        for (int i = 0; i < equippedGems.Count; i++)
        {
            if (equippedGems[i].CardData == targetCard) duplicateCount++;
        }
        if (duplicateCount > 1) return false;

        for (int i = 0; i < equippedGems.Count; i++)
        {
            if (i == indexToRemove) continue;
            GemCardData otherCard = equippedGems[i].CardData;
            if (otherCard != null && otherCard.requiredExistingGem == targetCard)
            {
                dependentGemName = otherCard.nomCarte;
                return true;
            }
        }

        return false;
    }

    private void ApplyCardStatBonuses(EquippedGemEntry entry)
    {
        if (entry.CardData == null || entry.CardData.statBonuses == null) return;

        foreach (GemStatBonus bonus in entry.CardData.statBonuses)
        {
            Stat targetStat = GetTowerStat(bonus.stat);
            if (targetStat != null)
            {
                targetStat.AddModifier(new StatModifier(bonus.value, bonus.modType, entry));
            }
        }
    }

    private void RemoveCardStatBonuses(EquippedGemEntry entry)
    {
        if (tower == null) return;

        tower.Damage?.RemoveAllModifiersFromSource(entry);
        tower.FireRate?.RemoveAllModifiersFromSource(entry);
        tower.Range?.RemoveAllModifiersFromSource(entry);
        tower.AoERadius?.RemoveAllModifiersFromSource(entry);
    }

    private Stat GetTowerStat(TowerStatType statType)
    {
        switch (statType)
        {
            case TowerStatType.Damage: return tower.Damage;
            case TowerStatType.FireRate: return tower.FireRate;
            case TowerStatType.Range: return tower.Range;
            case TowerStatType.AoERadius: return tower.AoERadius;
            default: return null;
        }
    }

    private void RefreshCoreState()
    {
        bool foundCore = false;
        ElementType coreElement = ElementType.Normal;

        for (int i = 0; i < equippedGems.Count; i++)
        {
            bool isCore = (equippedGems[i].CardData != null && equippedGems[i].CardData.gemCategory == GemCategory.Noyau)
                       || (equippedGems[i].Effect != null && equippedGems[i].Effect.Category == GemCategory.Noyau);

            if (isCore)
            {
                foundCore = true;
                // Priorité à l'élément défini sur la carte dans l'Inspecteur (avec repli sur l'effet pour les anciennes cartes)
                ElementType cardEl = equippedGems[i].CardData != null ? equippedGems[i].CardData.gemElement : ElementType.Normal;
                ElementType effectEl = equippedGems[i].Effect != null ? equippedGems[i].Effect.Element : ElementType.Normal;
                coreElement = (cardEl != ElementType.Normal) ? cardEl : effectEl;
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
            equippedGems[i].Effect?.Unequip(tower);
            RemoveCardStatBonuses(equippedGems[i]);
        }
        equippedGems.Clear();
    }
}