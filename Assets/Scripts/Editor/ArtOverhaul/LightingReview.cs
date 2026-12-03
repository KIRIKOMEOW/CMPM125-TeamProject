using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Five fixed viewpoints, shared with the standalone seven-night review.
public static class LightingReview
{
    private const string Key = "NightShift.LightingReview";
    private static IEnumerator frames;
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch capture only");
        LightingPass2.Run();
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    private static void Listen()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Key,false)) return;
            SessionState.EraseBool(Key);
            frames = Capture();
            EditorApplication.update += Tick;
        };
    }
    private static void Tick()
    {
        try
        {
            if(frames.MoveNext()) return;
            Debug.Log("LIGHTING_REVIEW PASS");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(1);
        }
    }

    private static IEnumerator Capture()
    {
        for(int i=0;i<12;i++) yield return null;
        var dir=ArtCheckpoint.Argument("-lightOutput") ?? "Logs/light-review";
        Directory.CreateDirectory(dir);
        AudioListener.pause=true;
        var game=GameManager.Instance;
        var camera=Camera.main;
        var player=game.Player;
        string[] names={"storage","server","loading","security","boss_p1"};
        Vector2[] positions={new Vector2(-11.25f,8.8f),new Vector2(9.1f,6.4f),new Vector2(-11.4f,-8.5f),new Vector2(10.5f,-7.2f),new Vector2(7.78f,-8.94f)};
        Vector2[] centers={new Vector2(-11,9.375f),new Vector2(10.75f,8.5f),new Vector2(-11,-9.25f),new Vector2(11,-8.9f),new Vector2(9.63f,-8.1f)};
        camera.transform.parent.GetComponent<CameraFollow>().enabled=false;
        typeof(PlayerController).GetField("aimCamera",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(player,null);
        using(var preview=new ArtReviewFrame(GameObject.Find("UI Canvas").GetComponent<Canvas>(),dir,1920,1080))
        {
            UnityEngine.Object.FindAnyObjectByType<TutorialHints>().gameObject.SetActive(false);
            UnityEngine.Object.FindAnyObjectByType<WaveSpawner>().enabled=false;
            game.StartGame();
            float waitUntil=Time.unscaledTime+2.2f;
            while(Time.unscaledTime<waitUntil) yield return null;
            for(int i=0;i<positions.Length;i++)
            {
                Vector2 p=positions[i], target=p+new Vector2(4,1);
                player.GetComponent<Rigidbody2D>().position=p;
                player.transform.position=p;
                if(i==4)
                {
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Brute.prefab");
                    target=new Vector2(11.48f,-8.49f);
                    var boss=PoolManager.Instance.Get(prefab,target,Quaternion.identity).GetComponent<BruteAI>();
                    boss.Initialize(7,player);
                    boss.ActivateBoss();
                    GameEvents.RaiseWaveStarted(7,7);
                    float banner=Time.unscaledTime+1.8f;
                    boss.enabled=false;
                    while(Time.unscaledTime<banner) yield return null;
                }
                Physics2D.SyncTransforms();
                camera.transform.parent.position=new Vector3(centers[i].x,centers[i].y,camera.transform.parent.position.z);
                typeof(PlayerController).GetMethod("AimAt", BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance).Invoke(player,new object[]{target});
                for(int j=0;j<16;j++) yield return null;
                preview.Frame(camera,names[i]);
            }
        }
    }
}
