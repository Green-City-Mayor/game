using System.Linq;
using UnityEngine;

// The Boardwalk is baked twice, its pier reaching the beach ahead (+z: the south ocean plots) or to the right
// (+x: the west ones). Shows the one facing the nearest land plot.
public class BoardwalkPier : MonoBehaviour
{
    [SerializeField] private GameObject south;
    [SerializeField] private GameObject east;

    private void Awake()
    {
        var land = FindObjectsByType<PlotController>(FindObjectsSortMode.None)
            .Where(p => !p.name.StartsWith("Ocean"))
            .OrderBy(p => (p.transform.position - transform.position).sqrMagnitude)
            .FirstOrDefault();
        if (land == null) return;
        var to = transform.InverseTransformDirection(land.transform.position - transform.position);
        bool sideways = Mathf.Abs(to.x) > Mathf.Abs(to.z);
        south.SetActive(!sideways);
        east.SetActive(sideways);
    }
}
