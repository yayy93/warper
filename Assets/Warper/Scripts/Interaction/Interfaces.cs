using UnityEngine;
using Warper.VR;

namespace Warper.Interaction
{
    /// <summary>Anything the laser pointer can hover and click (buttons, sliders, the globe, scannables).</summary>
    public interface IPointerTarget
    {
        void OnHoverEnter(Hand hand);
        void OnHoverExit(Hand hand);
        void OnPointerDown(Hand hand, RaycastHit hit);
        void OnPointerHeld(Hand hand, RaycastHit hit);
        void OnPointerUp(Hand hand);
    }

    /// <summary>Anything a hand can grip (collectibles, the holographic globe).</summary>
    public interface IGrabTarget
    {
        bool CanGrab(Hand hand, bool distance);
        void OnGrab(Hand hand);
        void OnRelease(Hand hand);
    }

    public abstract class PointerTarget : MonoBehaviour, IPointerTarget
    {
        public virtual void OnHoverEnter(Hand hand) { }
        public virtual void OnHoverExit(Hand hand) { }
        public virtual void OnPointerDown(Hand hand, RaycastHit hit) { }
        public virtual void OnPointerHeld(Hand hand, RaycastHit hit) { }
        public virtual void OnPointerUp(Hand hand) { }
    }

    /// <summary>Walkable space provided by the current environment (station deck or era terrain).</summary>
    public interface IGround
    {
        float GroundHeight(float x, float z);
        bool CanStand(float x, float z);
        Vector3 ClampToArea(Vector3 p);
    }
}
