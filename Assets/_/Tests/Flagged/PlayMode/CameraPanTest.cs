#if UNITY_INCLUDE_TESTS && UNITY_EDITOR && GREENCITY_FULL_TESTS
using NUnit.Framework;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Zoomed in all the way, the camera must still pan far enough to show every edge of the map.
// Screenshots of each corner with the old fixed bounds and the zoom-aware ones: TestResults/camera/.
public class CameraPanTest
{
    private const string Out = "TestResults/camera/";

    [UnityTest]
    public IEnumerator Level1_ZoomedInReachesEdges()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return SceneManager.LoadSceneAsync("Level1", LoadSceneMode.Single);
        yield return new WaitForSecondsRealtime(2f);
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
        var target = Object.FindFirstObjectByType<CameraTarget>();
        var cam = Camera.main;
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var input = typeof(CameraTarget).GetField("moveInput", flags);
        var zoom = typeof(CameraTarget).GetField("boundsZoom", flags);
        var move = typeof(CameraTarget).GetMethod("Move", flags);
        var min = (float)typeof(CameraControllerIsometric).GetField("minCameraAreaSize", flags).GetValue(Object.FindFirstObjectByType<CameraControllerIsometric>());
        float start = (float)zoom.GetValue(target);
        cam.orthographicSize = min;
        var rt = new RenderTexture(1280, 720, 24) { antiAliasing = 8 };
        Directory.CreateDirectory(Out);
        var reach = new float[2];
        foreach (var (name, boundsZoom) in new[] { ("old", min), ("new", start) })
        {
            zoom.SetValue(target, boundsZoom);
            foreach (var dir in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1) })
            {
                input.SetValue(target, dir);
                target.transform.position += target.transform.TransformDirection(new Vector3(dir.x, 0, dir.y)) * 1000;
                move.Invoke(target, null);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes(Out + $"pan-{name}-{dir.x}{dir.y}.png", tex.EncodeToPNG());
                var p = target.transform.position;
                reach[name == "old" ? 0 : 1] = Mathf.Max(reach[name == "old" ? 0 : 1], Mathf.Abs(p.x - 150) + Mathf.Abs(p.z - 200));
            }
        }
        Assert.Greater(reach[1], reach[0], "zoomed in, the camera should pan further than at the starting zoom");
    }
}
#endif
