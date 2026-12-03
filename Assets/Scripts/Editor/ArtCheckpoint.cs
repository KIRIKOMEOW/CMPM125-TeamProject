using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ArtCheckpoint
{
    private const string Key = "NightShift.ArtCheckpoint";
    private static IEnumerator steps;
    private static string directory;

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch only.");
        EditorSceneManager.OpenScene(WarehouseRenderingMigration.ScenePath);
        string label = Argument("-artCheckpoint") ?? "phase1";
        if (label == "phase1")
        {
            ArtUiMigration.ApplyMenus();
            EditorSceneManager.MarkSceneDirty(Camera.main.gameObject.scene);
            EditorSceneManager.SaveScene(Camera.main.gameObject.scene);
        }
        SessionState.SetString(Key, label);
        EditorApplication.EnterPlaymode();
    }

    internal static string Argument(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i+1] : null;
    }

    [InitializeOnLoadMethod]
    private static void Listen()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            string label = SessionState.GetString(Key, "");
            if (state != PlayModeStateChange.EnteredPlayMode || label.Length == 0) return;
            SessionState.EraseString(Key);
            directory = "Docs/ArtDirection/progress/" + label;
            Directory.CreateDirectory(directory);
            steps = Capture();
            EditorApplication.update += Tick;
        };
    }

    private static void Tick()
    {
        try
        {
            if (steps.MoveNext()) return;
            Debug.Log("ART_CHECKPOINT PASS");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError(e);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(1);
        }
    }

    private static IEnumerator Capture()
    {
        for (int i = 0; i < 12; i++) yield return null;
        Camera camera = Camera.main;
        var canvas = GameObject.Find("UI Canvas").GetComponent<Canvas>();
        bool hadLanguage = PlayerPrefs.HasKey("NightShift.Language");
        Language language = Loc.Current;
        bool bilingual = Path.GetFileName(directory) == "phase4";
        using (var preview = new ArtReviewFrame(canvas, directory, 960, 540))
        try
        {
            camera.transform.parent.GetComponent<CameraFollow>().enabled = false;
            Loc.Current = Language.English;
            preview.Frame(camera, "menu");
            if (bilingual)
            {
                Loc.Current = Language.Chinese;
                preview.Frame(camera, "menu-zh");
                Loc.Current = Language.English;
            }

            GameManager game = GameManager.Instance;
            game.StartGame();
            Location(game.Player, camera, new Vector2(-11, 7));
            float afterBanner = Time.unscaledTime + 2f;
            while (Time.unscaledTime < afterBanner) yield return null;
            preview.Frame(camera, "storage");
            if (bilingual)
            {
                Loc.Current = Language.Chinese;
                preview.Frame(camera, "storage-zh");
                game.PauseGame();
                preview.Frame(camera, "pause-zh");
                Loc.Current = Language.English;
                preview.Frame(camera, "pause-en");
                game.ResumeGame();
            }
            Location(game.Player, camera, new Vector2(11, 7));
            yield return null;
            preview.Frame(camera, "server");
            Location(game.Player, camera, new Vector2(10, -8));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Brute.prefab");
            var boss = PoolManager.Instance.Get(prefab, new Vector2(12, -7), Quaternion.identity).GetComponent<BruteAI>();
            boss.Initialize(7, game.Player);
            boss.ActivateBoss();
            yield return null;
            preview.Frame(camera, "boss");
        }
        finally
        {
            Loc.Current = language;
            if (!hadLanguage)
            {
                PlayerPrefs.DeleteKey("NightShift.Language");
                PlayerPrefs.Save();
            }
        }
    }

    private static void Location(PlayerController player, Camera cam, Vector2 position)
    {
        player.GetComponent<Rigidbody2D>().position = position;
        player.transform.position = position;
        cam.transform.parent.position = new Vector3(position.x,position.y,cam.transform.parent.position.z);
        Physics2D.SyncTransforms();
    }

}
