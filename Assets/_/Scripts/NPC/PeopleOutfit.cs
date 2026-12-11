using UnityEngine;

// One Quaternius townsfolk under PeopleSkin. Facing and stride are baked (BakeSkin.BakePeople);
// PeopleWalker picks among these at runtime.
public class PeopleOutfit : MonoBehaviour
{
    // World units of travel per second of walk-clip playback at bakedScale.
    public float stride = 1.5f;
    // Uniform localScale the stride was measured at (BakePeople).
    public float bakedScale = 1f;
}
