using System;
using CyberWatch.Threat;
using UnityEngine;

namespace CyberWatch.Effects
{
    /// <summary>
    /// Mengatur sekumpulan efek partikel (debu, uap, kabut) supaya:
    /// 1. HANYA TERLIHAT SAAT TERKENA CAHAYA: tiap efek terhubung ke sebuah Light. Cahaya meredup atau
    ///    mati (berkedip, Threat naik, senter mati) -> partikel ikut memudar. Cocok dengan prinsip
    ///    "malam gelap: hanya yang terkena cahaya yang terlihat".
    /// 2. MENGIKUTI THREAT: jumlah partikel dikalikan kurva menurut Threat (0-100%).
    ///
    /// Partikel memakai salinan material (bukan file aslinya), jadi aman untuk dipakai di banyak scene.
    /// </summary>
    public class ThreatParticles : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public string name;
            public ParticleSystem system;
            [Tooltip("Cahaya yang 'menerangi' partikel. Kosong = selalu terlihat.")]
            public Light light;
            [Tooltip("Jumlah partikel per detik pada Threat dengan pengali 1.")]
            [Min(0f)] public float baseRate = 10f;
            [Range(0f, 1f)] public float baseAlpha = 1f;
            [Tooltip("Pengali jumlah partikel menurut Threat. Sumbu X = Threat 0 sampai 100.")]
            public AnimationCurve byThreat = AnimationCurve.Linear(0f, 1f, 100f, 1f);
        }

        [Tooltip("Otomatis dicari di scene kalau kosong.")]
        [SerializeField] private ThreatLevelSystem threat;
        [SerializeField] private Entry[] entries;
        [Tooltip("Seberapa cepat partikel mengikuti perubahan cahaya (makin besar makin cepat).")]
        [SerializeField, Min(1f)] private float lightFollow = 10f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Material[] materials;
        private float[] shown;
        private float[] peak;

        private void Awake()
        {
            if (threat == null)
                threat = FindAnyObjectByType<ThreatLevelSystem>();

            int n = entries != null ? entries.Length : 0;
            materials = new Material[n];
            shown = new float[n];
            peak = new float[n];

            for (int i = 0; i < n; i++)
            {
                Entry e = entries[i];
                if (e == null || e.system == null)
                    continue;

                var renderer = e.system.GetComponent<ParticleSystemRenderer>();
                if (renderer != null)
                    materials[i] = renderer.material; // salinan khusus renderer ini
            }
        }

        private void Update()
        {
            if (entries == null)
                return;

            float dt = Time.deltaTime;
            float threatValue = threat != null ? threat.Value : 0f;
            float follow = 1f - Mathf.Exp(-lightFollow * dt);

            for (int i = 0; i < entries.Length; i++)
            {
                Entry e = entries[i];
                if (e == null || e.system == null)
                    continue;

                float lightFactor = 1f;
                if (e.light != null)
                {
                    if (e.light.enabled && e.light.gameObject.activeInHierarchy)
                    {
                        peak[i] = Mathf.Max(peak[i], e.light.intensity);
                        lightFactor = peak[i] > 0.0001f ? Mathf.Clamp01(e.light.intensity / peak[i]) : 0f;
                    }
                    else
                    {
                        lightFactor = 0f;
                    }
                }

                shown[i] = Mathf.Lerp(shown[i], lightFactor, follow);

                if (materials[i] != null)
                    materials[i].SetColor(BaseColorId, new Color(1f, 1f, 1f, e.baseAlpha * shown[i]));

                ParticleSystem.EmissionModule emission = e.system.emission;
                float multiplier = e.byThreat != null ? Mathf.Max(0f, e.byThreat.Evaluate(threatValue)) : 1f;
                emission.rateOverTime = shown[i] > 0.05f ? e.baseRate * multiplier : 0f;
            }
        }

        private void OnDestroy()
        {
            if (materials == null)
                return;

            foreach (Material m in materials)
                if (m != null)
                    Destroy(m);
        }
    }
}
