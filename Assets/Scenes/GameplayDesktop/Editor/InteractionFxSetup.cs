using System.Collections.Generic;
using System.IO;
using CyberWatch.Effects;
using CyberWatch.Environment;
using CyberWatch.Player;
using CyberWatch.Threat;
using CyberWatch.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CyberWatch.Effects.EditorTools
{
    /// <summary>
    /// Memasang INTERAKSI (raycast) dan PARTIKEL ke Gameplay_Desktop_Scene sekali jalan:
    ///  1. Membuat tekstur titik lembut, material, dan 5 prefab partikel di _Game/Prefabs/Effects.
    ///  2. Membuat volume interaksi (papan pengumuman, dispenser, loker, jam dinding, jendela).
    ///  3. Memasang PlayerInteractor + InteractPromptView.
    ///  4. Menaruh partikel (debu kantor, debu senter, uap kopi, kabut parkiran, gelembung dispenser)
    ///     dan menghubungkannya ke cahaya + Threat lewat ThreatParticles.
    /// Aman dijalankan ulang (objek hasil run sebelumnya diganti).
    /// Menu: CyberWatch > Setup Interaksi + Partikel (Gameplay).
    /// Letakkan file ini di Assets/Scenes/GameplayDesktop/Editor/.
    /// </summary>
    public static class InteractionFxSetup
    {
        private const string ScenePath = "Assets/Scenes/GameplayDesktop/Gameplay_Desktop_Scene.unity";
        private const string FxFolder = "Assets/_Game/Prefabs/Effects";
        private const string MatFolder = "Assets/_Game/Materials/Effects";
        private const string FontPath = "Assets/Asset_2D/Fonts/IBM_Plex_Mono/IBMPlexMono-Bold SDF.asset";

        // ---------- menu ----------

        [MenuItem("CyberWatch/Setup Interaksi + Partikel (Gameplay)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Interaksi + Partikel", "Hentikan Play dulu, lalu jalankan lagi.", "OK");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                EditorUtility.DisplayDialog("Interaksi + Partikel", "Scene tidak ditemukan:\n" + ScenePath, "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog("Interaksi + Partikel",
                    "Gameplay_Desktop_Scene akan ditambah objek Interactions, Interactor, dan Effects_Particles, " +
                    "serta prefab partikel baru.\nObjek lama tidak diubah.\n\nPastikan perubahan terakhirmu sudah di-commit. Lanjut?",
                    "Lanjut", "Batal"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            // ----- aset: tekstur, material, prefab partikel -----
            EnsureFolder(FxFolder);
            EnsureFolder(MatFolder);

            Texture2D soft = CreateSoftTexture();
            Material mat = MakeMaterial("M_FX_SoftAlpha", soft);

            GameObject dustPrefab = BuildDustMotes(mat);
            GameObject flashDustPrefab = BuildFlashlightDust(mat);
            GameObject steamPrefab = BuildCoffeeSteam(mat);
            GameObject mistPrefab = BuildGroundMist(mat);
            GameObject bubblesPrefab = BuildBubbles(mat);
            AssetDatabase.SaveAssets();

            // ----- scene -----
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "Interactions" || root.name == "Interactor" || root.name == "Effects_Particles")
                    Object.DestroyImmediate(root);
            }

            Dictionary<string, Transform> map = MapScene(scene);
            if (map.TryGetValue("FX_FlashlightDust", out Transform oldFlashDust))
                Object.DestroyImmediate(oldFlashDust.gameObject);
            map = MapScene(scene);

            var missing = new List<string>();

            // ----- interaksi -----
            var interactionsRoot = new GameObject("Interactions").transform;
            ParticleSystem bubbles = SpawnFx(bubblesPrefab, interactionsRoot, Vector3.zero);

            Vector3 boardPos = Pos(map, "NoticeBoard", new Vector3(3.98f, 1.6f, -0.6f), missing);
            Vector3 dispenserPos = Pos(map, "WaterDispenser", new Vector3(3.77f, 0.907f, 1.6f), missing);
            Vector3 clockPos = Pos(map, "WallClock", new Vector3(-3.97f, 2.1f, 0.67f), missing);
            Vector3 windowPos = Pos(map, "Window_Glass", new Vector3(0f, 1.7f, 3.1f), missing);
            Vector3 lockerPos = AveragePos(map,
                new[] { "Locker_Small_Bege", "Locker_Small_Grey", "Locker_Big_Bege", "Locker_Big_Grey" },
                new Vector3(-3.61f, 0.55f, 1.05f), missing);

            bubbles.transform.position = dispenserPos + new Vector3(-0.2f, 0.2f, 0f);

            MakeInteractable(interactionsRoot, "NoticeBoard", boardPos + new Vector3(-0.25f, 0f, 0f), new Vector3(0.9f, 1.3f, 1.5f),
                "[E]  BACA PAPAN PENGUMUMAN",
                new[]
                {
                    "TIPS KEAMANAN\nBank asli tidak pernah meminta kode OTP atau PIN lewat pesan.",
                    "TIPS KEAMANAN\nPeriksa ejaan domain pengirim. paypaI.com bukan paypal.com.",
                    "TIPS KEAMANAN\nPesan yang mendesak dan mengancam hampir selalu penipuan.",
                    "TIPS KEAMANAN\nArahkan kursor ke tautan sebelum mempercayainya.",
                    "TIPS KEAMANAN\nHadiah dan undian dadakan adalah umpan klasik.",
                },
                null, SimpleInteractable.Sfx.UiClick, null, 6f);

            MakeInteractable(interactionsRoot, "WaterDispenser", dispenserPos + new Vector3(-0.15f, 0.15f, 0f), new Vector3(0.9f, 1.5f, 0.9f),
                "[E]  MINUM AIR",
                new[]
                {
                    "Airnya dingin. Kepalamu sedikit lebih jernih.",
                    "Tetap waspada. Malam masih panjang.",
                },
                null, SimpleInteractable.Sfx.UiClick, bubbles, 3.5f);

            MakeInteractable(interactionsRoot, "Lockers", lockerPos + new Vector3(0.2f, 0.3f, 0f), new Vector3(0.9f, 1.9f, 1.8f),
                "[E]  PERIKSA LOKER",
                new[]
                {
                    "Terkunci.",
                    "Hanya ada bau debu dan kertas lama.",
                },
                null, SimpleInteractable.Sfx.UiClick, null, 3f);

            MakeInteractable(interactionsRoot, "WallClock", clockPos + new Vector3(0.25f, 0f, 0f), new Vector3(0.9f, 0.8f, 0.8f),
                "[E]  LIHAT JAM DINDING",
                new[]
                {
                    "Jam dinding berdetak pelan. Waktu terasa lambat malam ini.",
                },
                null, SimpleInteractable.Sfx.None, null, 3.5f);

            // Jendela: pesannya berubah mengikuti Threat (tanpa mengagetkan pemain).
            MakeInteractable(interactionsRoot, "Window", windowPos + new Vector3(0f, 0f, -0.2f), new Vector3(4.6f, 1.6f, 0.6f),
                "[E]  LIHAT KE LUAR",
                new[] { "Parkiran sepi." },
                new[]
                {
                    new StageDef(ThreatStage.Safe, "Parkiran sepi. Tidak ada siapa-siapa.", "Lampu jalan menyala tenang. Semuanya baik-baik saja."),
                    new StageDef(ThreatStage.Alert, "Lampu jalan di seberang berkedip sebentar.", "Rasanya ada yang bergerak di luar. Mungkin cuma angin."),
                    new StageDef(ThreatStage.Danger, "Ada seseorang berdiri di bawah lampu jalan. Diam. Menatap ke sini.", "Siluet itu masih di sana. Tidak bergerak."),
                    new StageDef(ThreatStage.Critical, "Ia sudah jauh lebih dekat dari tadi.", "Jangan berpaling terlalu lama."),
                    new StageDef(ThreatStage.Compromised, "..."),
                },
                SimpleInteractable.Sfx.None, null, 4.5f);

            // ----- pemain: raycast interaksi + HUD -----
            var interactorGo = new GameObject("Interactor");
            interactorGo.AddComponent<PlayerInteractor>();
            InteractPromptView view = interactorGo.AddComponent<InteractPromptView>();
            var viewSo = new SerializedObject(view);
            viewSo.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            viewSo.ApplyModifiedPropertiesWithoutUndo();

            // ----- partikel -----
            var fxRoot = new GameObject("Effects_Particles").transform;
            var entries = new List<EntryDef>();

            // 1. Debu kantor di bawah lampu plafon.
            Vector3 ceilingPos = Pos(map, "CeilingLight_Working", new Vector3(0f, 2.7f, 0.2f), missing);
            ParticleSystem dust = SpawnFx(dustPrefab, fxRoot, new Vector3(ceilingPos.x, 1.35f, ceilingPos.z));
            entries.Add(new EntryDef
            {
                name = "Debu kantor", system = dust, light = LightOf(map, "CeilingLight_Working", missing), rate = 10f,
                curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(50f, 1.4f), new Keyframe(100f, 2.2f))
            });

            // 2. Uap kopi di mug meja IT, hidup selama lampu meja menyala.
            Vector3 mugPos = Pos(map, "Mug_Main", new Vector3(0.5f, 0.861f, 2.25f), missing);
            ParticleSystem steam = SpawnFx(steamPrefab, fxRoot, mugPos + new Vector3(0f, 0.07f, 0f));
            entries.Add(new EntryDef
            {
                name = "Uap kopi", system = steam, light = LightOf(map, "DeskLamp_Main_Light", missing), rate = 7f,
                curve = AnimationCurve.Linear(0f, 1f, 100f, 1f)
            });

            // 3. Kabut rendah di parkiran, terlihat di bawah lampu jalan, makin tebal saat Threat naik.
            ParticleSystem mist = SpawnFx(mistPrefab, fxRoot, new Vector3(0f, 0.25f, 10f));
            entries.Add(new EntryDef
            {
                name = "Kabut parkiran", system = mist, light = LightOf(map, "Parking_SodiumLight", missing), rate = 2.5f,
                curve = new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(26f, 0.6f), new Keyframe(51f, 1f),
                                           new Keyframe(76f, 1.5f), new Keyframe(100f, 2f))
            });

            // 4. Debu di sinar senter (anak dari objek Flashlight, menyala hanya saat senter menyala).
            Flashlight flashlight = Object.FindFirstObjectByType<Flashlight>();
            if (flashlight != null)
            {
                ParticleSystem flashDust = SpawnFx(flashDustPrefab, flashlight.transform, Vector3.zero);
                flashDust.transform.localPosition = Vector3.zero;
                flashDust.transform.localRotation = Quaternion.identity;
                entries.Add(new EntryDef
                {
                    name = "Debu senter", system = flashDust, light = flashlight.GetComponent<Light>(), rate = 14f,
                    curve = AnimationCurve.Linear(0f, 1f, 100f, 1f)
                });
            }
            else
            {
                missing.Add("Flashlight (debu senter dilewati)");
            }

            var particles = fxRoot.gameObject.AddComponent<ThreatParticles>();
            var pso = new SerializedObject(particles);
            SerializedProperty arr = pso.FindProperty("entries");
            arr.arraySize = entries.Count;
            for (int i = 0; i < entries.Count; i++)
            {
                SerializedProperty el = arr.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("name").stringValue = entries[i].name;
                el.FindPropertyRelative("system").objectReferenceValue = entries[i].system;
                el.FindPropertyRelative("light").objectReferenceValue = entries[i].light;
                el.FindPropertyRelative("baseRate").floatValue = entries[i].rate;
                el.FindPropertyRelative("baseAlpha").floatValue = 1f;
                el.FindPropertyRelative("byThreat").animationCurveValue = entries[i].curve;
            }
            pso.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Selection.activeGameObject = interactorGo;
            string note = missing.Count > 0 ? "\nPeringatan, tidak ditemukan (pakai posisi bawaan): " + string.Join(", ", missing) : string.Empty;
            Debug.Log("[InteractionFxSetup] Selesai. 5 interaksi dan 4 efek partikel terpasang. Tekan Play di Gameplay_Desktop_Scene." + note);
        }

        // ---------- definisi data ----------

        private class StageDef
        {
            public ThreatStage stage;
            public string[] messages;
            public StageDef(ThreatStage stage, params string[] messages)
            {
                this.stage = stage;
                this.messages = messages;
            }
        }

        private class EntryDef
        {
            public string name;
            public ParticleSystem system;
            public Light light;
            public float rate;
            public AnimationCurve curve;
        }

        // ---------- interaksi ----------

        private static void MakeInteractable(Transform parent, string name, Vector3 center, Vector3 size, string prompt,
            string[] messages, StageDef[] stages, SimpleInteractable.Sfx sound, ParticleSystem burst, float messageSeconds)
        {
            var go = new GameObject("Interact_" + name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;

            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;

            SimpleInteractable interactable = go.AddComponent<SimpleInteractable>();
            var so = new SerializedObject(interactable);
            so.FindProperty("prompt").stringValue = prompt;
            so.FindProperty("messageSeconds").floatValue = messageSeconds;
            so.FindProperty("sound").enumValueIndex = (int)sound;
            so.FindProperty("burst").objectReferenceValue = burst;

            SerializedProperty msgs = so.FindProperty("messages");
            msgs.arraySize = messages.Length;
            for (int i = 0; i < messages.Length; i++)
                msgs.GetArrayElementAtIndex(i).stringValue = messages[i];

            if (stages != null)
            {
                SerializedProperty byStage = so.FindProperty("byStage");
                byStage.arraySize = stages.Length;
                for (int i = 0; i < stages.Length; i++)
                {
                    SerializedProperty el = byStage.GetArrayElementAtIndex(i);
                    el.FindPropertyRelative("stage").enumValueIndex = (int)stages[i].stage;
                    SerializedProperty list = el.FindPropertyRelative("messages");
                    list.arraySize = stages[i].messages.Length;
                    for (int j = 0; j < stages[i].messages.Length; j++)
                        list.GetArrayElementAtIndex(j).stringValue = stages[i].messages[j];
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- prefab partikel ----------

        private static GameObject BuildDustMotes(Material mat)
        {
            GameObject go = NewSystem("FX_DustMotes", mat, Vector3.zero, out ParticleSystem ps);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.035f);
            main.startColor = new Color(1f, 0.96f, 0.88f, 0.55f);
            main.maxParticles = 150;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 10f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(5f, 2.2f, 4f);

            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.12f;
            noise.frequency = 0.3f;
            noise.scrollSpeed = 0.08f;

            FadeInOut(ps, 0.2f, 0.2f);
            return SavePrefab(go, "FX_DustMotes");
        }

        private static GameObject BuildFlashlightDust(Material mat)
        {
            GameObject go = NewSystem("FX_FlashlightDust", mat, Vector3.zero, out ParticleSystem ps);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 8f;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.025f);
            main.startColor = new Color(1f, 0.95f, 0.8f, 0.8f);
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 14f;

            // Kotak di depan senter: partikel tersebar di sepanjang sinar.
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = new Vector3(0f, 0f, 2.4f);
            shape.scale = new Vector3(1.6f, 1.6f, 4f);

            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.1f;
            noise.frequency = 0.4f;

            FadeInOut(ps, 0.25f, 0.25f);
            return SavePrefab(go, "FX_FlashlightDust");
        }

        private static GameObject BuildCoffeeSteam(Material mat)
        {
            // Akar diputar -90 derajat di X supaya "depan" (arah emisi kerucut) menghadap ke atas.
            GameObject go = NewSystem("FX_CoffeeSteam", mat, new Vector3(-90f, 0f, 0f), out ParticleSystem ps);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1f, 1f, 1f, 0.3f);
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 7f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.02f;

            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.6f;

            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.8f));

            FadeInOut(ps, 0.25f, 0.5f);
            return SavePrefab(go, "FX_CoffeeSteam");
        }

        private static GameObject BuildGroundMist(Material mat)
        {
            GameObject go = NewSystem("FX_GroundMist", mat, Vector3.zero, out ParticleSystem ps);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 12f;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(12f, 18f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(3.5f, 6f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.55f, 0.62f, 0.7f, 0.07f);
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 2.5f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 0.4f, 10f);

            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.2f;
            noise.frequency = 0.15f;

            FadeInOut(ps, 0.3f, 0.3f);
            return SavePrefab(go, "FX_GroundMist");
        }

        private static GameObject BuildBubbles(Material mat)
        {
            GameObject go = NewSystem("FX_Bubbles", mat, new Vector3(-90f, 0f, 0f), out ParticleSystem ps);

            ParticleSystem.MainModule main = ps.main;
            main.duration = 1f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.04f);
            main.startColor = new Color(0.85f, 0.95f, 1f, 0.8f);
            main.gravityModifier = -0.05f;
            main.maxParticles = 30;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)9, (short)14) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.01f;

            FadeInOut(ps, 0.1f, 0.5f);
            return SavePrefab(go, "FX_Bubbles");
        }

        private static GameObject NewSystem(string name, Material mat, Vector3 euler, out ParticleSystem ps)
        {
            var go = new GameObject(name);
            go.transform.rotation = Quaternion.Euler(euler);

            ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        private static void FadeInOut(ParticleSystem ps, float fadeIn, float fadeOut)
        {
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;

            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, fadeIn),
                    new GradientAlphaKey(1f, 1f - fadeOut),
                    new GradientAlphaKey(0f, 1f),
                });
            col.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static GameObject SavePrefab(GameObject go, string name)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, FxFolder + "/" + name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static ParticleSystem SpawnFx(GameObject prefab, Transform parent, Vector3 worldPosition)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.position = worldPosition;
            return instance.GetComponent<ParticleSystem>();
        }

        // ---------- material dan tekstur ----------

        private static Texture2D CreateSoftTexture()
        {
            string path = MatFolder + "/Tex_SoftParticle.png";
            if (!File.Exists(path))
            {
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2f - 1f;
                        float dy = (y + 0.5f) / size * 2f - 1f;
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        a = a * a * (3f - 2f * a); // smoothstep: tepi lembut
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material MakeMaterial(string name, Texture2D tex)
        {
            string path = MatFolder + "/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                AssetDatabase.DeleteAsset(path);

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                Debug.LogError("[InteractionFxSetup] Shader URP Particles/Unlit tidak ditemukan.");
                return null;
            }

            var mat = new Material(shader) { name = name };
            mat.SetFloat("_Surface", 1f);       // Transparent
            mat.SetFloat("_Blend", 0f);         // Alpha
            mat.SetFloat("_SrcBlend", 5f);      // SrcAlpha
            mat.SetFloat("_DstBlend", 10f);     // OneMinusSrcAlpha
            mat.SetFloat("_SrcBlendAlpha", 1f);
            mat.SetFloat("_DstBlendAlpha", 10f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // ---------- bantuan scene ----------

        private static Dictionary<string, Transform> MapScene(Scene scene)
        {
            var map = new Dictionary<string, Transform>();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t.gameObject.scene == scene && !map.ContainsKey(t.name))
                    map[t.name] = t;
            }
            return map;
        }

        private static Vector3 Pos(Dictionary<string, Transform> map, string name, Vector3 fallback, List<string> missing)
        {
            if (map.TryGetValue(name, out Transform t))
                return t.position;

            missing.Add(name);
            return fallback;
        }

        private static Vector3 AveragePos(Dictionary<string, Transform> map, string[] names, Vector3 fallback, List<string> missing)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (string n in names)
            {
                if (map.TryGetValue(n, out Transform t))
                {
                    sum += t.position;
                    count++;
                }
            }

            if (count == 0)
            {
                missing.Add(string.Join("/", names));
                return fallback;
            }
            return sum / count;
        }

        private static Light LightOf(Dictionary<string, Transform> map, string name, List<string> missing)
        {
            if (!map.TryGetValue(name, out Transform t))
            {
                missing.Add(name + " (partikel selalu terlihat)");
                return null;
            }

            Light light = t.GetComponent<Light>();
            return light != null ? light : t.GetComponentInChildren<Light>(true);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
