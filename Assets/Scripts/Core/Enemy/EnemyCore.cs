using System;
using UnityEngine;

[RequireComponent(typeof(EnemyStatusManager))]
public class EnemyCore : MonoBehaviour, IStatusReceiver
{
    [Header("Données")]
    public EnemyData data; 

    public Stat MaxHealth { get; private set; }
    public Stat Armor { get; private set; }
    public Stat Speed { get; private set; }

    public float CurrentHealth => currentHealth;

    private float currentHealth;
    private bool isDead = false;
    private EnemyStatusManager statusManager;

    private bool hasSpawnedEventFired = false;
    private bool hasRemovedEventFired = false;
    private bool isApplicationQuitting = false;
    
    public event Action OnDeath;
    public event Action<float, float> OnHealthChanged; 

    void Awake()
    {
        if (data == null)
        {
            Debug.LogError($"[EnemyCore] Aucune EnemyData assignée sur {gameObject.name} !");
            return;
        }

        MaxHealth = new Stat(data.baseHealth);
        Armor = new Stat(data.baseArmor);
        Speed = new Stat(data.baseSpeed);
        
        currentHealth = MaxHealth.Value;
        statusManager = GetComponent<EnemyStatusManager>();
    }

    void Start()
    {
        hasSpawnedEventFired = true;
        GameEvents.TriggerEnemySpawned(this); // On s'envoie nous-même !
    }

    void OnApplicationQuit()
    {
        isApplicationQuitting = true;
    }

    void OnDestroy()
    {
        // On ne prévient les managers que si l'ennemi avait bien spawné
        // et qu'on n'est pas en train de quitter l'application ou de décharger la scène.
        if (hasSpawnedEventFired && !hasRemovedEventFired && !isApplicationQuitting && gameObject.scene.isLoaded)
        {
            NotifyRemoved();
        }
    }

    private void NotifyRemoved()
    {
        if (hasRemovedEventFired) return;
        hasRemovedEventFired = true;
        GameEvents.TriggerEnemyRemoved(this);
    }

    public void ReceivePayload(HitPayload payload)
    {
        if (isDead) return;

        float finalDamage = Mathf.Max(1f, payload.rawDamage - Armor.Value);
        currentHealth -= finalDamage;
        
        // Visuel dégât
        Vector3 popupPos = transform.position + new Vector3(0, 0.2f, 0); // Légèrement au-dessus de la tête
        GameEvents.TriggerDamagePopup(popupPos, finalDamage, payload.element, payload.isCritical);

        OnHealthChanged?.Invoke(currentHealth, MaxHealth.Value);

        if (payload.effectsToApply != null && statusManager != null)
        {
            foreach (StatusEffect effect in payload.effectsToApply)
            {
                if (effect == null) continue;

                // On clone l'effet pour éviter que plusieurs ennemis touchés par une AoE partagent la même instance
                StatusEffect uniqueEffect = effect.Clone();
                uniqueEffect.Init(gameObject, payload.instigator, effect.Duration);
                statusManager.ApplyStatus(uniqueEffect);
            }
        }

        if (currentHealth <= 0) 
        {
            isDead = true;
            Die(payload); 
        }
    }

    private void Die(HitPayload fatalPayload)
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        OnDeath?.Invoke();

        // Récompense en Or uniquement si l'ennemi est tué au combat
        if (GoldManager.Instance != null && data != null && data.goldReward > 0)
        {
            GoldManager.Instance.AddGold(data.goldReward);
        }

        if (fatalPayload.instigator != null)
        {
            BasicTower tower = fatalPayload.instigator.GetComponent<BasicTower>();
            if (tower != null) 
            {
                tower.NotifyKill(this.gameObject);
            }
        }

        NotifyRemoved();
        Destroy(gameObject); 
    }

    public void ReachGoal()
    {
        if (isDead) return;
        isDead = true;
        
        int damageToDeal = (data != null) ? data.coreDamage : 1;
        GameEvents.TriggerBaseDamaged(damageToDeal);

        NotifyRemoved();
        Destroy(gameObject);
    }
}