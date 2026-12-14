#if UNITY_INCLUDE_TESTS && UNITY_EDITOR && GREENCITY_FULL_TESTS
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// The roads baked into each level (BakedScene), checked cell by cell against the grid the level is meant to
// have. Letters: H/V straights, X crossing, T1 left-right-down, T2 left-right-up, T3 up-down-left,
// T4 up-down-right, corners U1 upper-left, U2 upper-right, U3 lower-left, U4 lower-right ("s" a trimmed stub).
// Besides the letters, every piece is checked where it stands: one tile from its neighbours and the same size,
// which of its four sides actually carry road (read off the piece's own top surface, so a wrongly turned model
// fails even if the letter is right), that the yellow edge lines meet the neighbouring pieces' without a step,
// and the plain-road and zebra patches on the X (the only piece that gets any).
public class RoadGridTest
{
    private const string Ring13 =
        "U1 H  H  H  T1 H  H  H  T1 H  H  H  U2\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "T4 H  H  H  X  H  H  H  X  H  H  H  T3\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "T4 H  H  H  X  H  H  H  X  H  H  H  T3\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "U3 H  H  H  T2 H  H  H  T2 H  H  H  U4";

    private const string Ring13x9 =
        "U1 H  H  H  T1 H  H  H  T1 H  H  H  U2\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "T4 H  H  H  X  H  H  H  X  H  H  H  T3\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "V  .  .  .  V  .  .  .  V  .  .  .  V\n" +
        "U3 H  H  H  T2 H  H  H  T2 H  H  H  U4";

    // Level 1's scene also has an 11-tile street running south out of the bottom T into nothing; the skin trims
    // it back to the ring (so 11 dead-end stubs) and the T becomes a plain H. One cell there holds two tiles.
    [UnityTest] public IEnumerator Level1_RoadGrid() => Run("Level1", Ring13, 99, 11);
    [UnityTest] public IEnumerator Level2_RoadGrid() => Run("Level2-Costal", Ring13, 88, 0);
    [UnityTest] public IEnumerator Level3_RoadGrid() => Run("Level3", Ring13, 88, 0);
    // The tutorial scene puts X tiles at the four border junctions of its bottom row; the skin must place Ts.
    [UnityTest] public IEnumerator Tutorial_RoadGrid() => Run("Tutorial", Ring13x9, 63, 0);

