using System.Collections.Generic;
using UnityEngine;

// A level's roads as baked into the scene (Editor/BakeSkin.cs): each road cell's grid position, kind letter and
// piece, and the whole grid as text, for RoadGridTest.
public class BakedScene : MonoBehaviour
{
    public List<Vector2Int> roadCells = new();
    public List<string> roadKinds = new();
    public List<GameObject> roadPieces = new();
    public string roadGrid;
}
