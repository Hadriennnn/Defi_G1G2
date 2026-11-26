using UnityEngine;
using UnityEngine.Rendering;

/*
 * RÉSUMÉ : Dessine un cercle 3D au sol autour de la tour actuellement sélectionnée
 * pour visualiser exactement sa portée (Range.Value) en temps réel.
 */
[RequireComponent(typeof(LineRenderer))]
public class TowerRangeVisualizer : MonoBehaviour
{
    [Header("Apparence du Cercle")]
    [Tooltip("Nombre de segments du cercle (plus élevé = plus lisse)")]
    [SerializeField] private int segments = 64;
    [SerializeField] private float lineWidth = 0.08f;
    [Tooltip("Légère hauteur au-dessus du sol pour éviter le clignotement (Z-fighting)")]
    [SerializeField] private float heightOffset = 0.08f;
    [SerializeField] private Color rangeColor = new Color(1f, 0.2f, 0.2f, 0.85f);

    private LineRenderer lineRenderer;
    private BasicTower currentTower;
    private SocketManager currentSockets;

    void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        ConfigureLineRenderer();
        HideRange();
    }

    void OnEnable()
    {
        GameEvents.OnTowerSelected += ShowRange;
        GameEvents.OnTowerDeselected += HideRange;
        GameEvents.OnGameStateChanged += HandleGameStateChanged;
    }

    void OnDisable()
    {
        GameEvents.OnTowerSelected -= ShowRange;
        GameEvents.OnTowerDeselected -= HideRange;
        GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        UnsubscribeFromCurrentTower();
    }

    void Update()
    {
        // Si la tour inspectée est détruite en cours de route (ex: carte Recyclage), on nettoie tout
        if (currentTower != null && (!currentTower.gameObject.activeInHierarchy))
        {
            HideRange();
            GameEvents.TriggerTowerDeselected();
        }
    }

    private void ConfigureLineRenderer()
    {
        lineRenderer.useWorldSpace = true;
        lineRenderer.loop = true;
        lineRenderer.positionCount = segments;
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.startColor = rangeColor;
        lineRenderer.endColor = rangeColor;
        lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;

        // Si aucun matériau n'est assigné dans l'Inspecteur, on utilise Sprites/Default (compatible URP et Built-in)
        if (lineRenderer.sharedMaterial == null)
        {
            Shader defaultShader = Shader.Find("Sprites/Default");
            if (defaultShader != null)
            {
                lineRenderer.material = new Material(defaultShader);
            }
        }
    }

    private void HandleGameStateChanged(GameState state)
    {
        if (state == GameState.GameOver)
        {
            HideRange();
        }
    }

    private void ShowRange(BasicTower tower)
    {
        UnsubscribeFromCurrentTower();

        if (tower == null)
        {
            HideRange();
            return;
        }

        currentTower = tower;
        currentSockets = tower.GetComponent<SocketManager>();

        if (currentSockets != null)
        {
            currentSockets.OnSocketsChanged += RefreshCircle;
        }

        RefreshCircle();
        lineRenderer.enabled = true;
    }

    private void HideRange()
    {
        UnsubscribeFromCurrentTower();
        currentTower = null;

        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
        }
    }

    private void UnsubscribeFromCurrentTower()
    {
        if (currentSockets != null)
        {
            currentSockets.OnSocketsChanged -= RefreshCircle;
            currentSockets = null;
        }
    }

    private void RefreshCircle()
    {
        if (currentTower == null || lineRenderer == null) return;

        float radius = currentTower.Range != null ? currentTower.Range.Value : 1f;
        Vector3 center = currentTower.transform.position;
        float yPos = center.y + heightOffset;

        lineRenderer.positionCount = segments;
        float angleStep = 360f / segments;

        for (int i = 0; i < segments; i++)
        {
            float rad = Mathf.Deg2Rad * (i * angleStep);
            float x = center.x + Mathf.Cos(rad) * radius;
            float z = center.z + Mathf.Sin(rad) * radius;
            lineRenderer.SetPosition(i, new Vector3(x, yPos, z));
        }
    }
}