    private IEnumerator Run(string scene, string expected, int tiles, int stubs)
    {
        LogAssert.ignoreFailingMessages = true;
        yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
        yield return new WaitForSecondsRealtime(1f);
        var baked = Object.FindFirstObjectByType<BakedScene>(FindObjectsInactive.Include);
        Assert.IsNotNull(baked, "no baked roads in the scene");

        var grid = Rows(expected);
        Assert.AreEqual(string.Join("\n", grid.Select(r => string.Join(" ", r))), string.Join("\n", Rows(baked.roadGrid).Select(r => string.Join(" ", r))), "road grid letters");

        var roads = Enumerable.Range(0, baked.roadCells.Count)
            .Select(i => (x: baked.roadCells[i].x, z: baked.roadCells[i].y, kind: baked.roadKinds[i], piece: baked.roadPieces[i])).ToList();
        Assert.AreEqual(tiles, roads.Count, "road tiles baked");
        Assert.AreEqual(stubs, roads.Count(r => r.kind == "s"), "dead-end tiles trimmed");
        Assert.IsTrue(roads.All(r => r.piece != null), "every baked tile has its piece");
        var tile = PieceBounds(roads.First(r => r.kind == "X").piece).size;

        var cells = new HashSet<(int, int)>(roads.Where(r => r.kind != "s").Select(r => (r.x, r.z)));
        int minX = cells.Min(c => c.Item1), maxZ = cells.Max(c => c.Item2);
        Assert.AreEqual(grid.Length, cells.Max(c => c.Item2) - cells.Min(c => c.Item2) + 1, "grid rows");
        Assert.AreEqual(grid[0].Length, cells.Max(c => c.Item1) - minX + 1, "grid columns");
        var failures = new List<string>();
        foreach (var r in roads)
        {
            string here = $"cell ({r.x},{r.z}) {r.kind} '{r.piece.name}'";
            int col = r.x - minX, row = maxZ - r.z;
            string want = row >= 0 && row < grid.Length && col >= 0 && col < grid[row].Length ? grid[row][col] : ".";
            if (r.kind == "s")
            {
                if (want != ".") failures.Add($"{here}: trimmed, but the grid wants {want}");
                if (cells.Contains((r.x, r.z))) failures.Add($"{here}: trimmed, but another tile in the same cell was kept");
            }
            else if (want != r.kind) failures.Add($"{here}: the grid wants {want}");

            if (r.kind == "s") continue;
            var piece = PieceBounds(r.piece);
            if (!r.piece.activeInHierarchy) failures.Add($"{here}: piece is hidden");
            if (Mathf.Abs(piece.size.x - tile.x) > 0.05f * tile.x || Mathf.Abs(piece.size.z - tile.z) > 0.05f * tile.z)
                failures.Add($"{here}: piece size {piece.size} differs from the crossing's {tile}");
            foreach (var (dx, dz) in new[] { (1, 0), (0, 1) })
            {
                var next = roads.FirstOrDefault(q => q.kind != "s" && (q.x, q.z) == (r.x + dx, r.z + dz)).piece;
                if (next == null) continue;
                var step = PieceBounds(next).center - piece.center;
                var one = new Vector3(dx * tile.x, 0, dz * tile.z);
                if (new Vector2(step.x - one.x, step.z - one.z).magnitude > 0.05f * tile.x)
                    failures.Add($"{here}: the next piece is {step} away, not one tile {one}");
            }

            // Which sides of the model carry road, read from its own surface. KayKit's tiles are road right out
            // to a kerb strip about 4% of the tile wide, so the sides are told apart in that strip: road is the
            // darkest colour at the centre, the kerb is lighter and a little higher. The samples sit 12% of the
            // tile either side of the arm's centre line, clear of the markings (edge lines at 30%, dashes at 0).
            float size = Mathf.Min(piece.size.x, piece.size.z);
            var c = piece.center;
            var reference = Enumerable.Range(0, 5).Select(k => SampleTop(r.piece, c + new Vector3((k - 2) * 0.04f * size, 0, 0.13f * size))).Where(h => h.ok).ToList();
            if (reference.Count == 0) { failures.Add($"{here}: could not read the piece's surface"); continue; }
            var road = reference.OrderBy(h => h.color.grayscale).First();
            string Shades(IEnumerable<(bool ok, float y, Color color)> hs) => string.Join(" ", hs.Select(h => $"{h.color.grayscale:F2}@{h.y:F2}"));
            foreach (var (dir, name, dx, dz) in new[] { (Vector3.forward, "north", 0, 1), (Vector3.back, "south", 0, -1), (Vector3.right, "east", 1, 0), (Vector3.left, "west", -1, 0) })
            {
                var side = Quaternion.Euler(0, 90, 0) * dir;
                var samples = new[] { -0.12f, 0.12f }.Select(s => SampleTop(r.piece, c + dir * 0.475f * size + side * s * size)).Where(h => h.ok).ToList();
                if (samples.Count != 2) { failures.Add($"{here}: no surface on the {name} side"); continue; }
                bool hasRoad = samples.All(h => Mathf.Abs(h.color.grayscale - road.color.grayscale) < 0.05f && Mathf.Abs(h.y - road.y) < 0.02f * size);
                bool isKerb = samples.All(h => h.color.grayscale - road.color.grayscale > 0.05f);
                if (hasRoad == isKerb) { failures.Add($"{here}: cannot tell road from kerb on the {name} side (samples {Shades(samples)}, road {Shades(new[] { road })})"); continue; }
                bool wantRoad = cells.Contains((r.x + dx, r.z + dz));
                if (hasRoad != wantRoad) failures.Add($"{here}: model {(hasRoad ? "has" : "lacks")} road on its {name} side but the grid {(wantRoad ? "has" : "has no")} neighbour there (samples {Shades(samples)}, road {Shades(new[] { road })}, yaw {r.piece.transform.eulerAngles.y})");
            }

            // Patches: the even crossing on the X (plain road plus four zebras), nothing on any other piece.
            var kids = r.piece.GetComponentsInChildren<Transform>().Where(t => t != r.piece.transform).ToList();
            int asphalt = kids.Count(t => t.name == "asphalt"), zebra = kids.Count(t => t.name == "zebra");
            var (wantAsphalt, wantZebra) = r.kind == "X" ? (2, 20) : (0, 0);
            if ((asphalt, zebra) != (wantAsphalt, wantZebra))
                failures.Add($"{here}: patches asphalt {asphalt} zebra {zebra}, want {wantAsphalt}/{wantZebra}");
            float top = kids.Where(t => t.name == "asphalt" || t.name == "zebra").Select(t => t.GetComponent<Renderer>().bounds.max.y).DefaultIfEmpty(road.y).Max();
            if (top - road.y > 2.5f * PatchH * size) failures.Add($"{here}: patches stand {top - road.y:F3} above the road, which the camera shows as a jog");
            if (r.kind == "X") continue;
            // The yellow edge lines carry on into each neighbouring piece without a step.
            foreach (var (dir, dx, dz) in new[] { (Vector3.forward, 0, 1), (Vector3.back, 0, -1), (Vector3.right, 1, 0), (Vector3.left, -1, 0) })
            {
                var next = roads.FirstOrDefault(q => q.kind != "s" && q.kind != "X" && (q.x, q.z) == (r.x + dx, r.z + dz)).piece;
                if (next == null) continue;
                var across = Vector3.Cross(Vector3.up, dir) * size / 2;
                var mine = YellowRuns(r.piece, c + dir * 0.47f * size - across, c + dir * 0.47f * size + across);
                var theirs = YellowRuns(next, c + dir * 0.53f * size - across, c + dir * 0.53f * size + across);
                if (mine.Count != 2 || mine.Count != theirs.Count || mine.Zip(theirs, (u, v) => Mathf.Abs(u.mid - v.mid)).Any(d => d > 0.08f))
                    failures.Add($"{here}: yellow lines towards {dir} at {string.Join(",", mine.Select(u => u.mid.ToString("F2")))} but the next piece has them at {string.Join(",", theirs.Select(u => u.mid.ToString("F2")))}");
            }
        }
        Assert.IsEmpty(failures, string.Join("\n", failures));
    }

