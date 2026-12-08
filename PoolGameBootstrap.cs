using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class PoolGameBootstrap : MonoBehaviour
{
    const float TABLE_X = 2.25f, TABLE_Z = 1.125f, BALL_R = 0.105f;
    readonly List<GameObject> balls = new List<GameObject>();
    GameObject cueBall, cueStick;
    Camera cam;
    Text info;
    Vector2 dragStart, dragNow;
    bool dragging, shotInProgress;
    int currentPlayer = 1;
    int solidsPocketed, stripesPocketed;
    Material felt, wood, white, black, red, yellow, blue, purple, orange, green, maroon;

    void Start() { BuildGame(); }

    Material Mat(string name, Color c, float metallic=0f, float smooth=.35f) {
        var m = new Material(Shader.Find("Standard"));
        m.name=name; m.color=c; m.SetFloat("_Metallic",metallic); m.SetFloat("_Glossiness",smooth); return m;
    }
    GameObject Cube(string n, Vector3 p, Vector3 s, Material m) {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=n; g.transform.position=p; g.transform.localScale=s;
        g.GetComponent<Renderer>().material=m; return g;
    }
    void BuildGame() {
        felt=Mat("Tournament green",new Color(.035f,.32f,.16f));
        wood=Mat("Polished walnut",new Color(.22f,.085f,.035f),.15f);
        white=Mat("Cue ball",Color.white,.05f,.8f); black=Mat("Eight ball",new Color(.012f,.012f,.018f),.1f,.7f);
        red=Mat("Red",new Color(.8f,.025f,.02f),.05f,.65f); yellow=Mat("Yellow",new Color(1f,.72f,.025f),.05f,.65f);
        blue=Mat("Blue",new Color(.02f,.15f,.8f)); purple=Mat("Purple",new Color(.38f,.04f,.65f));
        orange=Mat("Orange",new Color(1f,.28f,.015f)); green=Mat("Green",new Color(.02f,.48f,.12f));
        maroon=Mat("Maroon",new Color(.42f,.025f,.07f));
        cam=new GameObject("Main Camera").AddComponent<Camera>();
        cam.transform.position=new Vector3(0,5.7f,-4.4f); cam.transform.rotation=Quaternion.Euler(48,0,0);
        cam.fieldOfView=48; cam.tag="MainCamera"; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.035f,.045f,.055f);
        new GameObject("Directional Light").AddComponent<Light>().intensity=1.25f;
        var light=GameObject.Find("Directional Light").GetComponent<Light>(); light.type=LightType.Directional; light.transform.rotation=Quaternion.Euler(50,-30,0);
        Cube("Table base",new Vector3(0,-.22f,0),new Vector3(5.2f,.42f,2.95f),wood);
        Cube("Playing cloth",new Vector3(0,.015f,0),new Vector3(4.5f,.12f,2.25f),felt);
        // Rails with gaps approximated by six pocket cut-outs.
        Cube("Long rail north",new Vector3(0,.13f,1.22f),new Vector3(5.1f,.25f,.22f),wood);
        Cube("Long rail south",new Vector3(0,.13f,-1.22f),new Vector3(5.1f,.25f,.22f),wood);
        Cube("Short rail west",new Vector3(-2.48f,.13f,0),new Vector3(.22f,.25f,2.25f),wood);
        Cube("Short rail east",new Vector3(2.48f,.13f,0),new Vector3(.22f,.25f,2.25f),wood);
        // Side and corner pocket wells; trigger volumes catch balls.
        float[,] holes={{-2.25f,-1.125f},{0,-1.125f},{2.25f,-1.125f},{-2.25f,1.125f},{0,1.125f},{2.25f,1.125f}};
        for(int i=0;i<6;i++){
            var h=GameObject.CreatePrimitive(PrimitiveType.Cylinder); h.name="Pocket"; h.transform.position=new Vector3(holes[i,0],-.015f,holes[i,1]); h.transform.localScale=new Vector3(.25f,.025f,.25f); h.GetComponent<Renderer>().material=Mat("Pocket black",Color.black);
            var t=new GameObject("Pocket trigger"); t.transform.position=new Vector3(holes[i,0],-.04f,holes[i,1]); var c=t.AddComponent<SphereCollider>(); c.isTrigger=true; c.radius=.17f; t.AddComponent<PocketTrigger>();
        }
        cueBall=MakeBall("Cue Ball",new Vector3(-1.25f,.15f,0),white,0);
        Material[] rack={yellow,blue,red,purple,orange,green,maroon,red,yellow,blue,purple,orange,green,maroon,black};
        int k=0;
        for(int row=0;row<5;row++) for(int col=0;col<=row;col++){
            float x=.8f+row*.19f, z=(col-row*.5f)*.22f;
            MakeBall("Object Ball "+(k+1),new Vector3(x,.15f,z),rack[k],k+1); k++;
        }
        CreateUI();
        CreateCueVisual();
        UpdateInfo("玩家 1：拖动屏幕瞄准，松开击球。");
    }
    GameObject MakeBall(string n,Vector3 p,Material m,int number){
        var b=GameObject.CreatePrimitive(PrimitiveType.Sphere); b.name=n; b.transform.position=p; b.transform.localScale=Vector3.one*(BALL_R*2);
        b.GetComponent<Renderer>().material=m; var rb=b.AddComponent<Rigidbody>(); rb.mass=.17f; rb.drag=.18f; rb.angularDrag=.08f; rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        rb.constraints=RigidbodyConstraints.FreezePositionY|RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
        var data=b.AddComponent<PoolBall>(); data.number=number; balls.Add(b); return b;
    }
    void CreateCueVisual(){ cueStick=GameObject.CreatePrimitive(PrimitiveType.Cylinder); cueStick.name="Cue stick"; cueStick.transform.localScale=new Vector3(.025f,.9f,.025f); cueStick.GetComponent<Renderer>().material=wood; }
    void CreateUI(){
        var canvasGO=new GameObject("Game UI"); var canvas=canvasGO.AddComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; canvasGO.AddComponent<GraphicRaycaster>();
        var panel=new GameObject("Top panel"); panel.transform.SetParent(canvas.transform,false); var img=panel.AddComponent<Image>(); img.color=new Color(0,0,0,.55f);
        var rt=panel.GetComponent<RectTransform>(); rt.anchorMin=new Vector2(0,1); rt.anchorMax=new Vector2(1,1); rt.pivot=new Vector2(.5f,1); rt.sizeDelta=new Vector2(0,100);
        var textGO=new GameObject("Status"); textGO.transform.SetParent(panel.transform,false); info=textGO.AddComponent<Text>(); info.font=Resources.GetBuiltinResource<Font>("Arial.ttf"); info.fontSize=25; info.alignment=TextAnchor.MiddleCenter; info.color=Color.white;
        var tr=textGO.GetComponent<RectTransform>(); tr.anchorMin=Vector2.zero; tr.anchorMax=Vector2.one; tr.offsetMin=new Vector2(10,5); tr.offsetMax=new Vector2(-10,-5);
        var btnGO=new GameObject("Reset Button"); btnGO.transform.SetParent(canvas.transform,false); var bi=btnGO.AddComponent<Image>(); bi.color=new Color(.12f,.35f,.65f,.95f);
        var br=btnGO.GetComponent<RectTransform>(); br.anchorMin=new Vector2(1,0); br.anchorMax=new Vector2(1,0); br.pivot=new Vector2(1,0); br.anchoredPosition=new Vector2(-18,18); br.sizeDelta=new Vector2(150,58);
        var bt=new GameObject("Label"); bt.transform.SetParent(btnGO.transform,false); var tx=bt.AddComponent<Text>(); tx.font=Resources.GetBuiltinResource<Font>("Arial.ttf"); tx.text="重新开局"; tx.fontSize=22; tx.alignment=TextAnchor.MiddleCenter; tx.color=Color.white; var btr=bt.GetComponent<RectTransform>(); btr.anchorMin=Vector2.zero;btr.anchorMax=Vector2.one;btr.offsetMin=Vector2.zero;btr.offsetMax=Vector2.zero;
        var button=btnGO.AddComponent<Button>(); button.onClick.AddListener(ResetGame);
    }
    void Update(){
        if(cueBall==null)return;
        UpdateCue();
        if(Input.touchCount>0){
            var t=Input.GetTouch(0);
            if(t.phase==TouchPhase.Began && t.position.y<Screen.height*.82f){dragging=true;dragStart=t.position;dragNow=t.position;}
            if(dragging && (t.phase==TouchPhase.Moved||t.phase==TouchPhase.Stationary))dragNow=t.position;
            if(dragging && (t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)){dragNow=t.position;Shoot();dragging=false;}
        } else {
            if(Input.GetMouseButtonDown(0)){dragging=true;dragStart=Input.mousePosition;dragNow=dragStart;}
            if(dragging && Input.GetMouseButton(0))dragNow=Input.mousePosition;
            if(dragging && Input.GetMouseButtonUp(0)){dragNow=Input.mousePosition;Shoot();dragging=false;}
        }
    }
    void UpdateCue(){
        if(cueStick==null||cueBall==null)return;
        Vector3 dir=Vector3.right;
        if(dragging){Vector2 d=dragStart-dragNow; dir=new Vector3(d.x,0,d.y).normalized;}
        else dir=Vector3.right;
        cueStick.transform.position=cueBall.transform.position-dir*.48f+Vector3.up*.05f;
        cueStick.transform.rotation=Quaternion.FromToRotation(Vector3.up,dir);
    }
    void Shoot(){
        if(shotInProgress)return;
        Vector2 delta=dragStart-dragNow; Vector3 dir=new Vector3(delta.x,0,delta.y);
        if(dir.sqrMagnitude<100f)dir=Vector3.right;
        dir.Normalize(); float power=Mathf.Clamp(delta.magnitude/180f,0.25f,5.5f);
        cueBall.GetComponent<Rigidbody>().AddForce(dir*power*2.2f,ForceMode.Impulse);
        shotInProgress=true; Invoke(nameof(EndShot),2.2f);
    }
    void EndShot(){shotInProgress=false; currentPlayer=3-currentPlayer; UpdateInfo("玩家 "+currentPlayer+"：拖动屏幕瞄准，松开击球。");}
    void UpdateInfo(string s){if(info!=null)info.text=s+"   已进球："+(solidsPocketed+stripesPocketed);}
    public void Pocket(GameObject ball){
        if(ball==null)return; var d=ball.GetComponent<PoolBall>(); if(d!=null && d.number!=0){if(d.number==8)UpdateInfo("8号球入袋！本局结束。"); else if(d.number<=7)solidsPocketed++; else stripesPocketed++;}
        if(ball==cueBall){ball.transform.position=new Vector3(-1.25f,.15f,0); var rb=ball.GetComponent<Rigidbody>();rb.velocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
        else {balls.Remove(ball);Destroy(ball);}
    }
    void ResetGame(){UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);}
}
public class PoolBall:MonoBehaviour{public int number;}
public class PocketTrigger:MonoBehaviour{
    void OnTriggerEnter(Collider other){var b=other.GetComponent<PoolBall>(); if(b!=null){var game=FindObjectOfType<PoolGameBootstrap>();if(game!=null)game.Pocket(other.gameObject);}}
}
