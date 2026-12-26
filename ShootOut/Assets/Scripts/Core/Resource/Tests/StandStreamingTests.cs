using System;
using System.Collections;
using System.Threading;
using NUnit.Framework;
using ShootOut.Core.Resources;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class StandStreamingTests
{
    [UnityTest]
    public IEnumerator ConcurrentStageImagesRetainCatalogOrderAcrossReentry()
    {
        var manager = ResourceManager.GetInstance();
        var catalog = Resources.Load<TextAsset>("SinglePlayStageCards");
        using var stop = new CancellationTokenSource();
        var pending = manager.AcquireGroupAsync(catalog, "StageCards", stop.Token);
        stop.Cancel();
        float deadline = Time.realtimeSinceStartup + 15f;
        while (!pending.IsCompleted && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        Assert.IsTrue(pending.IsCompleted);
        if (!pending.IsCanceled)
        {
            pending.Result.Dispose();
        }

        var current = manager.AcquireGroupAsync(catalog, "StageCards");
        while (!current.IsCompleted && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        Assert.IsTrue(current.IsCompleted);
        using var lease = current.Result;
        var group = lease.GetGroup();
        var images = group.GetResources<Texture2D>();
        Assert.AreEqual(3, images.Length);
        for (int i = 0; i < images.Length; i++)
        {
            Assert.AreSame(group.GetResource<Texture2D>("Stage" + (i + 1)), images[i]);
        }
    }

    [UnityTest]
    public IEnumerator TestSceneKeepsBothStandsAndSwitchesQuality()
    {
        yield return SceneManager.LoadSceneAsync("Test");
        var camera = Camera.main;
        var streaming = camera.GetComponent<WorldStreaming>();
        Assert.IsNotNull(streaming);
        var west = GameObject.Find("West Stand").GetComponent<MeshFilter>();
        var east = GameObject.Find("East Stand").GetComponent<MeshFilter>();
        var westStream = west.GetComponent<AssetStreaming>();
        var eastStream = east.GetComponent<AssetStreaming>();
        Assert.AreEqual("StandLow", east.sharedMesh.name);
        float deadline = Time.realtimeSinceStartup + 15f;
        while (!westStream.GetIsLoaded() && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        Assert.AreEqual("StandHigh", west.sharedMesh.name);
        Assert.AreEqual(4, west.GetComponent<MeshRenderer>().sharedMaterials.Length);

        var aim = new Pose(camera.transform.position, camera.transform.rotation);
        Quaternion turn = Quaternion.AngleAxis(180f, Vector3.up) * aim.rotation;
        camera.transform.SetPositionAndRotation(new Vector3(-48.35f, 1.5354f, -1.2483f), turn);
        yield return new WaitForSecondsRealtime(1.1f);
        Assert.AreEqual("StandLow", west.sharedMesh.name);
        Assert.AreSame(west.sharedMesh, east.sharedMesh);
        Assert.IsFalse(westStream.GetIsLoaded());

        streaming.SetPreview(new Pose(new Vector3(26, 1.706f, 0), turn), 30f);
        deadline = Time.realtimeSinceStartup + 10f;
        while (!eastStream.GetIsLoaded() && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        Assert.IsTrue(eastStream.GetIsLoaded());
        Assert.AreEqual("StandLow", east.sharedMesh.name);
        camera.transform.position = new Vector3(26, 1.706f, 0);
        streaming.ClearPreview();
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.AreEqual("StandHigh", east.sharedMesh.name);
        streaming.enabled = false;
        Assert.IsFalse(eastStream.GetIsLoaded());
        Assert.AreSame(west.sharedMesh, east.sharedMesh);
    }

    [UnityTest]
    public IEnumerator CancellationAndDuplicateDisposeOnlyReleaseOneOwner()
    {
        var manager = ResourceManager.GetInstance();
        var catalog = new TextAsset("{\"groups\":[{\"name\":\"detail\",\"resources\":[{\"key\":\"seats\",\"loadKey\":\"Stadium/StandDetail\"}]}]}");
        using var stop = new CancellationTokenSource();
        var first = manager.AcquireGroupAsync(catalog, "detail", stop.Token);
        var second = manager.AcquireGroupAsync(catalog, "detail");
        var third = manager.AcquireGroupAsync(catalog, "detail");
        stop.Cancel();
        float deadline = Time.realtimeSinceStartup + 15f;
        while ((!first.IsCompleted || !second.IsCompleted || !third.IsCompleted) && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        Assert.IsTrue(first.IsCompleted && second.IsCompleted && third.IsCompleted);
        // 캐시된 요청은 Cancel보다 먼저 완료될 수 있다.
        if (!first.IsCanceled)
        {
            first.Result.Dispose();
        }
        using var a = second.Result;
        using var b = third.Result;
        Assert.AreSame(a.GetGroup(), b.GetGroup());
        a.Dispose();
        a.Dispose();
        Assert.Throws<ObjectDisposedException>(delegate { a.GetGroup(); });
        Assert.AreEqual("StandHigh", b.GetGroup().GetResource<Mesh>("seats").name);
        b.Dispose();
        UnityEngine.Object.Destroy(catalog);
    }
}
