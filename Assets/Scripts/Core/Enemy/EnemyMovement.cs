using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EnemyCore))]
public class EnemyMovement : MonoBehaviour
{
    public float maxOffset = 0.3f; 
    
    private EnemyCore core;
    private List<Vector3> waypoints = new List<Vector3>();
    private float[] remainingDistancesFromWaypoint;
    private int currentWaypointIndex = 0;
    private Vector3 personalOffset;

    void Awake()
    {
        core = GetComponent<EnemyCore>();

        float randomX = Random.Range(-maxOffset, maxOffset);
        float randomZ = Random.Range(-maxOffset, maxOffset);
        personalOffset = new Vector3(randomX, 0f, randomZ); 
    }

    public void AssignerChemin(List<Vector3> chemin)
    {
        waypoints = chemin;
        currentWaypointIndex = 0;

        if (waypoints != null && waypoints.Count > 0)
        {
            transform.position = waypoints[0] + personalOffset; 

            // Pré-calcul de la distance restante depuis chaque point (permet un ciblage "Premier" instantané)
            remainingDistancesFromWaypoint = new float[waypoints.Count];
            remainingDistancesFromWaypoint[waypoints.Count - 1] = 0f;

            for (int i = waypoints.Count - 2; i >= 0; i--)
            {
                remainingDistancesFromWaypoint[i] = remainingDistancesFromWaypoint[i + 1] + Vector3.Distance(waypoints[i], waypoints[i + 1]);
            }
        }
    }

    public float GetRemainingDistanceToGoal()
    {
        if (waypoints == null || waypoints.Count == 0 || currentWaypointIndex >= waypoints.Count)
            return 0f;

        Vector3 nextTarget = waypoints[currentWaypointIndex] + personalOffset;
        nextTarget.y = transform.position.y;

        float distToNext = Vector3.Distance(transform.position, nextTarget);
        float restOfPath = (remainingDistancesFromWaypoint != null && currentWaypointIndex < remainingDistancesFromWaypoint.Length)
            ? remainingDistancesFromWaypoint[currentWaypointIndex]
            : 0f;

        return distToNext + restOfPath;
    }

    void Update()
    {
        if (waypoints == null || waypoints.Count == 0 || currentWaypointIndex >= waypoints.Count)
            return;

        Vector3 targetPosition = waypoints[currentWaypointIndex] + personalOffset;
        targetPosition.y = transform.position.y;
        
        Vector3 direction = targetPosition - transform.position;
        
        if (direction != Vector3.zero)
        {
            Quaternion toRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, toRotation, 10f * Time.deltaTime); 
        }
        
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, core.Speed.Value * Time.deltaTime);
        
        Vector2 currentPos2D = new Vector2(transform.position.x, transform.position.z);
        Vector2 targetPos2D = new Vector2(targetPosition.x, targetPosition.z);

        if (Vector2.Distance(currentPos2D, targetPos2D) < 0.1f)
        {
            currentWaypointIndex++;
            if (currentWaypointIndex >= waypoints.Count)
            {
                core.ReachGoal();
            }
        }
    }
}