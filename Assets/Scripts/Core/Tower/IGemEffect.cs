using UnityEngine;

public interface IGemEffect
{
    string GemId { get; }
    
    GemCategory Category { get; }
    ElementType Element { get; }

    void Equip(BasicTower tower);
    void Unequip(BasicTower tower);
}

// Interface optionnelle pour les futures gemmes passives à chrono ou à aura (Onde Polaire, Condensateur Lourd...)
public interface IUpdatableGemEffect
{
    void OnUpdate(BasicTower tower, float deltaTime);
}