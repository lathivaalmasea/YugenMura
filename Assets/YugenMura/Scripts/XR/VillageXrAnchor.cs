using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace YugenMura
{
    public sealed class VillageXrAnchor : TeleportationAnchor
    {
        protected override bool GenerateTeleportRequest(IXRInteractor interactor, RaycastHit hit, ref TeleportRequest request)
        {
            if (!teleportAnchorTransform ||
                !Physics.Raycast(teleportAnchorTransform.position + Vector3.up, Vector3.down, out RaycastHit ground, 2f,
                    ~(1 << 11), QueryTriggerInteraction.Ignore) || !VillageXrArea.Valid(ground)) return false;
            bool generated = base.GenerateTeleportRequest(interactor, hit, ref request);
            if (generated) request.destinationPosition = ground.point + Vector3.up * .04f;
            return generated;
        }
    }
}

