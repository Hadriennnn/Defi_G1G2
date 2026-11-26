using UnityEngine;

/*
 * RÉSUMÉ : Gère l'Or gagné pendant la partie (ennemis tués) et dépensé (déblocage de sockets, futur transfert).
 */
public class GoldManager : MonoBehaviour
{
    public static GoldManager Instance { get; private set; }

    [Header("Paramètres d'Or")]
    [Tooltip("Montant d'Or au début de la partie (pratique de mettre > 0 pour tes tests, puis 0 pour le jeu final).")]
    [SerializeField] private int startingGold = 20;

    public int CurrentGold { get; private set; }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void Init()
    {
        CurrentGold = Mathf.Max(0, startingGold);
        GameEvents.TriggerGoldChanged(CurrentGold);
    }

    public bool HasEnoughGold(int amount)
    {
        return CurrentGold >= amount;
    }

    public bool TrySpendGold(int amount)
    {
        if (amount < 0) return false;

        if (CurrentGold >= amount)
        {
            CurrentGold -= amount;
            GameEvents.TriggerGoldChanged(CurrentGold);
            Debug.Log($"[GoldManager] -{amount} Or dépensé. Restant : {CurrentGold}");
            return true;
        }

        Debug.LogWarning($"[GoldManager] Pas assez d'Or ! Requis : {amount}, Actuel : {CurrentGold}");
        return false;
    }

    public void AddGold(int amount)
    {
        if (amount <= 0) return;

        CurrentGold += amount;
        GameEvents.TriggerGoldChanged(CurrentGold);
    }

    [ContextMenu("DEBUG : +50 Or")]
    public void DebugAddGold()
    {
        AddGold(50);
    }
}