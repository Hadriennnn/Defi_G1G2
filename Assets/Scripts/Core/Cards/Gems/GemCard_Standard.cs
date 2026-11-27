using UnityEngine;

/*
 * RÉSUMÉ : Effet générique léger utilisé par toutes les gemmes pilotées 100 % par l'Inspecteur
 * (Noyaux simples, gemmes de Dégâts, Cadence, Portée, AoE, Hybrides...).
 * Les modificateurs de stats sont gérés automatiquement par SocketManager via GemCardData.statBonuses.
 */
public class GemEffect_Standard : IGemEffect
{
    public string GemId { get; }
    public GemCategory Category { get; }
    public ElementType Element { get; }

    public GemEffect_Standard(GemCardData data)
    {
        GemId = !string.IsNullOrEmpty(data.idCarte) ? data.idCarte : data.name;
        Category = data.gemCategory;
        Element = data.gemElement;
    }

    public void Equip(BasicTower tower)
    {
        // Les stats sont déjà appliquées automatiquement par SocketManager !
    }

    public void Unequip(BasicTower tower)
    {
        // Les stats sont déjà retirées automatiquement par SocketManager !
    }
}

[CreateAssetMenu(fileName = "New_Gem_Standard", menuName = "TowerDefense/Cards/Gems/Gemme Standard (Stats ou Noyau)")]
public class GemCard_Standard : GemCardData
{
    public override IGemEffect CreateGemEffect()
    {
        return new GemEffect_Standard(this);
    }
}