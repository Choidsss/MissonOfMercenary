using UnityEngine;

namespace MIssionOfMercenary
{
    public sealed class FirearmAmmo
    {
        private readonly int _capacity;
        private readonly int _totalAmmo;
        public int Loaded { get; private set; }
        public int Reserve { get; private set; }
        public bool CanReload => Reserve > 0 && Loaded < _capacity;

        public FirearmAmmo(FirearmDefinition definition)
        {
            _capacity = Mathf.Max(0, definition.MagazineCapacity);
            _totalAmmo = definition.TotalAmmo;
            Refill();
        }

        public void Refill()
        {
            Loaded = Mathf.Min(_capacity, _totalAmmo);
            Reserve = _totalAmmo - Loaded;
        }

        public void ConsumeRound()
        {
            Loaded = Mathf.Max(0, Loaded - 1);
        }

        // *** Transfer rounds only after the reload animation finishes.
        public void FinishReload()
        {
            int rounds = Mathf.Min(_capacity - Loaded, Reserve);
            Loaded += rounds;
            Reserve -= rounds;
        }

        public void Restore(int loaded, int reserve)
        {
            Loaded = Mathf.Clamp(loaded, 0, _capacity);
            Reserve = Mathf.Max(0, reserve);
        }

        public void CopyFrom(FirearmAmmo previous)
        {
            Loaded = previous.Loaded;
            Reserve = previous.Reserve;
        }
    }
}
