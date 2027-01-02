using UnityEngine;

namespace MIssionOfMercenary
{
    public readonly struct ShotResult
    {
        public Vector3 Origin { get; }
        public Vector3 Direction { get; }
        public float Distance { get; }
        public bool IsHit { get; }
        public RaycastHit Hit { get; }

        public ShotResult(Vector3 origin, Vector3 direction, float distance, bool isHit, RaycastHit hit)
        {
            Origin = origin;
            Direction = direction;
            Distance = distance;
            IsHit = isHit;
            Hit = hit;
        }
    }

    public sealed class HitscanResolver
    {
        public ShotResult Resolver(Ray aimRay, Vector3 muzzlePosition, float range)
        {
            int hitMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player", "Weapons");
            Vector3 targetPoint;

            if (Physics.Raycast(aimRay, out RaycastHit aimHit, range, hitMask, QueryTriggerInteraction.Ignore))
            {
                targetPoint = aimHit.point;
            }
            else
            {
                targetPoint = aimRay.GetPoint(range);
            }

            Vector3 direction = (targetPoint - muzzlePosition).normalized;

            if (direction.sqrMagnitude < 0.00001f || range <= 0f)
            {
                return new ShotResult(muzzlePosition, Vector3.zero, 0, false, default);
            }

            bool isHit = Physics.Raycast(muzzlePosition, direction, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Ignore);

            float distance = isHit ? hit.distance : range;
            
            return new ShotResult(muzzlePosition, direction, distance, isHit, hit);
        }
    }
}
