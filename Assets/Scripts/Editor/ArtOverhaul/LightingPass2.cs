using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Fixture sizes below are footprint diameters in world units.
public static class LightingPass2
{
    private const string Folder = "Assets/Art/Sprites48/Lighting";
    private const string Sodium = "f7ad45", Moon = "d8fbff", Led = "7cc8d4", Red = "ec3b4c";
    private static readonly int[] Bayer = {0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5};
    private static readonly string[] Ramp = {"0b0a12","17151f","24222f","353548","4c5068","6e7690","a0a8b8","e6e9ee","fff6dc"};
    private enum Shape { Round, Oval, Fan, Doorway }
    private static Transform root;
    private static readonly HashSet<Light2D> used = new HashSet<Light2D>();

    public static void Run()
    {
        EditorSceneManager.OpenScene(WarehouseRenderingMigration.ScenePath);
        foreach (Shape shape in Enum.GetValues(typeof(Shape))) MakeCookie(shape);
        Apply();
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        EditorSceneManager.SaveScene(root.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("LIGHTING_PASS2 PASS");
    }

    internal static void Apply()
    {
        root = GameObject.Find("Environmental Lighting").transform;
        used.Clear();
        root.Find("Night Ambient").GetComponent<Light2D>().intensity = .12f;

        Fixture("Storage Key West", -14.1f,9.9f, 13.2f,12.1f,-10, 1.96f,"ffd97a",Shape.Round);
        Fixture("Storage Key East", -6.7f,7.2f, 11.8f,12.7f,24, 1.78f,Sodium,Shape.Oval);
        Fixture("Storage Key Wall", -17.7f,4.4f, 9.7f,9.8f,-28, 1.62f,Sodium,Shape.Fan);
        Fixture("Storage West Fill",-18.4f,8.5f, 6.4f,7.7f,25,.78f,Sodium,Shape.Oval);
        Fixture("Storage Exit Fill",-3.9f,11.4f, 6.9f,6.8f,-13,.82f,Sodium,Shape.Fan);
        Fixture("Storage Aisle Fill",-10.8f,4.5f, 9.4f,7.4f,9,.91f,Sodium,Shape.Round);
        Fixture("Storage Broken North",-10.8f,11.25f,4.2f,4.8f,17,.86f,Sodium,Shape.Fan,AnimatedLight.LightMode.Flicker,0,1.1f,true);
        Fixture("Storage Broken South",-5.7f,3.3f,4.6f,4.2f,-16,.82f,Sodium,Shape.Oval,AnimatedLight.LightMode.Flicker,0,.9f,true);

        Fixture("Loading Door Shaft",-13.9f,-9.8f,7.6f,10.3f,158,1.02f,Moon,Shape.Doorway);
        Fixture("Loading Dock Beacon",-6.8f,-11.7f,5.6f,5.2f,-19,.92f,Sodium,Shape.Round,AnimatedLight.LightMode.Pulse,.26f,.82f);

        Fixture("Server West LED",6.9f,7.45f,4.3f,7.2f,-8,.56f,Led,Shape.Oval);
        Fixture("Server Middle LED",11.65f,8.05f,4.7f,7.5f,12,.52f,Led,Shape.Round);
        Fixture("Server East LED",15.85f,7.5f,4.4f,7.1f,8,.58f,Led,Shape.Fan);
        Fixture("Server Rack Wall Wash",10.1f,10.5f,24.7f,19.6f,-5,1.72f,Led,Shape.Oval);
        Fixture("Server East Service Lamp",16.1f,8.6f,10.1f,14.6f,5,1.47f,Led,Shape.Round);
        Fixture("Server Console Glow",11.45f,4.1f,10.2f,8.3f,18,1.08f,Led,Shape.Fan);

        Fixture("Security Alarm West",6.8f,-5.55f,19.8f,15.8f,-22,1.54f,Red,Shape.Fan,AnimatedLight.LightMode.Pulse,.83f,.54f);
        Fixture("Security Alarm East",15.6f,-10.9f,16.6f,14.6f,16,1.32f,Red,Shape.Oval,AnimatedLight.LightMode.Pulse,.81f,.40f);
        Fixture("Security Monitor",16.9f,-5.3f,6.2f,5.5f,-16,.93f,Led,Shape.Fan);
        Fixture("Security Bench Lamp",17.1f,-8.3f,6.4f,5.5f,28,.99f,Sodium,Shape.Round);

        var bars = new[] {
            new Vector3(-17.6f,.46f,6), new Vector3(-11.2f,-.29f, -9), new Vector3(-4.2f,.58f,12),
            new Vector3(2.1f,-.36f,-6), new Vector3(10.3f,.27f,7), new Vector3(16.5f,-.56f,-8),
            new Vector3(.34f,5.3f,83), new Vector3(-.24f,11.25f,97),
            new Vector3(.38f,-6.25f,86),new Vector3(-.42f,-11.8f,101) };
        for (int i=0;i<bars.Length;i++)
        {
            var p = bars[i];
            bool flickers = i==1 || i==5 || i==8;
            Fixture("Corridor Strip "+(i+1),p.x,p.y,5.3f+(i%3)*.8f,3.1f+(i%4)*.23f,p.z,
                .74f+.06f*i,Moon,Shape.Oval,flickers?AnimatedLight.LightMode.Flicker:AnimatedLight.LightMode.Steady,.29f,1.15f);
        }
        var vents = GameObject.Find("Enemy Entry Vents").transform;
        for(int i=0;i<10;i++)
        {
            var p = vents.Find($"Entry {i+1:D2} Vent").position;
            float dx = .10f*Mathf.Sin(i*1.65f), dy=.38f+.16f*Mathf.Cos(i*1.3f);
            Fixture("Vent Light "+(i+1),p.x+dx,p.y+dy,2.4f+.09f*(i%4),2.15f+.07f*(i%3),i*7,
                .56f+.012f*(i%7),Red,i%2==0?Shape.Round:Shape.Oval,AnimatedLight.LightMode.Pulse,.68f,.32f+.012f*i);
        }
        foreach(var lamp in root.GetComponentsInChildren<Light2D>(true))
        {
            if(lamp.lightType == Light2D.LightType.Global || used.Contains(lamp)) continue;
            if(lamp.GetComponent<Collider2D>() || lamp.transform.childCount>0)
                throw new InvalidOperationException("Unexpected non-fixture: "+lamp.name);
            UnityEngine.Object.DestroyImmediate(lamp.gameObject);
        }
        var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>().transform;
        var beam = player.Find("Aim Pivot/Flashlight").GetComponent<Light2D>();
        beam.intensity = 2.4f;
        beam.color = WarehouseRenderingMigration.ColorOf("F7EBD1");
        beam.falloffIntensity = .55f;
        player.Find("Personal Light").GetComponent<Light2D>().intensity = .70f;
        var profile = root.GetComponentInChildren<Volume>().sharedProfile;
        if(!profile.TryGet<SplitToning>(out var split))
        {
            split = profile.Add<SplitToning>(false);
            AssetDatabase.AddObjectToAsset(split,profile);
        }
        split.shadows.Override(new Color(.46f,.495f,.53f));
        split.highlights.Override(new Color(.53f,.51f,.475f));
        split.balance.Override(-4f);
        EditorUtility.SetDirty(profile);
        EditorUtility.SetDirty(split);
    }

    private static void Fixture(string name,float x,float y,float width,float height,float angle,float strength,
        string hex,Shape shape, AnimatedLight.LightMode mode=AnimatedLight.LightMode.Steady,
        float minimum=1,float speed=1,bool broken=false)
    {
        var fixture = WarehouseRenderingMigration.Child<Light2D>(root,name);
        used.Add(fixture);
        var cookie = AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"/"+shape+".png");
        if(!cookie) throw new InvalidOperationException("Missing cookie: "+shape);
        fixture.lightType = Light2D.LightType.Sprite;
        fixture.lightCookieSprite = cookie;
        fixture.color = WarehouseRenderingMigration.ColorOf(hex);
        fixture.intensity = strength;
        fixture.overlapOperation = Light2D.OverlapOperation.Additive;
        fixture.transform.localPosition = new Vector3(x,y,0);
        fixture.transform.localRotation = Quaternion.Euler(0,0,angle);
        fixture.transform.localScale = new Vector3(width/cookie.bounds.size.x,height/cookie.bounds.size.y,1);
        var animation = fixture.GetComponent<AnimatedLight>() ?? fixture.gameObject.AddComponent<AnimatedLight>();
        animation.mode = mode;
        animation.minimumBrightness = minimum;
        animation.maximumBrightness = 1;
        animation.speed = speed;
        animation.normallyDark = broken;
        animation.flickerChance = broken ? .055f : .22f;
    }