    // Thickness of the road patches, per unit of tile. The isometric camera shows anything raised above the
    // road as shifted up the screen, so patches must hug the surface or their lines jog at the tile edges.
    private const float PatchH = 0.0012f;

    // The yellow stretches on the piece's top surface along the segment from a to b, as distances from a.
    private static List<(float mid, float width)> YellowRuns(GameObject piece, Vector3 a, Vector3 b)
    {
        const int steps = 320;
        float len = Vector3.Distance(a, b), step = len / steps, start = -1;
        var runs = new List<(float, float)>();
        for (int k = 0; k <= steps; k++)
        {
            var hit = SampleTop(piece, Vector3.Lerp(a, b, (float)k / steps));
            Color.RGBToHSV(hit.color, out _, out float sat, out float val);
            bool isYellow = hit.ok && sat > 0.4f && val > 0.5f;
            if (isYellow) { if (start < 0) start = k * step; }
            else if (start >= 0) { runs.Add(((start + (k - 1) * step) / 2, k * step - start)); start = -1; }
        }
        if (start >= 0) runs.Add(((start + len) / 2, len - start + step));
        return runs;
    }

    // The highest surface of a piece's meshes straight above/below a world point, and its texture color there.
    private static (bool ok, float y, Color color) SampleTop(GameObject piece, Vector3 at)
    {
        (bool, float, Color) best = (false, float.MinValue, Color.black);
        foreach (var mf in piece.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = mf.sharedMesh;
            var tex = mf.GetComponent<Renderer>().sharedMaterial.GetTexture("_BaseMap") as Texture2D;
            if (mesh == null || !mesh.isReadable || tex == null || !tex.isReadable) continue;
            var v = mesh.vertices;
            var uv = mesh.uv;
            var tri = mesh.triangles;
            var m = mf.transform.localToWorldMatrix;
            for (int i = 0; i < tri.Length; i += 3)
            {
                Vector3 a = m.MultiplyPoint3x4(v[tri[i]]), bb = m.MultiplyPoint3x4(v[tri[i + 1]]), cc = m.MultiplyPoint3x4(v[tri[i + 2]]);
                float d = (bb.z - cc.z) * (a.x - cc.x) + (cc.x - bb.x) * (a.z - cc.z);
                if (Mathf.Abs(d) < 1e-9f) continue;
                float l1 = ((bb.z - cc.z) * (at.x - cc.x) + (cc.x - bb.x) * (at.z - cc.z)) / d;
                float l2 = ((cc.z - a.z) * (at.x - cc.x) + (a.x - cc.x) * (at.z - cc.z)) / d;
                float l3 = 1 - l1 - l2;
                if (l1 < 0 || l2 < 0 || l3 < 0) continue;
                float y = l1 * a.y + l2 * bb.y + l3 * cc.y;
                if (y <= best.Item2) continue;
                var u = uv[tri[i]] * l1 + uv[tri[i + 1]] * l2 + uv[tri[i + 2]] * l3;
                best = (true, y, tex.GetPixelBilinear(u.x, u.y));
            }
        }
        return best;
    }

    private static string[][] Rows(string grid) => grid.Replace("\r", "").Split('\n').Select(l => l.Split(' ', System.StringSplitOptions.RemoveEmptyEntries)).Where(r => r.Length > 0).ToArray();

    private static Bounds PieceBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>().Where(r => r.name != "asphalt" && r.name != "yellow" && r.name != "zebra").ToList();
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
}
#endif
