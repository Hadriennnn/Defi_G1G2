using System;
using UnityEngine;

public enum TowerAttackType
{
    Monocible,
    AoE,
    Perforant
}

public enum TargetingMode
{
    PlusProche,
    Premier,
    PlusDePV,
    MoinsDePV
}

public class BasicTower : MonoBehaviour
{
    [Header("Identité de la Tour (UI)")]
    public string towerName = "Tour de Base";
    [TextArea] public string towerDescription = "Châssis de tour standard.";
    public TowerAttackType attackType = TowerAttackType.Monocible;

    [Header("Paramètres de Tir de Base")]
    [SerializeField] private float baseRange = 5f;
    [SerializeField] private float baseFireRate = 1f; 
    [SerializeField] private float initialDamage = 25f;
    [SerializeField] private float baseAoERadius = 0f; 

    public Stat Range;
    public Stat FireRate;
    public Stat Damage;
    public Stat AoERadius; 

    public Vector3 centerOffset = new Vector3(0f, 1f, 0f);

    [Header("Balistique & VFX")]
    public GameObject projectilePrefab;
    public Transform firePoint;
    
    [Tooltip("Si décoché, le tir vise un point fixe au sol (esquivable).")]
    public bool isHoming = true;
    [Tooltip("Hauteur de la courbe en cloche. 0 = Tir droit.")]
    public float arcHeight = 0f;
    [Tooltip("Le visuel qui apparait à l'impact (si AoE > 0)")]
    public GameObject explosionPrefab;

    [Header("Optimisation")]
    public LayerMask enemyLayer; 
    [SerializeField] private int maxEnemiesEvaluated = 20;

    [Header("État Runtime")]
    public bool hasCore = false;
    public bool isStunned = false;
    public ElementType ActiveElement { get; set; } = ElementType.Normal;
    public TargetingMode CurrentTargetingMode { get; private set; } = TargetingMode.PlusProche;

    private float fireCountdown = 0f;
    private Transform currentTarget;
    public Collider[] enemyHitBuffer;

    public delegate void HitPayloadModifier(ref HitPayload payload);
    public event HitPayloadModifier OnBeforeShoot; 
    
    public delegate void OnHitHandler(ref HitPayload payload, GameObject victim);
    public event OnHitHandler OnHit;
    
    public event Action OnShoot; 
    public event Action<GameObject> OnTargetKilled;
    public event Action OnTowerStateChanged;

    public delegate Transform TargetingStrategy(Vector3 trueCenter, float range, Collider[] buffer, LayerMask layer);
    public TargetingStrategy targetingLogic;

    void Awake()
    {
        Range = new Stat(baseRange);
        FireRate = new Stat(baseFireRate);
        Damage = new Stat(initialDamage);
        AoERadius = new Stat(baseAoERadius); 
        
        enemyHitBuffer = new Collider[maxEnemiesEvaluated];
        SetTargetingMode(TargetingMode.PlusProche);
    }

    void Update()
    {
        if (!hasCore || isStunned) return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.ActionPhase) return;

        fireCountdown -= Time.deltaTime;
        
        Vector3 trueCenter = transform.position + centerOffset;
        currentTarget = targetingLogic?.Invoke(trueCenter, Range.Value, enemyHitBuffer, enemyLayer);

