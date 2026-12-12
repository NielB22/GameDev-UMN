using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CyberWatch.UI.EditorTools
{
    /// <summary>
    /// Memperbarui prefab UI_MainMenu:
    ///  1. Menghapus tombol PENGATURAN (SettingsButton).
    ///  2. Memindahkan KELUAR naik tepat di bawah MULAI SHIFT (jarak ButtonSpacing), supaya jaraknya
///     sama di editor dan saat Play.
///  3. Menambahkan logo UMN (Logo_UMN) ke panel menu.
    ///
    /// Logo dicari otomatis di Assets/Scenes/MainMenu (file gambar yang namanya mengandung "umn",
    /// mis. Logo_UMN.png). Import-nya otomatis diubah menjadi Sprite.
    /// Aman dijalankan ulang (logo lama diganti).
    /// Menu: CyberWatch > Main Menu: Hapus Pengaturan + Tambah Logo UMN.
    /// Letakkan file ini di Assets/Scenes/MainMenu/Editor/.
    /// </summary>
    public static class MainMenuUpdate
    {
        private const string PrefabPath = "Assets/Scenes/MainMenu/Prefabs/UI_MainMenu.prefab";
        private const string SearchFolder = "Assets/Scenes/MainMenu";

        // Jarak vertikal antar tombol (sama dengan jarak antar slot di prefab: -460, -546, -632).
        private const float ButtonSpacing = 86f;

        // Posisi logo di MenuPanel (anchor kiri atas; Pos Y negatif = turun dari atas).
        private static readonly Vector2 LogoPosition = new Vector2(1800f, -900f);
        private static readonly Vector2 LogoSize = new Vector2(500, 150);

        [MenuItem("CyberWatch/Main Menu: Hapus Pengaturan + Tambah Logo UMN")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Main Menu", "Hentikan Play dulu, lalu jalankan lagi.", "OK");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            {
                EditorUtility.DisplayDialog("Main Menu", "Prefab tidak ditemukan:\n" + PrefabPath, "OK");
                return;
            }

            Sprite logo = FindLogoSprite(out string logoPath);
            if (logo == null)
            {
                EditorUtility.DisplayDialog("Main Menu",
                    "Logo UMN belum ditemukan.\n\n" +
                    "Taruh file gambar logo (PNG, nama file mengandung \"umn\", mis. Logo_UMN.png) di:\n" +
                    SearchFolder + "/UI/\n\nlalu jalankan menu ini lagi.", "OK");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Transform panel = root.transform.Find("MenuPanel");
                if (panel == null)
                {
                    EditorUtility.DisplayDialog("Main Menu", "Objek MenuPanel tidak ditemukan di prefab.", "OK");
                    return;
                }

                // 1. Hapus tombol PENGATURAN.
                Transform settings = panel.Find("SettingsButton");
                if (settings != null)
                    Object.DestroyImmediate(settings.gameObject);

                // 2. KELUAR naik tepat di bawah MULAI SHIFT (aman dijalankan berulang).
                var play = panel.Find("PlayButton") as RectTransform;
                var quit = panel.Find("QuitButton") as RectTransform;
                if (play != null && quit != null)
                {
                    Vector2 position = quit.anchoredPosition;
                    position.y = play.anchoredPosition.y - ButtonSpacing;
                    quit.anchoredPosition = position;
                }

                // 3. Pasang logo (ganti yang lama kalau ada).
                Transform old = panel.Find("Logo_UMN");
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);

                var go = new GameObject("Logo_UMN", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(panel, false);

                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = LogoPosition;
                rt.sizeDelta = LogoSize;

                var image = go.GetComponent<Image>();
                image.sprite = logo;
                image.preserveAspect = true;   // logo tidak gepeng
                image.raycastTarget = false;   // tidak menghalangi klik tombol

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[MainMenuUpdate] Selesai: tombol PENGATURAN dihapus, KELUAR dirapatkan, logo dipasang dari " + logoPath +
                      "\nPastikan MainMenuView.cs sudah diganti dengan versi baru, lalu tekan Play di MainMenu_Scene.");
        }

        private static Sprite FindLogoSprite(out string path)
        {
            path = null;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SearchFolder }))
            {
                string candidate = AssetDatabase.GUIDToAssetPath(guid);
                if (!Path.GetFileNameWithoutExtension(candidate).ToLowerInvariant().Contains("umn"))
                    continue;

                path = candidate;
                break;
            }

            if (path == null)
                return null;

            // Pastikan import-nya Sprite supaya bisa dipakai di UI.
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
