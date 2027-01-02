using UnityEngine;

namespace MIssionOfMercenary
{
    public interface IFirearm : IWeapons
    {
        FirearmDefinition Definition { get; }

        FirearmAmmo Ammo { get; }
        public int CurrentAmmo { get; }

        void TriggeredPressed();
        void TriggeredReleased();
        void TryReload();
    }
}
