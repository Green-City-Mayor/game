using Buildings;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A building's skin, laid out ahead of time (Editor/BakeSkin.cs) for a plot of the given side. When the building
// appears it is put on its plot (scaled by plot size / side, turned to face the camera), and its upgrade props
// switch as the plot's projects complete.
public class BakedSkin : MonoBehaviour
{
    public float side;
    public float height;
    public List<Renderer> plates = new();
    public List<Transform> rotors = new();
    // Shown once a completed project's name contains one of the |-separated keys ("" = any project) ...
    public List<GameObject> on = new();
    public List<string> onKeys = new();
    // ... and hidden then.
    public List<GameObject> off = new();
    public List<string> offKeys = new();

    // For screenshots: every building upgraded (true) or not (false), whatever its projects.
    public static bool? ForceUpgraded;

    private static readonly Vector3 ToCam = new(0.707f, 0, -0.707f);

    public PlotController Plot { get; private set; }
    // On the plot, in the building's parent's space: the plot's footprint at ground (or water) level.
    public Bounds Foot { get; private set; }
    public float Yaw { get; private set; }
    public float Scale { get; private set; } = 1;
    private bool placed;
    private string state;
    private float nextCheck;

    private void Start() => Place();

    public void Place()
    {
        if (placed) return;
        placed = true;
        var root = transform.parent;
        Plot = root.GetComponentInParent<PlotController>();
        var click = Plot != null ? Plot.GetComponentsInChildren<Collider>().FirstOrDefault(c => !c.transform.IsChildOf(root)) : null;
        if (click == null) return;
        var toAnchor = root.parent.worldToLocalMatrix;
        var cb = Transform(click.bounds, toAnchor);
        float top = 0;
        var tiles = Plot.GetComponentsInChildren<Renderer>().Where(r => !r.transform.IsChildOf(root) && r.gameObject.activeInHierarchy && r.bounds.size.y < 1f).ToList();
        if (tiles.Count > 0) top = tiles.Max(r => Transform(r.bounds, toAnchor).max.y);
        if (Plot.name.StartsWith("Ocean"))
        {
            var water = FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .Where(r => r.name.StartsWith("Water") && r.bounds.Contains(new Vector3(click.bounds.center.x, r.bounds.center.y, click.bounds.center.z))).ToList();
            if (water.Count > 0) top = water.Max(r => Transform(r.bounds, toAnchor).max.y);
        }
        Foot = new Bounds(new Vector3(cb.center.x, top, cb.center.z), new Vector3(cb.size.x, 0, cb.size.z));
        // Boardwalk piers are baked facing land in world axes (BoardwalkPier); buildings spawn unrotated.
        if (GetComponentInParent<BoardwalkPier>() == null)
        {
            var camFwd = Camera.main != null ? Camera.main.transform.forward : new Vector3(-0.707f, 0, 0.707f);
            var toCam = Quaternion.Inverse(root.rotation) * -new Vector3(camFwd.x, 0, camFwd.z);
            Yaw = Mathf.Round(Vector3.SignedAngle(ToCam, toCam, Vector3.up) / 90f) * 90f;
        }
        Scale = Mathf.Min(Foot.size.x, Foot.size.z) / side;
        transform.localPosition = new Vector3(Foot.center.x, Foot.max.y, Foot.center.z);
        transform.localRotation = Quaternion.Euler(0, Yaw, 0);
        transform.localScale = Vector3.one * Scale;
    }

    private void Update()
    {
        foreach (var r in rotors) if (r != null) r.Rotate(0, 0, 50f * Time.deltaTime, Space.Self);
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.3f;
        var done = Plot == null ? new List<string>() : Plot.ProjectController.CompletedProjects.OfType<PolicyProjectSO>().Select(p => p.name).ToList();
        var now = ForceUpgraded == null ? string.Join(",", done) : ForceUpgraded.ToString();
        if (state == now) return;
        state = now;
        bool Has(string key) => ForceUpgraded ?? (key == "" ? done.Count > 0 : key.Split('|').Any(k => done.Any(d => d.Contains(k))));
        for (int i = 0; i < on.Count; i++) if (on[i] != null) on[i].SetActive(Has(onKeys[i]));
        for (int i = 0; i < off.Count; i++) if (off[i] != null) off[i].SetActive(!Has(offKeys[i]));
    }

    private static Bounds Transform(Bounds b, Matrix4x4 m)
    {
        var r = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
        for (int k = 0; k < 8; k++)
            r.Encapsulate(m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1))));
        return r;
    }
}
