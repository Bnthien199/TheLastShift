using UnityEngine;
using UnityEngine.AI;

namespace TheLastShift.Navigation
{
    [DisallowMultipleComponent, RequireComponent(typeof(NavMeshAgent)), DefaultExecutionOrder(-10)]
    public sealed class SceneNavMeshAgentStartup : MonoBehaviour
    {
        // Scene surfaces have registered in OnEnable. The actor has not started its AI yet.
        private void Start()
        {
            var agent = GetComponent<NavMeshAgent>();
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(transform.position, out _, agent.radius, filter))
            {
                Debug.LogError("No registered NavMesh at the authored spawn for " + name, this);
                return;
            }
            agent.enabled = true;
        }
    }
}
