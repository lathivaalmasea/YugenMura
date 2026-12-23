using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace YugenMura
{
    public sealed class VillageXrProp : MonoBehaviour
    {
        public XRSimpleInteractable interactable;
        public VillageProp prop;
        VillageXrFeedback feedback;
        void Start() => feedback = FindAnyObjectByType<VillageXrFeedback>();
        void OnEnable() => interactable.selectEntered.AddListener(Use);
        void OnDisable() => interactable.selectEntered.RemoveListener(Use);
        void Use(SelectEnterEventArgs args)
        {
            if (!feedback || Vector3.Distance(args.interactorObject.transform.position, transform.position) > 4) return;
            prop.Use(feedback.Sound, feedback.Message);
        }
    }
}

