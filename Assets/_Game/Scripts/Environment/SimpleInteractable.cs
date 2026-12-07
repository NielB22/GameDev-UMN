using System;
using CyberWatch.Audio;
using CyberWatch.Player;
using CyberWatch.Threat;
using UnityEngine;
using UnityEngine.Events;

namespace CyberWatch.Environment
{
    /// <summary>
    /// Objek interaktif serbaguna. Pasang pada objek yang punya Collider (Is Trigger boleh).
    /// Saat pemain menatap lalu menekan [E]: menampilkan pesan, memutar suara, memicu partikel,
    /// dan menjalankan UnityEvent (untuk aksi tambahan tanpa coding).
    ///
    /// Pesan bisa berbeda per tahap Threat (mis. jendela: parkiran sepi saat Aman, sosok mendekat saat Kritis).
    /// </summary>
    public class SimpleInteractable : MonoBehaviour, IInteractable
    {
        public enum Sfx { None, UiClick, FlashlightClick, StaticShort, CrtOff }

        [Serializable]
        public class StageMessages
        {
            public ThreatStage stage;
            [TextArea(1, 3)] public string[] messages;
        }

        [Header("Tampilan")]
        [SerializeField] private string prompt = "[E]  PERIKSA";
        [Tooltip("Pesan umum. Dipakai bergantian (atau acak) kalau tidak ada pesan khusus tahap Threat.")]
        [SerializeField, TextArea(1, 3)] private string[] messages;
        [Tooltip("Pesan khusus per tahap Threat. Kalau tahap saat ini ada di sini, ini yang dipakai.")]
        [SerializeField] private StageMessages[] byStage;
        [Tooltip("Aktif = pesan berurutan. Mati = acak.")]
        [SerializeField] private bool sequential = true;
        [SerializeField, Min(0.5f)] private float messageSeconds = 4.5f;

        [Header("Efek")]
        [SerializeField] private Sfx sound = Sfx.UiClick;
        [SerializeField, Range(0f, 1f)] private float soundVolume = 0.6f;
        [Tooltip("Partikel sekali tembak saat dipakai (mis. gelembung di dispenser).")]
        [SerializeField] private ParticleSystem burst;

        [Header("Batas pemakaian")]
        [SerializeField, Min(0f)] private float cooldown = 1.2f;
        [Tooltip("0 = tanpa batas.")]
        [SerializeField, Min(0)] private int maxUses;

        [Header("Aksi tambahan")]
        [SerializeField] private UnityEvent onInteract;

        private ThreatLevelSystem threat;
        private float readyAt;
        private int uses;
        private int next;

        public string Prompt => prompt;

        public bool CanInteract => Time.time >= readyAt && (maxUses == 0 || uses < maxUses);

        public void Interact(PlayerInteractor by)
        {
            uses++;
            readyAt = Time.time + cooldown;

            string text = PickMessage();
            if (!string.IsNullOrEmpty(text) && by != null)
                by.ShowMessage(text, messageSeconds);

            PlaySound();

            if (burst != null)
                burst.Play();

            onInteract?.Invoke();
        }

        private string PickMessage()
        {
            string[] pool = messages;

            if (byStage != null && byStage.Length > 0)
            {
                if (threat == null)
                    threat = FindAnyObjectByType<ThreatLevelSystem>();

                if (threat != null)
                {
                    foreach (StageMessages entry in byStage)
                    {
                        if (entry != null && entry.stage == threat.Stage && entry.messages != null && entry.messages.Length > 0)
                        {
                            pool = entry.messages;
                            break;
                        }
                    }
                }
            }

            if (pool == null || pool.Length == 0)
                return null;

            if (sequential)
            {
                string text = pool[next % pool.Length];
                next++;
                return text;
            }

            return pool[UnityEngine.Random.Range(0, pool.Length)];
        }

        private void PlaySound()
        {
            AudioLibrary library = GameAudio.Clips;
            if (library == null || sound == Sfx.None)
                return;

            AudioClip clip = null;
            switch (sound)
            {
                case Sfx.UiClick: clip = library.uiClick; break;
                case Sfx.FlashlightClick: clip = library.flashlightClick; break;
                case Sfx.StaticShort: clip = library.staticShort; break;
                case Sfx.CrtOff: clip = library.crtOff; break;
            }

            if (clip != null)
                GameAudio.PlayAt(clip, transform.position, AudioChannel.Sfx, soundVolume);
        }
    }
}
