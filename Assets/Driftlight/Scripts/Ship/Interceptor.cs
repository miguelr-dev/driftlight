using System.Collections.Generic;
using UnityEngine;

namespace Driftlight
{
    /// <summary>Faceted wing and tail panels anchored to the existing flight rig and exhausts.</summary>
    public sealed class Interceptor : MonoBehaviour
    {
        readonly List<Mesh> built = new List<Mesh>();

        public void Build(Transform model)
        {
            Material Skin(string name) => model.Find(name).GetComponent<Renderer>().sharedMaterial;
            var alloy = Skin("Fuselage");
            var accent = Skin("Left Wing Stripe");
            var dark = Skin("Dorsal Fin");
            model.Find("Dorsal Fin").gameObject.SetActive(false);
            model.Find("Canopy").localScale = new Vector3(.86f,.64f,2.2f);
            model.Find("Fuselage").localScale = new Vector3(1.24f,3.6f,.94f);
            foreach (int side in new[] {-1,1})
            {
                var name = side<0 ? "Left" : "Right";
                model.Find(name+" Wing").gameObject.SetActive(false);
                model.Find(name+" Wing Stripe").gameObject.SetActive(false);
                model.Find(name+" Nav Light").localPosition = new Vector3(side*4.32f,-.09f,-2.37f);
                Vector3 P(float x,float z,float y=0) => new Vector3(side*x,y,z);
                Panel(model,alloy,P(.35f,2.15f,.07f),P(4.4f,-2.12f,-.08f),P(4.25f,-2.83f,-.08f),P(.38f,-2.54f,.07f),Vector3.up*.14f);
                Panel(model,dark,P(.55f,1.82f,.21f),P(1.38f,.34f,.12f),P(1.25f,-3.05f,.16f),P(.57f,-3.3f,.26f),Vector3.up*.23f);
                Panel(model,accent,P(1.3f,1.26f,.13f),P(4.28f,-2.02f,.029f),P(4.18f,-2.3f,.029f),P(1.27f,.89f,.14f),Vector3.up*.02f);
                Panel(model,alloy,P(.77f,-1.36f,.19f),P(1.32f,-2.8f,1.48f),P(1.32f,-3.38f,1.48f),P(.87f,-3.16f,.18f),Vector3.right*.11f);
                Panel(model,accent,P(1.22f,-2.51f,1.23f),P(1.32f,-2.8f,1.49f),P(1.32f,-3.39f,1.49f),P(1.22f,-3.35f,1.23f),Vector3.right*.13f);
                Panel(model,dark,P(1.1f,-2.21f),P(2.56f,-3.18f),P(2.43f,-3.66f),P(1.05f,-3.19f),Vector3.up*.1f);
            }
        }

        void Panel(Transform parent, Material skin, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 thickness)
        {
            var obj = new GameObject("Airfoil",typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            var edge = new[] { a,b,c,d };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var center = (a+b+c+d)*.25f;
            void Quad(Vector3 p,Vector3 q,Vector3 r,Vector3 s)
            {
                int n=vertices.Count;
                if (Vector3.Dot(Vector3.Cross(q-p,r-p),p-center)<0) (q,s)=(s,q);
                vertices.AddRange(new[] {p,q,r,s});
                triangles.AddRange(new[] {n,n+1,n+2,n,n+2,n+3});
            }
            var t=thickness*.5f;
            Quad(a+t,b+t,c+t,d+t);
            Quad(a-t,b-t,c-t,d-t);
            for(int i=0;i<4;i++)
            {
                var p=edge[i]; var q=edge[(i+1)%4];
                Quad(p+t,p-t,q-t,q+t);
            }
            var mesh = new Mesh { name="Interceptor panel" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            built.Add(mesh);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial=skin;
        }

        void OnDestroy() { foreach (var mesh in built) Destroy(mesh); }
    }
}
