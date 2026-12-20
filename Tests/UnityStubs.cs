
// Minimal UnityEngine API stubs for headless compile verification only.
// Not shipped in the Unity project; Unity provides the real API.
using System;
using System.Collections.Generic;
namespace UnityEngine
{
    public struct Vector2 { public float x,y; public Vector2(float x,float y){this.x=x;this.y=y;}
        public float magnitude=> (float)Math.Sqrt(x*x+y*y);
        public Vector2 normalized { get { float m=magnitude; return m==0?new Vector2(0,0):new Vector2(x/m,y/m);} }
        public static Vector2 zero=>new Vector2(0,0);
        public static Vector2 operator+(Vector2 a,Vector2 b)=>new Vector2(a.x+b.x,a.y+b.y);
        public static Vector2 operator*(Vector2 a,float s)=>new Vector2(a.x*s,a.y*s); }
    public struct Vector3 { public float x,y,z; public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public float magnitude=> (float)Math.Sqrt(x*x+y*y+z*z);
        public Vector3 normalized { get { float m=magnitude; return m==0?new Vector3(0,0,0):new Vector3(x/m,y/m,z/m);} }
        public static Vector3 zero=>new Vector3(0,0,0); public static Vector3 up=>new Vector3(0,1,0);
        public static Vector3 one=>new Vector3(1,1,1);
        public static Vector3 operator+(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator-(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator*(Vector3 a,float s)=>new Vector3(a.x*s,a.y*s,a.z*s);
        public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude; }
    public struct Color { public float r,g,b,a; public Color(float r,float g,float b){this.r=r;this.g=g;this.b=b;a=1;}
        public static Color white=>new Color(1,1,1); }
    public struct Quaternion { public static Quaternion Euler(float x,float y,float z)=>new Quaternion();
        public static Quaternion LookRotation(Vector3 f,Vector3 u)=>new Quaternion(); }
    public struct Rect { public float x,y,width,height; public Rect(float x,float y,float w,float h){this.x=x;this.y=y;width=w;height=h;}
        public float xMax=>x+width; public float yMax=>y+height;
        public Vector2 center=>new Vector2(x+width/2,y+height/2);
        public bool Contains(Vector2 p)=>p.x>=x&&p.x<=xMax&&p.y>=y&&p.y<=yMax; }
    public static class Mathf { public const float Rad2Deg=57.29578f;
        public static float Clamp(float v,float a,float b)=>Math.Max(a,Math.Min(b,v));
        public static float Cos(float v)=>(float)Math.Cos(v); public static float Sin(float v)=>(float)Math.Sin(v);
        public static float Tan(float v)=>(float)Math.Tan(v); public static float Abs(float v)=>Math.Abs(v);
        public static float Max(float a,float b)=>Math.Max(a,b); public static float Min(float a,float b)=>Math.Min(a,b);
        public static int CeilToInt(float v)=>(int)Math.Ceiling(v); }
    public static class Random { private static readonly System.Random R=new System.Random(1);
        public static float Range(float a,float b)=>a+(float)R.NextDouble()*(b-a); }
    public static class Time { public static float deltaTime=>0.016f; public static float time=>0f; }
    public static class Screen { public static int width=>1280; public static int height=>720; }
    public enum PrimitiveType { Cube,Sphere,Capsule,Cylinder }
    public enum LightType { Directional }
    public enum KeyCode { W,A,S,D,Q,E,R,Space,UpArrow,DownArrow,LeftArrow,RightArrow,LeftShift }
    public enum TouchPhase { Began,Moved,Stationary,Ended,Canceled }
    public struct Touch { public int fingerId; public Vector2 position; public TouchPhase phase; }
    public struct Ray { }
    public struct RaycastHit { public Collider collider; }
    public static class Physics { public static bool Raycast(Ray r,out RaycastHit h,float d){h=new RaycastHit();return false;} }
    public static class Input { public static Vector2 mousePosition=>Vector2.zero;
        public static int touchCount=>0; public static Touch GetTouch(int i)=>new Touch();
        public static bool GetMouseButtonDown(int i)=>false; public static bool GetMouseButton(int i)=>false;
        public static bool GetKey(KeyCode k)=>false; public static bool GetKeyDown(KeyCode k)=>false;
        public static float GetAxis(string s)=>0f; }
    public class Object { public string name;
        public static void Destroy(Object o){} }
    public class Component : Object { public GameObject gameObject; public Transform transform=>gameObject?.transform;
        public T GetComponent<T>() where T:class => gameObject?.GetComponent<T>(); }
    public class Behaviour : Component { }
    public class MonoBehaviour : Behaviour { }
    public sealed class Transform : Component { public Vector3 localPosition,localScale,position;
        public Quaternion rotation; public void SetParent(Transform p,bool w){}
        public Vector3 TransformPoint(Vector3 p)=>p; }
    public sealed class GameObject : Object { public string tag; private readonly List<Component> comps=new List<Component>();
        public Transform transform; public GameObject(string n){name=n;transform=new Transform{gameObject=this};comps.Add(transform);}
        public T AddComponent<T>() where T:Component,new(){var c=new T{gameObject=this};comps.Add(c);return c;}
        public T GetComponent<T>() where T:class { foreach(var c in comps) if(c is T t) return t; return null; }
        public void SetActive(bool v){}
        public static GameObject CreatePrimitive(PrimitiveType t){var g=new GameObject(t.ToString());
            g.AddComponent<MeshRenderer>(); g.AddComponent<BoxCollider>(); return g;} }
    public class Renderer : Component { public Material material; }
    public sealed class MeshRenderer : Renderer { }
    public class Collider : Component { }
    public sealed class BoxCollider : Collider { public Vector3 center,size; }
    public sealed class CapsuleCollider : Collider { public Vector3 center; public float radius,height; }
    public sealed class Material : Object { public Color color; public Material(Shader s){} }
    public sealed class Shader : Object { public static Shader Find(string n)=>new Shader(); }
    public static class ColorUtility { public static bool TryParseHtmlString(string h,out Color c){c=Color.white;return true;} }
    public sealed class Camera : Behaviour { public static Camera main; public float fieldOfView;
        public Ray ScreenPointToRay(Vector2 p)=>new Ray(); }
    public sealed class AudioListener : Behaviour { }
    public sealed class Light : Behaviour { public LightType type; public float intensity; }
    public static class RenderSettings { public static Color ambientLight; }
    public sealed class GUIStyle { public GUIStyle(GUIStyle s){} public int fontSize; public bool wordWrap; }
    public sealed class GUISkin { public GUIStyle label=new GUIStyle(null); public GUIStyle button=new GUIStyle(null); }
    public static class GUI { public static GUISkin skin=new GUISkin(); public static Color color;
        public static void Label(Rect r,string s,GUIStyle st=null){}
        public static bool Button(Rect r,string s,GUIStyle st=null)=>false;
        public static void Box(Rect r,string s){} }
}
