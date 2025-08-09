using UnityEngine;
using UnityEngine.AI;

namespace Platformer
{
    public enum EnemyState { Idle, Patrol, Chase, Attack, Dead }

    public class EnemyAI : MonoBehaviour
    {
        [Header("References")]
        public Transform player;
        public Transform[] patrolPoints;

        [Header("Ranges")]
        public float detectionRange = 12f;
        public float attackRange = 2f;

        [Header("Combat")]
        public float damageAmount = 10f;
        public float attackCooldown = 1.5f;

        private NavMeshAgent agent;
        private HPscript health;
        private EnemyState currentState = EnemyState.Patrol;
        private int patrolIndex = 0;
        private float attackTimer = 0f;

        public Animator anim;

        void Start()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<HPscript>();

            anim = GetComponent<Animator>();

            if (player == null)
            {
                var p = GameObject.FindWithTag("Player");
                if (p != null) player = p.transform;
            }

            if (patrolPoints == null || patrolPoints.Length == 0)
                currentState = EnemyState.Idle;
            else
                currentState = EnemyState.Patrol;
            
        }

        void Update()
        {
            if (health.currentHealth <= 0)
            {
                if (currentState != EnemyState.Dead)
                    OnDeath();
                return;
            }

            float distanceToPlayer = player ? Vector3.Distance(transform.position, player.position) : Mathf.Infinity;

            anim.SetFloat("Speed", agent.velocity.magnitude);

            //State Machine
            switch (currentState)
            {
                case EnemyState.Idle:
                    agent.isStopped = true;
                    // Transition to chase
                    if (distanceToPlayer <= detectionRange) currentState = EnemyState.Chase;
                    break;

                case EnemyState.Patrol:
                    agent.isStopped = false;
                    if (patrolPoints.Length > 0)
                    {
                        if (!agent.pathPending && agent.remainingDistance < 0.5f)
                        {
                            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                            agent.SetDestination(patrolPoints[patrolIndex].position);
                        }
                    }
                    if (distanceToPlayer <= detectionRange) currentState = EnemyState.Chase;
                    break;

                case EnemyState.Chase:
                    agent.isStopped = false;
                    if (player) agent.SetDestination(player.position);

                    if (distanceToPlayer <= attackRange) currentState = EnemyState.Attack;
                    else if (distanceToPlayer > detectionRange * 1.2f)
                        currentState = (patrolPoints.Length > 0) ? EnemyState.Patrol : EnemyState.Idle;
                    break;

                case EnemyState.Attack:
                    agent.isStopped = true;

                    attackTimer -= Time.deltaTime;
                    if (attackTimer <= 0f)
                    {
                        anim.SetTrigger("Attack");
                        if (player && Vector3.Distance(transform.position, player.position) <= attackRange)
                        {
                            var ph = player.GetComponent<HPscript>();
                            if (ph != null) ph.TakeDamage(Mathf.RoundToInt(damageAmount));
                        }
                        attackTimer = attackCooldown;
                    }

                    if (player && Vector3.Distance(transform.position, player.position) > attackRange)
                    {
                        agent.isStopped = false;
                        currentState = EnemyState.Chase;
                    }
                    break;

                case EnemyState.Dead:
                    agent.isStopped = true;
                    break;
            }
        }

        public void OnDeath()
        {
            currentState = EnemyState.Dead;
            agent.isStopped = true;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
