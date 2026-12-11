#if UNITY_INCLUDE_TESTS && GREENCITY_FULL_TESTS
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Opens an empty plot's menu (and in the tutorial, the volume menu on top). Shots: TestResults/plotmenu/.
public class PlotMenuShotTest
{
    private const string Out = "TestResults/plotmenu/";

    [UnityTest]
    public IEnumerator Level2_PlotMenu()
    {
        yield return Open("Level2-Costal");
        Shot("level2");
    }

    [UnityTest]
    public IEnumerator Tutorial_PlotMenuThenVolume()
    {
        yield return Open("Tutorial");
        Shot("tutorial");
        var volume = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.name == "VolumeButton");
        volume.onClick.Invoke();
        for (int i = 0; i < 30; i++) yield return null;
        Shot("tutorial-volume");
    }

    private static IEnumerator Open(string scene)
    {
        LogAssert.ignoreFailingMessages = true;
        yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
        yield return new WaitForSecondsRealtime(3f);
        var plot = Object.FindObjectsByType<PlotController>(FindObjectsSortMode.None)
            .Where(p => p.ProjectController == null || p.ProjectController.ActiveProject == null)
            .OrderBy(p => p.transform.position.x).First();
        var ev = (GameEvent)typeof(PlotController).GetField("openPlotUIEvent", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(plot);
        ev.Raise(plot, plot);
        for (int i = 0; i < 60; i++) yield return null;
    }

    private static void Shot(string tag)
    {
        var cam = Camera.main;
        var rt = new RenderTexture(1600, 900, 24);
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
        foreach (var c in canvases)
        {
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = cam.nearClipPlane + 0.01f + (300 - c.sortingOrder) * 0.0001f;
        }
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        RenderTexture.active = null;
        cam.targetTexture = null;
        foreach (var c in canvases) c.renderMode = RenderMode.ScreenSpaceOverlay;
        Directory.CreateDirectory(Out);
        File.WriteAllBytes(Out + tag + ".png", tex.EncodeToPNG());
    }
}
#endif
