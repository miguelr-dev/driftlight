using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.PrimitiveType;

namespace Driftlight.EditorTools
{
    public static partial class DriftlightBuilder
    {
        [MenuItem("DRIFTLIGHT/Rebuild Cinder and Source (overwrites both)", priority = 12)]
        public static void BuildFinalLevels()
        {
            if (!Confirm("Cinder and Source")) return;
            BuildCinder();
            BuildSource();
            AssetDatabase.SaveAssets();
        }

        static Material Existing(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/{name}.mat");

        static void BuildCinder()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var world = new GameObject("Caldera").transform;
            var sky = LatLongTexture(1024, 512, d =>
            {
                float smoke = ProceduralNoise.Fbm(Vector3.Scale(d, new Vector3(4, 12, 4)), 5, 91);
                return Color.Lerp(new Color(0.84f, 0.19f, 0.06f), new Color(0.036f, 0.015f, 0.063f),
                    Mathf.Clamp01(d.y * 1.65f + smoke * 0.65f));
            });
            RenderSettings.skybox = PanoramicSkybox("Cinder Sky", SaveTexture(sky, "Cinder Sky", wrapV: TextureWrapMode.Clamp), 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.81f, 0.37f, 0.19f);
            RenderSettings.fogDensity = 0.009f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.54f, 0.39f, 0.55f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.18f, 0.23f);
            RenderSettings.ambientGroundColor = new Color(0.98f, 0.32f, 0.14f);
            Sun(new Vector3(-0.6f, 0.55f, 0.5f).normalized, new Color(1, 0.65f, 0.4f), 2f);
            GlobalVolume(AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{SettingsDir}/Space Post Processing.asset"));

            var rock = Existing("Asteroid Dark");
            var metal = Lit("Forged Bronze", new Color(0.32f, 0.205f, 0.16f), 0.44f, 0.57f);
            var guide = Unlit("Landing Light", new Color(0.12f, 2f, 2.4f));
            var ember = Unlit("Forge Heat", new Color(3.8f, 0.62f, 0.05f));
            Part("Molten sea", PrimitiveType.Plane, world, new Vector3(0, -1.25f, 80), Vector3.zero, Vector3.one * 140, MaterialAsset("Lava", "Driftlight/Caldera"));

            var random = new System.Random(881);
            for (int i = 0; i < 155; i++)
            {
                float x = (i % 2 == 0 ? 1 : -1) * random.Next(26, 128);
                float height = Mathf.Abs(x) * (0.12f + 0.65f * (float)random.NextDouble());
                var p = new Vector3(x, -4, random.Next(-90, 395));
                var tower = Part("Smelter", Cube, world, p, new Vector3(0, random.Next(90), 0),
                    new Vector3(random.Next(6, 18), height * 2, random.Next(6, 18)), rock);
                if (i % 3 == 0)
                    Part("Vent", Cube, tower.transform, Vector3.up * 0.43f, Vector3.zero, new Vector3(1.02f, 0.016f, 1.02f), ember);
            }

            float[] offsets = { 0, 0, 7, 4, -5, -8, 0, 0, -7, -2, 8, 4, -3, 0 };
            var pads = new Transform[offsets.Length];
            for (int i = 0; i < pads.Length; i++)
            {
                var pad = Empty($"Forge {i}", world, new Vector3(offsets[i], 0, i * 23)).transform;
                pads[i] = pad;
                // Unity cylinders default to capsule colliders, which bulge above a wide deck.
                var deck = Part("Basalt", Cylinder, pad, Vector3.down * 2.5f, Vector3.zero, new Vector3(16, 2.5f, 16), rock);
                deck.AddComponent<MeshCollider>().sharedMesh = deck.GetComponent<MeshFilter>().sharedMesh;
                Part("Rim", Cylinder, pad, Vector3.down * 0.32f, Vector3.zero, new Vector3(16.1f, 0.08f, 16.1f), guide);
                Part("Inlay", Cylinder, pad, Vector3.up * 0.01f, Vector3.zero, new Vector3(12, 0.01f, 12), metal);
                Part("Deck", Cylinder, pad, Vector3.up * 0.02f, Vector3.zero, new Vector3(11.5f, 0.01f, 11.5f), rock);
                foreach (int side in new[] { -1, 1 })
                {
                    var post = new Vector3(side * 6.7f, 0, 0);
                    Part("Gate", Cube, pad, post + Vector3.up * 2, Vector3.zero, new Vector3(0.9f, 5, 1.4f), metal);
                    Part("Beacon", Cube, pad, post + Vector3.up * 4.2f, Vector3.zero, new Vector3(0.94f, 0.24f, 1.44f), guide);
                    if (i + 1 == pads.Length) continue;
                    var bearing = Quaternion.LookRotation(new Vector3(offsets[i+1] - offsets[i], 0, 23));
                    for (int j = 0; j < 3; j++)
                        Part("Chevron", Cube, pad, bearing * new Vector3(side * 0.42f, 0.046f, 3.8f + j),
                            bearing.eulerAngles + Vector3.up * (-side * 36), new Vector3(0.15f, 0.03f, 1.54f), guide);
                }
            }
            var end = pads[pads.Length-1].position;
            BuildFragment(world, end);
            // Forge arches echo the Warden's radial silhouette at the final landing.
            for (int i = 0; i < pads.Length; i++)
            {
                if (i % 3 != 2 && i != pads.Length - 1) continue;
                for (int j = -5; j <= 5; j++)
                {
                    var turn = Quaternion.Euler(0,0,j*15f);
                    Part("Forge arch", Cube, pads[i], turn*Vector3.up*9f, turn.eulerAngles, new Vector3(2.18f,1.05f,1.6f), metal);
                    Part("Arch filament", Cube, pads[i], turn*Vector3.up*8.5f, turn.eulerAngles, new Vector3(1.9f,.14f,1.72f), ember);
                }
            }
            var fragment = Object.FindAnyObjectByType<SignalFragment>();
            fragment.fragmentTitle = "SIGNAL FRAGMENT 2 / 3";
            fragment.loreText = "Forge log, final entry. The Warden is awake. We built it to keep us safe, and now it turns its guns on the sky, as if it could shoot down a song. The others are already walking into the light. I can hear it too. I have put my little one in the last courier and set it to drift, far from here, where the song cannot reach. Forgive me. Someone has to remember us from the outside.";
            fragment.afterObjective = "Follow the signal to its source.";
            BuildFootPlayer((x,z) => 0, end);
            Object.FindAnyObjectByType<PlayerFootController>().jetpack = true;
            var sparks = GameObject.Find("Spores").GetComponent<ParticleSystem>().main;
            sparks.startColor = new ParticleSystem.MinMaxGradient(new Color(1, 0.16f, 0.02f), new Color(1, 0.68f, 0.16f));
            var systems = new GameObject("Game Systems");
            systems.AddComponent<CursorLock>();
            systems.AddComponent<SurfaceGuide>().landings = pads;
            var arrival = systems.AddComponent<PlanetArrival>();
            arrival.planetName = "CINDER";
            arrival.subtitle = "Planet 2 of 2    /    The silent forge";
            arrival.objective = "Sprint to the rim. Hold Space to fly between blue gates.";
            new GameObject("HUD").AddComponent<Hud>();
            SaveScene(scene, ScenesDir + "/Cinder.unity", 2);
        }

