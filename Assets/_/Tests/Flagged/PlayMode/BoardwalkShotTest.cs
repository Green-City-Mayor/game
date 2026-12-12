#if UNITY_INCLUDE_TESTS && GREENCITY_FULL_TESTS
using Buildings;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Builds the Boardwalk on every ocean plot and logs which way the nearest land is. Shots: TestResults/boardwalk/.
public class BoardwalkShotTest
{
    private const string Out = "TestResults/boardwalk/";

    [UnityTest] public IEnumerator Level2() { yield return Run("Level2-Costal"); }
    [UnityTest] public IEnumerator Level3() { yield return Run("Level3"); }

    private static IEnumerator Run(string scene)
    {
        LogAssert.ignoreFailingMessages = true;
        yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
        yield return new WaitForSecondsRealtime(3f);
        var plots = Object.FindObjectsByType<PlotController>(FindObjectsSortMode.None);
        var ocean = plots.Where(p => p.name.StartsWith("Ocean")).OrderBy(p => p.transform.position.x).ToList();
        var build = typeof(PlotController).GetMethod("SpawnBuildingVisual", BindingFlags.NonPublic | BindingFlags.Instance);
        var clear = typeof(PlotController).GetMethod("ClearVisual", BindingFlags.NonPublic | BindingFlags.Instance);
        Directory.CreateDirectory(Out);
        for (int i = 0; i < ocean.Count; i++)
        {
            var plot = ocean[i];
            var land = plots.Where(p => !p.name.StartsWith("Ocean")).OrderBy(p => Vector3.Distance(p.transform.position, plot.transform.position)).First();
            var to = land.transform.position - plot.transform.position;
            Debug.Log($"[Boardwalk] {scene} {plot.name} at {plot.transform.position} rot {plot.transform.eulerAngles.y:0} nearest land {land.name} dir {to.normalized}");
            var bw = plot.Projects().OfType<BuildingProjectSO>().FirstOrDefault(p => p.Name == "Boardwalk");
            if (bw == null) { Debug.Log($"[Boardwalk] {plot.name}: no Boardwalk option"); continue; }
            clear.Invoke(plot, null);
            build.Invoke(plot, new object[] { bw });
            yield return new WaitForSecondsRealtime(1f);
            Shot(plot.transform.position, $"{scene}-{i}-{plot.name}");
        }
    }

    private static void Shot(Vector3 at, string tag)
    {
        var cam = Camera.main;
        var keep = (cam.transform.position, cam.orthographicSize);
        var rt = new RenderTexture(1280, 720, 24) { antiAliasing = 4 };
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
        cam.orthographicSize = 60;
        cam.transform.position = at - cam.transform.forward * 200f;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        RenderTexture.active = null;
        cam.targetTexture = null;
        cam.transform.position = keep.position;
        cam.orthographicSize = keep.orthographicSize;
        File.WriteAllBytes(Out + tag.Replace(' ', '_') + ".png", tex.EncodeToPNG());
    }
}
#endif
