using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public enum GemCategory 
{ 
    Noyau,          // Requis pour qu'une tour puisse tirer 
    Amplificateur   // Optionnel, booste les stats 
}

public enum TowerStatType
{
    Damage,
    FireRate,
    Range,
    AoERadius
}

[Flags]
public enum TowerAttackTypeMask
{
    Monocible = 1 << 0,
    AoE       = 1 << 1,
    Perforant = 1 << 2
}

[System.Serializable]
public struct GemStatBonus
{
    public TowerStatType stat;
    public StatModType modType;
    [Tooltip("Ex: 0.3 pour +30% (PercentMult), -0.2 pour -20%, ou 2 pour +2 (Flat)")]
    public float value;
}

[System.Serializable]
public struct GemEffectBadge
{
    [Tooltip("Nom court du tag / effet spécial (ex: Brûlure, Perce-Armure, Anti-Froid)")]
    public string tagName;
    [Tooltip("Icône affichée dans les pastilles au-dessus de l'onglet d'inspection")]
    public Sprite icon;
}

public abstract class GemCardData : CardData
{
    [Header("Données de Gemme")]
    public GemCategory gemCategory = GemCategory.Noyau;
    public ElementType gemElement = ElementType.Normal;

    [Header("Bonus / Malus de Stats (Auto-appliqués par la tour)")]
    [Tooltip("Modificateurs appliqués automatiquement quand la gemme est insérée, et retirés quand elle est supprimée.")]
    public List<GemStatBonus> statBonuses = new List<GemStatBonus>();

    [Header("Restrictions de Pose (Optionnel)")]
    [Tooltip("Types de tours autorisés à recevoir cette gemme. Par défaut : Everything (toutes les tours).")]
    public TowerAttackTypeMask allowedAttackTypes = (TowerAttackTypeMask)(-1);

    [Tooltip("Si renseigné, cette autre gemme doit déjà être équipée sur la tour (ex: Onde Polaire I pour Onde Polaire II).")]
    public GemCardData requiredExistingGem;

    [Header("Tags d'Effets Spéciaux (Inspecteur de Tour)")]
    [Tooltip("Pastilles d'effets spéciaux qui apparaîtront au-dessus de l'onglet quand cette gemme est équipée.")]
    public List<GemEffectBadge> specialEffectBadges = new List<GemEffectBadge>();

    public abstract IGemEffect CreateGemEffect(); 

    // Vérifie les restrictions de l'Inspecteur (et reste extensible par les futures gemmes spéciales)
    public virtual bool CanEquipOn(BasicTower tower, SocketManager sockets)
    {
        if (!IsAttackTypeAllowed(tower.attackType))
        {
            Debug.LogWarning($"[GemCardData] '{nomCarte}' ne peut pas être équipée sur une tour '{tower.attackType}' (Autorisé : {allowedAttackTypes}) !");
            return false;
        }

        if (requiredExistingGem != null && !sockets.HasGemCard(requiredExistingGem))
        {
            Debug.LogWarning($"[GemCardData] '{nomCarte}' nécessite que la gemme '{requiredExistingGem.nomCarte}' soit déjà équipée !");
            return false;
        }

        return true;
    }

    private bool IsAttackTypeAllowed(TowerAttackType attackType)
    {
        TowerAttackTypeMask towerMask = ConvertToMask(attackType);
        return (allowedAttackTypes & towerMask) != 0;
    }

    private TowerAttackTypeMask ConvertToMask(TowerAttackType attackType)
    {
        switch (attackType)
        {
            case TowerAttackType.Monocible: return TowerAttackTypeMask.Monocible;
            case TowerAttackType.AoE: return TowerAttackTypeMask.AoE;
            case TowerAttackType.Perforant: return TowerAttackTypeMask.Perforant;
            default: return 0;
        }
    }

    public override Task<bool> TryPlayCardAsync(Vector2Int targetCoords, PlacementManager context)
    {
        if (!context.TryGetTowerAt(targetCoords, out GameObject targetTower))
        {
            Debug.LogWarning("Il n'y a pas de tour sur cette case pour insérer une gemme");
            return Task.FromResult(false);
        }

        SocketManager sockets = targetTower.GetComponent<SocketManager>();

        if (sockets == null || !sockets.CanInsertGem(this))
        {
            return Task.FromResult(false);
        }

        if (!EnergyManager.Instance.TrySpendEnergy(cost)) return Task.FromResult(false);
        
        IGemEffect gemLogic = CreateGemEffect();
        sockets.InsertGem(this, gemLogic);

        return Task.FromResult(true);
    }
}