        static void BuildSource()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = Existing("Space Skybox");
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.37f, 0.58f);
            Sun(new Vector3(-1, 1, -1).normalized, new Color(1, 0.8f, 0.67f), 2f);
            var star = Empty("The Source", null, new Vector3(1430, 770, 5100)).transform;
            Part("Photosphere", Sphere, star, Vector3.zero, Vector3.zero, Vector3.one * 1430, Existing("Star Surface"));
            Part("Corona", Quad, star, Vector3.zero, Vector3.zero, Vector3.one * 6800, Existing("Star Corona")).AddComponent<Billboard>();
            BuildStarfield(GalaxyBandNormal);
            var ship = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/Player Ship.prefab"));
            Object.DestroyImmediate(ship.GetComponent<WarpDrive>());
            var cam = MainCamera(new Vector3(0, 3.4f, -13), Quaternion.identity, 12000f);
            cam.gameObject.AddComponent<ChaseCamera>().target = ship.GetComponent<ShipController>();
            BuildSpaceDust(cam.transform);
            GlobalVolume(AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{SettingsDir}/Space Post Processing.asset"));
            new GameObject("HUD").AddComponent<Hud>();
            var systems = new GameObject("Game Systems");
            systems.AddComponent<CursorLock>();
            var fight = systems.AddComponent<WardenEncounter>();
            fight.sun = star;
            fight.message = "If you can hear this, you came back. I am sorry I sent you away. I was afraid, and I wanted you to have a whole life before you had to choose. We are not gone, little one. We are the light that drifts between these worlds. The Warden kept everyone out to protect us. You were the only one it could not stop. You don't have to stay. You only had to know who you are. Welcome home.";

            var boss = new GameObject("The Warden");
            boss.transform.SetPositionAndRotation(new Vector3(0, 0, 225), Quaternion.Euler(0,180,0));
            boss.AddComponent<SphereCollider>().radius = 11;
            boss.AddComponent<Health>().maxHull = 630;
            var shell = Existing("Ship Dark");
            var light = Unlit("Warden Iris", new Color(4, 0.17f, 0.06f));
            var gold = Lit("Warden Plating", new Color(0.78f, 0.46f, 0.22f), 0.52f, 0.64f);
            var core = Empty("Core", boss.transform, Vector3.zero).transform;
            Part("Housing", Sphere, core, Vector3.zero, Vector3.zero, Vector3.one * 19, shell);
            Part("Iris", Sphere, core, Vector3.forward * 6, Vector3.zero, Vector3.one * 10, light);
            Part("Pupil", Sphere, core, Vector3.forward * 9, Vector3.zero, Vector3.one * 5, shell);
            var blaster = boss.AddComponent<Blaster>();
            blaster.projectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/Enemy Bolt.prefab").GetComponent<Projectile>();
            blaster.team = Team.Enemy;
            blaster.fireRate = 4;
            blaster.muzzles = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var ring = Empty("Crown", core, Vector3.zero);
                var spin = ring.AddComponent<Rotator>();
                spin.degreesPerSecond = Vector3.forward * (i == 0 ? 32 : 96);
                if (i == 0) fight.crown = spin;
                else { fight.secondRing = ring; ring.SetActive(false); }
                for (int j = 0; j < 12; j++)
                {
                    var blade = Empty("Vane", ring.transform, Vector3.zero).transform;
                    blade.localRotation = Quaternion.Euler(0, 0, 30*j);
                    Part("Plate", Cube, blade, new Vector3(0, 12+i*6, -2*i), new Vector3(25, 0, 12), new Vector3(3, 8, 3), gold);
                    Part("Channel", Cube, blade, new Vector3(0, 12+i*6, 2-2*i), new Vector3(25, 0, 12), new Vector3(0.8f, 7, 0.6f), light);
                }
                blaster.muzzles[i] = Empty("Emitter", core, new Vector3(i == 0 ? -6 : 6, 0, 11)).transform;
            }
            var guardian = boss.AddComponent<EnemyDrone>();
            guardian.visual = core;
            guardian.blaster = blaster;
            guardian.speed = 28f;
            guardian.preferredDistance = 125;
            guardian.fireRange = 230;
            guardian.explosionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/Big Explosion.prefab");
            fight.warden = guardian;
            SaveScene(scene, ScenesDir + "/Source.unity", 3);
        }
    }
}
