using CityEventSystem;
using System.Linq;
using UnityEngine;

// Testing cheat: type "earthquake" during play to damage every built plot at once, the way building events do
// (rubble visuals, building disabled for Turns turns, then the game clears it).
public class EarthquakeCheat : MonoBehaviour
{
    const string Code = "earthquake";
    const int Turns = 2;
    string typed = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("EarthquakeCheat");
        DontDestroyOnLoad(go);
        go.AddComponent<EarthquakeCheat>();
    }

    void Update()
    {
        foreach (char c in Input.inputString)
        {
            typed = (typed + char.ToLowerInvariant(c));
            if (typed.Length > Code.Length) typed = typed.Substring(typed.Length - Code.Length);
            if (typed != Code) continue;
            typed = "";
            var plots = FindObjectsByType<PlotController>(FindObjectsSortMode.None)
                .Where(p => p.CurrentBuilding != null && !p.CurrentBuilding.name.StartsWith("Empty") && !p.IsDisabled).ToList();
            foreach (var p in plots)
            {
                p.DisableBuilding(Turns);
                p.DamageBuilding(BuildingDamageType.Rubble);
            }
            Debug.Log($"EarthquakeCheat: {plots.Count} buildings damaged");
        }
    }
}
