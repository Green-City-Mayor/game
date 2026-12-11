using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class NPCController : MonoBehaviour
{
    [SerializeField] private List<Avatar> avatars;
    [SerializeField] private Transform npcCollection;
    private Animator animator;
    private NavMeshAgent agent;

    private int animIDSpeed = Animator.StringToHash("Speed");
    private int animIDDoAction = Animator.StringToHash("DoAction");

    private void OnEnable()
    {
        if (agent!=null)
        {
            agent.enabled = true;
        }
    }
    private void OnDisable()
    {
        if (agent != null)
        {
            agent.enabled = false;
        }
    }

    private void Start()
    {
        animator = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();
        agent.speed = Random.Range(1f, 2f);

        // PeopleWalker shows a baked Quaternius outfit; leave the old cartoon rigs and Animator alone
        // (the Animator would overwrite the legacy Animation bones and collapse the mesh).
        if (GetComponent<PeopleWalker>() != null)
        {
            if (animator != null) animator.enabled = false;
        }
        else if (avatars.Count > 0 && npcCollection != null)
        {
            int index = Random.Range(0, avatars.Count);
            animator.avatar = avatars[index];
            npcCollection.GetChild(index).gameObject.SetActive(true);
        }
        StartCoroutine(NPCLoop());
    }
    IEnumerator NPCLoop()
    {
        while (true)
        {
            // If the agent has reached the destination or is stuck, move to another random point
            if (agent.velocity.magnitude < 0.01f)
            {
                if (animator != null && animator.enabled) animator.SetFloat(animIDSpeed, 0f);
                yield return new WaitForSeconds(Random.Range(0f, 5f));
                MoveToRandomPoint();
            }
            yield return new WaitForSeconds(0.1f);
        }
    }    
    void MoveToRandomPoint()
    {
        // Generate a random point on the NavMesh

        bool hasPath = false;
        Vector3 randomPoint = new Vector3();
        while (!hasPath)
        {
            bool valid = RandomNavMeshPoint(out randomPoint);
            if (!valid) { return; }
            NavMeshPath path = new NavMeshPath();
            hasPath = agent.CalculatePath(randomPoint, path);
        }
        if (animator != null && animator.enabled) animator.SetFloat(animIDSpeed, 1f);
        agent.SetDestination(randomPoint);
    }
    bool RandomNavMeshPoint(out Vector3 result)
    {
        for (int i = 0; i < 30; i++)
        {
            Vector3 randomPoint = transform.position + Random.insideUnitSphere * Random.Range(5f, 20f);
            NavMeshHit hit;
            if (NavMesh.SamplePosition(randomPoint, out hit, 1.0f, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }
        }
        result = Vector3.zero;
        return false;
    }
    public void SetSpeed(float speed)
    {
        agent.speed = speed;
    }
}
