using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Monster AI: Patrol (random visible waypoints) -> Chase (line of sight) -> Attack (distance check).
/// Uses line-of-sight raycasts instead of NavMesh so it works in any project without baking.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class MonsterAI : MonoBehaviour
{
    public Transform player;
    public Transform waypointRoot;
    public Animator animator;
    public AudioSource audioSource;
    public AudioClip growlClip;

    public float patrolSpeed = 1.8f;
    public float chaseSpeed = 3.8f;
    public float detectRange = 14f;
    public float attackRange = 1.8f;
    public float damagePerHit = 20f;
    public float attackCooldown = 1.2f;
    public float turnSpeed = 8f;
    public float memoryTime = 2.5f;

    CharacterController cc;
    readonly List<Transform> waypoints = new List<Transform>();
    Transform currentWp;
    Vector3 lastKnown, lastPos;
    float memoryTimer, nextAttack, nextGrowl, stuckTimer;
    bool moving;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        if (player == null) player = GameObject.FindGameObjectWithTag("Player").transform;
        if (waypointRoot != null)
            foreach (Transform t in waypointRoot) waypoints.Add(t);
        lastPos = transform.position;
        PickWaypoint();
    }

    void Update()
    {
        moving = false;
        if (GameManager.Instance.IsGameOver || Time.timeScale == 0f)
        {
            if (animator != null) animator.SetBool("Walking", false);
            return;
        }

        Vector3 eye = transform.position + Vector3.up * 1.6f;
        Vector3 playerPoint = player.position + Vector3.up * 1.0f;
        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        float dist = flat.magnitude;

        bool sees = dist <= detectRange && CanSee(eye, playerPoint);

        if (sees)
        {
            lastKnown = player.position;
            memoryTimer = memoryTime;
            if (Time.time >= nextGrowl) { PlayGrowl(); nextGrowl = Time.time + 6f; }
        }

        if (sees && dist <= attackRange)
        {
            // ATTACK
            FaceTowards(player.position);
            if (Time.time >= nextAttack)
            {
                nextAttack = Time.time + attackCooldown;
                GameManager.Instance.DamagePlayer(damagePerHit);
            }
        }
        else if (sees)
        {
            // CHASE
            MoveToward(player.position, chaseSpeed);
        }
        else if (memoryTimer > 0f)
        {
            // go to last known position
            memoryTimer -= Time.deltaTime;
            Vector3 toLast = lastKnown - transform.position;
            toLast.y = 0f;
            if (toLast.magnitude > 1f && PathClear(eye, lastKnown + Vector3.up * 1.6f))
                MoveToward(lastKnown, chaseSpeed);
            else
                memoryTimer = 0f;
        }
        else
        {
            Patrol();
        }

        if (animator != null) animator.SetBool("Walking", moving);
    }

    void Patrol()
    {
        if (currentWp == null) { PickWaypoint(); return; }
        Vector3 d = currentWp.position - transform.position;
        d.y = 0f;
        if (d.magnitude < 1f) { PickWaypoint(); return; }

        MoveToward(currentWp.position, patrolSpeed);

        // stuck detection
        stuckTimer += Time.deltaTime;
        if (stuckTimer > 1.5f)
        {
            if ((transform.position - lastPos).magnitude < 0.2f) PickWaypoint();
            lastPos = transform.position;
            stuckTimer = 0f;
        }
    }

    void PickWaypoint()
    {
        if (waypoints.Count == 0) return;
        Vector3 from = transform.position + Vector3.up * 1f;
        List<Transform> candidates = new List<Transform>();
        foreach (Transform w in waypoints)
        {
            if (w == currentWp) continue;
            if ((w.position - transform.position).magnitude < 2f) continue;
            if (PathClear(from, w.position + Vector3.up * 1f)) candidates.Add(w);
        }
        if (candidates.Count > 0)
        {
            currentWp = candidates[Random.Range(0, candidates.Count)];
        }
        else
        {
            float best = float.MaxValue;
            foreach (Transform w in waypoints)
            {
                float dd = (w.position - transform.position).sqrMagnitude;
                if (w != currentWp && dd < best) { best = dd; currentWp = w; }
            }
        }
    }

    void MoveToward(Vector3 target, float speed)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
        cc.SimpleMove(transform.forward * speed);
        moving = true;
    }

    void FaceTowards(Vector3 target)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
    }

    bool CanSee(Vector3 from, Vector3 to)
    {
        if (Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            return hit.transform.root == player.root;
        return true;
    }

    bool PathClear(Vector3 from, Vector3 to)
    {
        return !Physics.Linecast(from, to, ~0, QueryTriggerInteraction.Ignore);
    }

    void PlayGrowl()
    {
        if (audioSource != null && growlClip != null) audioSource.PlayOneShot(growlClip);
    }
}