    private static void MakeCookie(Shape shape)
    {
        const int size=192;
        var texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
        var pixels = new Color32[size*size];
        var colors = Ramp.Select(h=>(Color32)WarehouseRenderingMigration.ColorOf(h)).ToArray();
        for(int y=0;y<size;y++)
        for(int x=0;x<size;x++)
        {
            float u=(2*x+1f)/size-1, v=(2*y+1f)/size-1;
            float distance;
            if(shape==Shape.Fan || shape==Shape.Doorway)
            {
                float depth=(1-v)*.5f;
                float edge=Mathf.Lerp(shape==Shape.Fan?.11f:.44f,1,depth);
                float along = shape==Shape.Fan? Mathf.Abs(depth-.3f)*1.3f : depth*.77f;
                distance = Mathf.Max(Mathf.Abs(u)/edge,along,Mathf.Clamp01((.055f-depth)/.055f));
            }
            else
            {
                float height = shape==Shape.Oval ? .72f:1f;
                distance=Mathf.Sqrt(u*u+v*v/(height*height));
            }
            if(distance>=1) continue;
            float strength=Mathf.Pow(1-distance,.76f)*8;
            int index=Mathf.Clamp(Mathf.FloorToInt(strength+(Bayer[(y%4)*4+x%4]+.5f)/16),0,8);
            pixels[y*size+x]=colors[index];
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        Directory.CreateDirectory(Folder);
        string path=Folder+"/"+shape+".png";
        byte[] bytes=texture.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(texture);
        if(!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes)) File.WriteAllBytes(path,bytes);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
    }
}
