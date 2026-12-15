using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CrimsonTide;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
internal static class CanopyFinalSmokeTemporary
{
    private const string Key = "CrimsonTide.CanopyFinalSmoke";
    private const string Candidate = "Assets/Scenes/Map_Development_CanopyFade_Review.unity";
    private const string Report = "Temp/canopy-final-smoke-results.txt";
    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly int ObstacleMask = LayerMask.GetMask("Map", "Water");
    private static readonly List<string> Results = new List<string>();
    private static CanopyFadeController controller;
    private static IDictionary grid;
    private static Dictionary<CanopyFadeController.Crown,Color> initial;
    private static GameObject actor;
    private static Rigidbody2D body;
    private static IEnumerator<float> steps;
    private static float nextTime;
    private static int failures, runtimeErrors;

    static CanopyFinalSmokeTemporary() => EditorApplication.playModeStateChanged += StateChanged;

    public static void Run()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=Candidate||scene.isDirty||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the clean restored candidate before running this check.");
        if(File.Exists(Report))throw new InvalidOperationException("Use a new report path for another smoke run.");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }

    private static void StateChanged(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {
            Results.Clear();
            failures=runtimeErrors=0;
            steps=CheckCandidate().GetEnumerator();
            nextTime=Time.unscaledTime+.18f;
            Application.logMessageReceived+=RecordError;
            EditorApplication.update+=Step;
        }
        if(state==PlayModeStateChange.EnteredEditMode)SessionState.EraseBool(Key);
    }

    private static void RecordError(string text,string stack,LogType type)
    {
        if(type!=LogType.Exception&&type!=LogType.Error&&type!=LogType.Assert)return;
        runtimeErrors++;
        Results.Add("Runtime error: "+text);
    }

    private static void Step()
    {
        if(Time.unscaledTime<nextTime)return;
        try
        {
            if(steps.MoveNext()){nextTime=Time.unscaledTime+steps.Current;return;}
        }
        catch(Exception error)
        {
            failures++;
            Results.Add(error.ToString());
        }
        EditorApplication.update-=Step;
        Application.logMessageReceived-=RecordError;
        if(actor)Object.Destroy(actor);
        Results.Add($"Runtime errors: {runtimeErrors}");
        Results.Add($"Failures: {failures+runtimeErrors}");
        File.WriteAllLines(Report,Results);
        Debug.Log($"Canopy candidate smoke completed: {failures+runtimeErrors} failures.");
        EditorApplication.ExitPlaymode();
    }

    private static IEnumerable<float> CheckCandidate()
    {
        if(!Application.isPlaying||SceneManager.GetActiveScene().path!=Candidate)
            throw new InvalidOperationException("The smoke test is not running in the candidate scene.");
        controller=Object.FindAnyObjectByType<CanopyFadeController>();
        var crowns=(CanopyFadeController.Crown[])typeof(CanopyFadeController).GetField("crowns",Flags).GetValue(controller);
        grid=(IDictionary)typeof(CanopyFadeController).GetField("grid",Flags).GetValue(controller);
        initial=crowns.ToDictionary(c=>c,ColorOf);
        Physics2D.SyncTransforms();

        Vector2 inside=Find(new Vector2(-31,-20),24,p=>At(p,.08f).Count==1 && At(p,.08f)[0].Renderer);
        var tested=At(inside,.08f).Single();
        Vector2 outside=Find(inside,13,p=>At(p,.32f).Count==0);
        Vector2 overlap=Find(new Vector2(-21,-27),35,p=>At(p,.08f).Count>=3);
        actor=new GameObject("Temporary Canopy Smoke Actor",typeof(Rigidbody2D),typeof(CircleCollider2D));
        actor.hideFlags=HideFlags.DontSave;
        body=actor.GetComponent<Rigidbody2D>();
        body.gravityScale=0;
        body.constraints=RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        actor.GetComponent<CircleCollider2D>().radius=.22f;
        Move(outside);
        controller.SetTarget(actor.transform);
        yield return .48f;
        Require(Restored(tested),"Outside a crown: original alpha.");
        Move(inside);
        yield return .36f;
        Require(ColorOf(tested).a<=initial[tested].a*.205f,"Actor enters a crown: it fades.");
        Move(overlap);
        yield return .53f;
        var layers=At(overlap,.08f);
        float combined=1-layers.Aggregate(1f,(a,c)=>a*(1-ColorOf(c).a));
        Require(layers.All(c=>ColorOf(c).a<=initial[c].a*.205f)&&combined<=.302f,
            $"{layers.Count} overlapping crowns fade together, combined opacity {combined:F3}.");
        Move(outside);
        yield return .55f;
        Require(crowns.All(Restored),"After leaving: original colors restored.");

        var trunk=GameObject.Find("Forest_TrunkColliders").GetComponentsInChildren<CircleCollider2D>()
            .Where(c=>c.radius>.80f&&At(c.transform.position,.08f).Count>0&&Clear((Vector2)c.transform.position+Vector2.left*(c.radius+1f)))
            .OrderBy(c=>Vector2.Distance(c.transform.position,inside)).First();
        Vector2 center=trunk.transform.position;
        Move(center+Vector2.left*(trunk.radius+1f));
        body.linearVelocity=Vector2.right*3.7f;
        yield return .68f;
        float clearance=Vector2.Distance(body.position,center)-trunk.radius;
        var around=At(body.position,.08f);
        Require(clearance>=.17f&&clearance<=.30f&&body.position.x<center.x&&
                around.Any(c=>ColorOf(c).a<initial[c].a*.23f),
            $"Dynamic actor blocked at a trunk under a faded crown, clearance {clearance:F2}.");
        Require(Physics2D.CircleCast(new Vector2(-78.5f,-60.85f),.22f,Vector2.down,1.4f,LayerMask.GetMask("Map")).collider is CompositeCollider2D,
            "House wall blocks the physics sweep.");
        Require(Physics2D.CircleCast(new Vector2(73,-33),.22f,Vector2.right,28f,LayerMask.GetMask("Water")).collider is PolygonCollider2D,
            "Sea polygon blocks the physics sweep.");
        controller.ClearTarget(actor.transform);
        yield return .53f;
        Require(crowns.All(Restored),"Removing the target restores all crowns.");
    }

    private static void Move(Vector2 p)
    {
        body.linearVelocity=Vector2.zero;
        body.position=p;
        actor.transform.position=p;
        Physics2D.SyncTransforms();
    }

    private static Color ColorOf(CanopyFadeController.Crown c)=>c.Renderer?c.Renderer.color:c.Tilemap.GetColor(c.Cell);
    private static bool Restored(CanopyFadeController.Crown c)=>((Vector4)(ColorOf(c)-initial[c])).sqrMagnitude<.00003f;
    private static bool Clear(Vector2 p)=>!Physics2D.OverlapCircle(p,.25f,ObstacleMask);
    private static void Require(bool pass,string text)
    {
        Results.Add((pass?"PASS ":"FAIL ")+text);
        if(!pass)failures++;
    }

    private static Vector2 Find(Vector2 center,float radius,Func<Vector2,bool> predicate)
    {
        for(float r=0;r<=radius;r+=.48f)
        {
            int count=Mathf.Max(1,Mathf.CeilToInt(r*6.28f/.48f));
            for(int i=0;i<count;i++)
            {
                float a=i*6.28318f/count;
                Vector2 p=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                if(Clear(p)&&predicate(p))return p;
            }
        }
        throw new InvalidOperationException("Could not find a smoke check location near "+center);
    }

    private static List<CanopyFadeController.Crown> At(Vector2 p,float padding)
    {
        var output=new List<CanopyFadeController.Crown>();
        var key=new Vector2Int(Mathf.FloorToInt(p.x/8),Mathf.FloorToInt(p.y/8));
        if(!(grid[key] is IList items))return output;
        foreach(var entry in items)
        {
            var type=entry.GetType();
            if((bool)type.GetMethod("Covers",Flags).Invoke(entry,new object[]{p,padding}))
                output.Add((CanopyFadeController.Crown)type.GetField("crown",Flags).GetValue(entry));
        }
        return output;
    }
}
