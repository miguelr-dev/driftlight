using UnityEngine;

namespace Driftlight
{
    // The shared flight scene supplies physics and lighting. Each orbit has its own spatial layout.
    public sealed class OrbitField : MonoBehaviour
    {
        static readonly Color[] Sun = { new Color(1,.89f,.74f), new Color(.53f,.83f,1), new Color(1,.48f,.23f), new Color(.78f,.55f,1) };
        static readonly Vector3[] Centers = { new Vector3(1950,955,4300), new Vector3(-1610,540,4420), new Vector3(1370,-780,4180), new Vector3(-1560,-320,4360) };
        Material surface, rings, sky;
        Transform world;
        Material steel, lamp;

        public void Build(int sector)
        {
            world = GameObject.Find("World").transform;
            var globe = world.Find("Verdance");
            var distant = new GameObject("Orbital sky").transform;
            distant.gameObject.AddComponent<FollowCamera>();
            globe.SetParent(distant,false);
            globe.localPosition = Centers[sector];
            globe.localScale = Vector3.one * (1.28f + sector*.14f);
            globe.name = GameState.Names[sector];
            globe.Find("Atmosphere").gameObject.SetActive(false);
            var shader = Resources.Load<Shader>("Orbit");
            surface = new Material(shader);
            surface.SetFloat("_World",sector);
            globe.Find("Surface").GetComponent<Renderer>().sharedMaterial = surface;
            var moon = world.Find("Moon");
            moon.SetParent(distant,false);
            moon.localPosition = new Vector3(-Centers[sector].x*.75f, -360, 3300);
            moon.localScale *= sector+1;
            var star = world.Find("Dead Star");
            star.SetParent(distant,false);
            star.localScale = Vector3.one * .62f;
            star.localPosition = Quaternion.Euler(0,sector*77,0)*star.localPosition;
            var sun = GameObject.Find("Sun Light").GetComponent<Light>();
            sun.color = Sun[sector];
            RenderSettings.ambientSkyColor = Sun[sector]*.43f;
            RenderSettings.ambientEquatorColor = Sun[sector]*.25f;
            sky = new Material(RenderSettings.skybox);
            sky.SetFloat("_Rotation",sector*81);
            sky.SetColor("_Tint",Sun[sector]*.56f);
            RenderSettings.skybox = sky;
            var relay = world.Find("Signal Relay");
            relay.gameObject.SetActive(sector == 0);
            var ship = ShipController.Player.visual;
            steel = ship.Find("Dorsal Fin").GetComponent<Renderer>().sharedMaterial;
            lamp = ship.Find("Left Engine Glow").GetComponent<Renderer>().sharedMaterial;
            var rocks = world.Find("Asteroid Field");
            var random = new System.Random(77 + sector);
            float R() => (float)random.NextDouble();
            for (int i=0; i<rocks.childCount; i++)
            {
                var rock = rocks.GetChild(i);
                float angle = 2*Mathf.PI*R();
                float r = 240 + R()*520;
                Vector3 pos = new Vector3(Mathf.Cos(angle)*r, (R()-.5f)*330, Mathf.Sin(angle)*r);
                if (sector == 0)
                {
                    if (i%3==0) rock.gameObject.SetActive(false);
                    else if (rock.position.magnitude < 170) rock.localPosition = pos;
                    continue;
                }
                if (sector == 1)
                {
                    pos.y = pos.x*.29f + (R()-.5f)*65;
                    rock.localScale = Vector3.Scale(rock.localScale,new Vector3(.8f,1.75f,.82f));
                    SignalFx.Tint(rock.GetComponent<Renderer>(),new Color(.26f,.73f,1));
                }
                if (sector == 2)
                {
                    pos.y = (i%2==0 ? 1 : -1)*(135+R()*120);
                    rock.gameObject.SetActive(i%3!=0);
                    SignalFx.Tint(rock.GetComponent<Renderer>(),new Color(.52f,.17f,.09f));
                }
                if (sector == 3)
                {
                    pos = Quaternion.Euler(0,0,65)*new Vector3(pos.x,(R()-.5f)*130,pos.z);
                    rock.gameObject.SetActive(i%2==0);
                    SignalFx.Tint(rock.GetComponent<Renderer>(),new Color(.31f,.17f,.47f));
                }
                rock.localPosition = pos;
            }
            if (sector == 1)
            {
                rings = new Material(shader);
                rings.SetFloat("_World",4);
                var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
                ring.transform.SetParent(globe,false);
                ring.transform.localScale = Vector3.one*3550;
                ring.transform.localRotation = Quaternion.Euler(83,0,0);
                ring.GetComponent<Collider>().enabled = false;
                ring.GetComponent<Renderer>().sharedMaterial = rings;
            }
            if (sector == 2) Foundry();
            if (sector == 3) Gates();
            Debug.Log($"[FLIGHT] Orbit {sector+1} frame={Time.frameCount} {globe.name} / {GameState.Sites[sector]}");
        }

        void Panel(Transform parent,Vector3 center,Vector3 size,Color tint,bool solid)
        {
            if (!solid) { SignalFx.Shape(parent,lamp,PrimitiveType.Cube,center,size,tint); return; }
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.transform.SetParent(parent,false);
            part.transform.localPosition = center;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = steel;
        }

        void Foundry()
        {
            for (int k=0;k<6;k++)
            {
                var dock = new GameObject("Smelting platform").transform;
                dock.SetParent(world,false);
                dock.rotation = Quaternion.Euler(0,k*60,0);
                dock.position = dock.forward*425 - Vector3.up*82;
                Panel(dock,Vector3.zero,new Vector3(184,16,55),Color.black,true);
                for(int i=-2;i<=2;i++)
                {
                    float h = 66+Mathf.Abs(i)*22;
                    var p = Vector3.right*(35*i);
                    Panel(dock,p+Vector3.up*h*.5f,new Vector3(18,h,22),Color.black,true);
                    for(int j=0;j<3;j++)
                        Panel(dock,p+Vector3.up*(h-8-j*6),new Vector3(18.5f,1.7f,22.5f),new Color(3.8f,.48f,.03f),false);
                }
            }
        }

        void Gates()
        {
            for(int k=0;k<5;k++)
            {
                var gate = new GameObject("Transit gate").transform;
                gate.SetParent(world,false);
                gate.rotation = Quaternion.Euler(0,k*72,13+k*11);
                gate.position = gate.forward*375 + Vector3.up*(k%2==0 ? 30 : -40);
                for(int i=0;i<24;i++)
                {
                    var arc = new GameObject("Arc").transform;
                    arc.SetParent(gate,false);
                    arc.localRotation = Quaternion.Euler(0,0,15*i);
                    Panel(arc,Vector3.up*95,new Vector3(24,14,17),Color.black,true);
                    Panel(arc,Vector3.up*88,new Vector3(23,2,18),i%4==0 ? Hud.Accent*2 : Hud.Violet*2,false);
                }
            }
        }

        void OnDestroy()
        {
            if (surface) Destroy(surface);
            if (rings) Destroy(rings);
            if (sky) Destroy(sky);
        }
    }
}
