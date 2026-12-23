using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace YugenMura
{
    public sealed class VillageXrArea : TeleportationArea
    {
        internal static bool Valid(RaycastHit hit) => hit.collider && VillagePlayer.ValidLanding(hit.point,
            Vector3.Angle(hit.normal, Vector3.up), hit.collider.gameObject.layer, .29f, 1.78f, 8, 9, 12, 11, 10);

        public override bool IsSelectableBy(IXRSelectInteractor interactor) =>
            base.IsSelectableBy(interactor) && interactor is XRRayInteractor ray &&
            ray.TryGetCurrent3DRaycastHit(out RaycastHit hit) && Valid(hit);

        protected override bool GenerateTeleportRequest(IXRInteractor interactor, RaycastHit hit, ref TeleportRequest request) =>
            Valid(hit) && base.GenerateTeleportRequest(interactor, hit, ref request);
    }
}

