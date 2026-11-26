using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public enum GemCategory 
{ 
    Noyau,          // Requis pour qu'une tour puisse tirer 
    Amplificateur   // Optionnel, booste les stats 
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

    [Header("Tags d'Effets Spéciaux (Inspecteur de Tour)")]
    [Tooltip("Pastilles d'effets spéciaux qui apparaîtront au-dessus de l'onglet quand cette gemme est équipée.")]
    public List<GemEffectBadge> specialEffectBadges = new List<GemEffectBadge>();

    public abstract IGemEffect CreateGemEffect(); 

    // Méthode extensible : permet aux futures gemmes d'imposer leurs propres règles (ex: AoE uniquement, Onde Polaire I requise...)
    public virtual bool CanEquipOn(BasicTower tower, SocketManager sockets)
    {
        return true;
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