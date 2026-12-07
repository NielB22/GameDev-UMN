namespace CyberWatch.Player
{
    /// <summary>
    /// Objek yang bisa diinteraksi pemain: tatap objeknya (raycast dari tengah layar), lalu tekan [E].
    /// Pasang komponen yang mengimplementasikan interface ini pada objek yang punya Collider
    /// (collider Is Trigger boleh, supaya tidak menghalangi pemain berjalan).
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Teks yang muncul di bawah crosshair, mis. "[E]  BACA PAPAN PENGUMUMAN".</summary>
        string Prompt { get; }

        /// <summary>False = objek tidak bisa dipakai sekarang (cooldown, sudah habis dipakai), prompt disembunyikan.</summary>
        bool CanInteract { get; }

        void Interact(PlayerInteractor by);
    }
}