        if (currentTarget != null && fireCountdown <= 0f)
        {
            Shoot();
            fireCountdown = 1f / Mathf.Max(0.05f, FireRate.Value); 
        }
    }

    // --- GESTION DES MODES DE CIBLAGE ---

    public void CycleTargetingMode()
    {
        // Tout est verrouillé en dehors de la phase de préparation
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.PreparationPhase)
            return;

        int nextIndex = ((int)CurrentTargetingMode + 1) % Enum.GetValues(typeof(TargetingMode)).Length;
        SetTargetingMode((TargetingMode)nextIndex);
    }

    public void SetTargetingMode(TargetingMode mode)
    {
        CurrentTargetingMode = mode;

        switch (mode)
        {
            case TargetingMode.PlusProche:
                targetingLogic = TargetNearest;
                break;
            case TargetingMode.Premier:
                targetingLogic = TargetFirst;
                break;
            case TargetingMode.PlusDePV:
                targetingLogic = TargetHighestHealth;
                break;
            case TargetingMode.MoinsDePV:
                targetingLogic = TargetLowestHealth;
                break;
        }

        NotifyStateChanged();
    }

    public string GetTargetingModeLabel()
    {
        switch (CurrentTargetingMode)
        {
            case TargetingMode.PlusProche: return "Plus proche";
            case TargetingMode.Premier: return "Premier";
            case TargetingMode.PlusDePV: return "Plus de PV";
            case TargetingMode.MoinsDePV: return "Moins de PV";
            default: return "Plus proche";
        }
    }

    public string GetStatusText()
    {
        if (isStunned) return "Étourdie";
        if (!hasCore) return "Inactive : Noyau requis";
        return "Active";
    }

    public void NotifyStateChanged()
    {
        OnTowerStateChanged?.Invoke();
    }

    private Transform TargetNearest(Vector3 trueCenter, float range, Collider[] buffer, LayerMask layer)
    {
        int hits = Physics.OverlapSphereNonAlloc(trueCenter, range, buffer, layer);
        float shortestDistance = Mathf.Infinity;
        Transform nearestEnemy = null;

        for (int i = 0; i < hits; i++)
        {
            float distanceToEnemy = Vector3.Distance(trueCenter, buffer[i].transform.position);
            if (distanceToEnemy < shortestDistance)
            {
                shortestDistance = distanceToEnemy;
                nearestEnemy = buffer[i].transform;
            }
        }
        return nearestEnemy;
    }

    private Transform TargetFirst(Vector3 trueCenter, float range, Collider[] buffer, LayerMask layer)
    {
        int hits = Physics.OverlapSphereNonAlloc(trueCenter, range, buffer, layer);
        float minRemainingDist = Mathf.Infinity;
        Transform firstEnemy = null;

        for (int i = 0; i < hits; i++)
        {
            EnemyMovement movement = buffer[i].GetComponentInParent<EnemyMovement>();
            float remainingDist = (movement != null)
                ? movement.GetRemainingDistanceToGoal()
                : Vector3.Distance(trueCenter, buffer[i].transform.position);

            if (remainingDist < minRemainingDist)
            {
                minRemainingDist = remainingDist;
                firstEnemy = buffer[i].transform;
            }
        }
        return firstEnemy;
    }

    private Transform TargetHighestHealth(Vector3 trueCenter, float range, Collider[] buffer, LayerMask layer)
    {
        int hits = Physics.OverlapSphereNonAlloc(trueCenter, range, buffer, layer);
        float highestHP = -1f;
        Transform strongestEnemy = null;

        for (int i = 0; i < hits; i++)
        {
            EnemyCore enemy = buffer[i].GetComponentInParent<EnemyCore>();
            float hp = (enemy != null) ? enemy.CurrentHealth : 0f;

            if (hp > highestHP)
            {
                highestHP = hp;
                strongestEnemy = buffer[i].transform;
            }
        }
        return strongestEnemy;
    }

    private Transform TargetLowestHealth(Vector3 trueCenter, float range, Collider[] buffer, LayerMask layer)
    {
        int hits = Physics.OverlapSphereNonAlloc(trueCenter, range, buffer, layer);
        float lowestHP = Mathf.Infinity;
        Transform weakestEnemy = null;

        for (int i = 0; i < hits; i++)
        {
            EnemyCore enemy = buffer[i].GetComponentInParent<EnemyCore>();
            float hp = (enemy != null) ? enemy.CurrentHealth : Mathf.Infinity;

            if (hp < lowestHP)
            {
                lowestHP = hp;
                weakestEnemy = buffer[i].transform;
            }
        }
        return weakestEnemy;
    }

    // --- TIR & NOTIFICATIONS ---

    void Shoot()
    {
        HitPayload payload = new HitPayload 
        { 
            rawDamage = Damage.Value,
            element = ActiveElement,
            instigator = this.gameObject,
            effectsToApply = null,
            isCritical = false,
            aoeRadius = AoERadius.Value 
        };
        
        OnBeforeShoot?.Invoke(ref payload);
        
        GameObject projGO = PoolManager.Instance.Spawn(projectilePrefab, firePoint.position, firePoint.rotation);
        Projectile projectile = projGO.GetComponent<Projectile>();
        
        // La tour passe toute la configuration visuelle et physique au projectile
        if (projectile != null) 
        {
            projectile.Fire(currentTarget, payload, isHoming, arcHeight, explosionPrefab);
        }

        OnShoot?.Invoke();
    }

    public void NotifyHit(ref HitPayload finalPayload, GameObject victim)
    {
        OnHit?.Invoke(ref finalPayload, victim);
    }

    public void NotifyKill(GameObject victim)
    {
        OnTargetKilled?.Invoke(victim);
    }

    public Transform GetCurrentTarget()
    {
        if (!hasCore || isStunned) return null;
        return currentTarget;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector3 trueCenter = transform.position + centerOffset;
        Gizmos.DrawWireSphere(trueCenter, Range != null ? Range.baseValue : baseRange);
    }
}