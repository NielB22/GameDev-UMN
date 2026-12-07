using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CyberWatch.Player
{
    /// <summary>
    /// Sistem interaksi berbasis RAYCAST: tiap frame menembak ray dari tengah layar. Kalau mengenai
    /// objek IInteractable dalam jangkauan, objek itu jadi Target (prompt muncul), dan [E] memakainya.
    ///
    /// - Aktif hanya saat mode Jalan, bukan saat duduk di meja atau saat meja terkunci (LoseSequence).
    /// - Saat berada di zona meja IT, [E] tetap dipakai untuk duduk (PlayerModeController), jadi
    ///   interaksi ini sengaja berhenti di zona itu supaya tidak bentrok.
    /// - Collider Is Trigger ikut terdeteksi, jadi volume interaksi tidak menghalangi pemain.
    /// - Pemain ada di layer "Ignore Raycast", jadi ray tidak mengenai tubuhnya sendiri.
    ///
    /// Mode TPP: kamera ada di belakang pemain, jadi panjang ray = jarak kamera ke pemain + jangkauan,
    /// dan target harus tetap dalam jangkauan dari tubuh pemain (Player Reach).
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Referensi (dicari otomatis kalau kosong)")]
        [SerializeField] private PlayerModeController modes;
        [SerializeField] private PlayerMovement player;
        [SerializeField] private Camera viewCamera;

        [Header("Jangkauan")]
        [Tooltip("Seberapa jauh ray dari kamera (meter), tidak termasuk jarak kamera ke pemain.")]
        [SerializeField, Min(0.5f)] private float reach = 2.4f;
        [Tooltip("Jarak mendatar maksimum dari tubuh pemain ke titik yang ditatap (meter).")]
        [SerializeField, Min(0.5f)] private float playerReach = 2.8f;
        [SerializeField] private LayerMask mask = Physics.DefaultRaycastLayers;

        [Header("Input")]
        [SerializeField] private string interactAction = "Player/Interact";

        private InputAction interact;
        private IInteractable target;

        /// <summary>Objek yang sedang ditatap dan bisa dipakai (null = tidak ada).</summary>
        public IInteractable Target => target;

        /// <summary>Dipanggil saat target berubah (termasuk menjadi null).</summary>
        public event Action<IInteractable> TargetChanged;

        /// <summary>Minta HUD menampilkan pesan singkat (dipakai objek interaktif).</summary>
        public event Action<string, float> MessageRequested;

        public void ShowMessage(string text, float seconds = 4f) => MessageRequested?.Invoke(text, seconds);

        private void Awake()
        {
            if (modes == null) modes = FindAnyObjectByType<PlayerModeController>();
            if (player == null) player = FindAnyObjectByType<PlayerMovement>();
            interact = InputSystem.actions != null ? InputSystem.actions.FindAction(interactAction) : null;
        }

        private void Update()
        {
            IInteractable found = CanAim() ? Probe() : null;

            if (!ReferenceEquals(found, target))
            {
                target = found;
                TargetChanged?.Invoke(target);
            }

            if (target != null && interact != null && interact.WasPressedThisFrame())
                target.Interact(this);
        }

        private bool CanAim()
        {
            if (player == null || Time.timeScale <= 0f)
                return false;

            if (viewCamera == null)
                viewCamera = Camera.main;
            if (viewCamera == null)
                return false;

            if (modes != null && (modes.Mode != PlayerMode.Walk || modes.CanSit || modes.DeskLocked))
                return false;

            return true;
        }

        private IInteractable Probe()
        {
            Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            float cameraToPlayer = Vector3.Distance(ray.origin, player.transform.position);

            if (!Physics.Raycast(ray, out RaycastHit hit, cameraToPlayer + reach, mask, QueryTriggerInteraction.Collide))
                return null;

            IInteractable candidate = hit.collider.GetComponentInParent<IInteractable>();
            if (candidate == null || !candidate.CanInteract)
                return null;

            Vector3 fromBody = hit.point - player.transform.position;
            fromBody.y = 0f;
            return fromBody.magnitude <= playerReach ? candidate : null;
        }
    }
}
