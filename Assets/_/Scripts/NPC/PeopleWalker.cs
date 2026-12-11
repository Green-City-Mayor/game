using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// Shows one random Quaternius outfit under PeopleSkin and plays its walk/idle from the NavMeshAgent
// speed. Works with no SkinSwap (first open-source cut). SkinSwap disables this for the Kenney person cheat.
public class PeopleWalker : MonoBehaviour
{
    // Townsfolk height, which the person cheat fits a Kenney body to (set by BakePeople).
    public float rigHeight = 2.6f;

    private NavMeshAgent agent;
    private Animation anim;
    private string walk, idle;
    private float stride = 1.5f;
    private Transform body;
    private float feet;
    private float scale = 1f;
    private GameObject current;

    public GameObject Current => current;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        if (current == null) Pick();
    }

    private void Update()
    {
        if (anim == null || !anim.isActiveAndEnabled) return;
        float speed = agent != null && agent.enabled ? agent.velocity.magnitude : 0;
        var clip = speed > 0.1f ? walk : idle;
        if (clip == null) return;
        if (!anim.IsPlaying(clip)) anim.CrossFade(clip, 0.2f);
        if (clip == walk) anim[clip].speed = Mathf.Clamp(speed / stride, 0.2f, 2f);
    }

    public void Pick()
    {
        var skin = transform.Find("PeopleSkin");
        if (skin == null || skin.childCount == 0) return;
        foreach (Transform c in skin) c.gameObject.SetActive(false);
        current = skin.GetChild(Random.Range(0, skin.childCount)).gameObject;
        current.SetActive(true);
        body = current.transform;
        body.localScale = Vector3.one;
        anim = current.GetComponentInChildren<Animation>();
        string Clip(string name) => anim == null ? null : anim.Cast<AnimationState>().Select(s => s.name).FirstOrDefault(n => n.ToLower().EndsWith(name));
        walk = Clip("walk");
        idle = Clip("idle");
        if (anim != null)
        {
            foreach (AnimationState s in anim) s.wrapMode = WrapMode.Loop;
            anim.playAutomatically = false;
            foreach (var s in current.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
            if (idle != null) anim.Play(idle);
            anim.Sample();
        }
        float meshH = BoundsHeight(current);
        // If Sample left the mesh collapsed, keep the baked scale (editor-measured).
        float fit;
        var outfit = current.GetComponent<PeopleOutfit>();
        if (meshH > rigHeight * 0.2f)
            fit = rigHeight / meshH;
        else
            fit = outfit != null && outfit.bakedScale > 1e-6f ? outfit.bakedScale : 1f;
        body.localScale = Vector3.one * (fit * scale);
        if (anim != null) anim.Sample();
        float baked = outfit != null && outfit.bakedScale > 1e-6f ? outfit.bakedScale : fit;
        stride = (outfit != null ? outfit.stride : 1.5f) * (fit / baked) * scale;
        float ground = transform.position.y;
        var rs = current.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            float minY = rs.Min(r => r.bounds.min.y);
            body.position += Vector3.up * (ground - minY);
        }
        feet = body.localPosition.y;
    }

    private static float BoundsHeight(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return 0;
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b.size.y;
    }

    // Hide Quaternius so SkinSwap can show Kenney; call Wake to restore.
    public void Sleep()
    {
        enabled = false;
        var skin = transform.Find("PeopleSkin");
        if (skin != null) foreach (Transform c in skin) c.gameObject.SetActive(false);
        current = null;
        anim = null;
    }

    public void Wake()
    {
        enabled = true;
        Pick();
    }

    public void Scale(float factor)
    {
        scale *= factor;
        stride *= factor;
        if (body != null) body.localScale *= factor;
    }
}
