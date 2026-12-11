using UnityEngine;

// Testing cheat: type "money" during play to toggle infinite money (the balance is kept at or above Floor).
public class MoneyCheat : MonoBehaviour
{
    const string Code = "money";
    const float Floor = 1000000000f;
    string typed = "";
    bool on;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("MoneyCheat");
        DontDestroyOnLoad(go);
        go.AddComponent<MoneyCheat>();
    }

    void Update()
    {
        foreach (char c in Input.inputString)
        {
            typed = (typed + char.ToLowerInvariant(c));
            if (typed.Length > Code.Length) typed = typed.Substring(typed.Length - Code.Length);
            if (typed == Code)
            {
                on = !on;
                typed = "";
                Debug.Log("MoneyCheat " + (on ? "on" : "off"));
            }
        }
        var res = CityResources.Instance;
        if (!on || res == null || !res.Resources.TryGetValue(ResourceType.Money, out var money)) return;
        float v = money.GetValue();
        if (v < Floor) res.UpdateResource(ResourceType.Money, Floor - v);
    }
}
