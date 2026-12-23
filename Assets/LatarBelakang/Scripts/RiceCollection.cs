using System;
using UnityEngine;

namespace LatarBelakang
{
    /// <summary>
    /// Penampung karung padi dengan kualitas acak: setiap karung punya
    /// peluang busuk sendiri (default 20%), sisanya siap panen.
    /// Karung busuk tetap menambah total karung, tetapi tidak dihitung
    /// sebagai hasil panen yang layak.
    /// </summary>
    [DisallowMultipleComponent]
    public class RiceCollection : MonoBehaviour
    {
        public const int MaxKarung = 199;

        public static RiceCollection Instance { get; private set; }

        [Header("Kualitas Panen")]
        [Tooltip("Peluang tiap karung menjadi busuk. 0.2 = 20%.")]
        [Range(0f, 1f)] public float rottenChance = 0.2f;

        [Header("Jumlah")]
        public int karung;
        public int harvested;
        public int rotten;

        /// <summary>Dipanggil dengan (siap panen, busuk) setiap sekumpulan karung masuk.</summary>
        public event Action<int, int> OnSackCollected;

        void Awake()
        {
            Instance = this;
        }

        void OnValidate()
        {
            rottenChance = Mathf.Clamp01(rottenChance);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool IsFull
        {
            get { return karung >= MaxKarung; }
        }

        public int TotalGraded
        {
            get { return harvested + rotten; }
        }

        public float HarvestPercent
        {
            get { return TotalGraded > 0 ? harvested * 100f / TotalGraded : 0f; }
        }

        public float RottenPercent
        {
            get { return TotalGraded > 0 ? rotten * 100f / TotalGraded : 0f; }
        }

        public bool TryAdd(int amount)
        {
            int good;
            int bad;
            return TryAdd(amount, out good, out bad);
        }

        public bool TryAdd(int amount, out int good, out int rotten)
        {
            good = 0;
            rotten = 0;

            if (amount <= 0 || IsFull) return false;

            int added = Mathf.Min(amount, MaxKarung - karung);
            if (added <= 0) return false;

            for (int i = 0; i < added; i++)
            {
                bool isRotten = UnityEngine.Random.value < rottenChance;
                if (isRotten) rotten++;
                else good++;
            }

            karung += added;
            harvested += good;
            this.rotten += rotten;

            if (OnSackCollected != null) OnSackCollected(good, rotten);
            return true;
        }

        public void ResetKarung()
        {
            karung = 0;
            harvested = 0;
            rotten = 0;
        }
    }
}
