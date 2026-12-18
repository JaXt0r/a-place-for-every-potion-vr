using PotionVR.Input;
using UnityEngine;

namespace PotionVR.Rig
{
    /// <summary>
    /// Adds head tracking on top of one game camera. The game's own pose for the camera is the anchor, detected by
    /// comparing the camera against what was written last time (if it differs, the game moved it).
    /// </summary>
    internal sealed class TrackedCamera
    {
        public readonly Camera Camera;
        readonly Transform _t;

        public Vector3 GamePosition { get; private set; }
        public Quaternion GameRotation { get; private set; } = Quaternion.identity;
        Vector3 _wrotePos = new(float.NaN, 0f, 0f);
        Quaternion _wroteRot;

        public TrackedCamera(Camera camera)
        {
            Camera = camera;
            _t = camera.transform;
            GamePosition = _t.position;
            GameRotation = _t.rotation;
            camera.stereoTargetEye = StereoTargetEyeMask.Both;
            if (camera.nearClipPlane > 0.05f)
                camera.nearClipPlane = 0.05f;
        }

        public bool Alive => Camera is not null && Camera != null;

        /// <summary>Take the game's pose if it moved the camera since our last write.</summary>
        public void Sample()
        {
            var pos = _t.position;
            var rot = _t.rotation;
            if (float.IsNaN(_wrotePos.x) || (pos - _wrotePos).sqrMagnitude > 1e-8f || Quaternion.Angle(rot, _wroteRot) > 0.01f)
            {
                GamePosition = pos;
                GameRotation = rot;
            }
        }

        public void Write(Vector3 position, Quaternion rotation)
        {
            _t.SetPositionAndRotation(position, rotation);
            _wrotePos = _t.position;
            _wroteRot = _t.rotation;
        }

        /// <summary>Give the camera back its game pose (when it should not be tracked any more).</summary>
        public void Restore()
        {
            if (float.IsNaN(_wrotePos.x))
                return;
            Sample();
            _t.SetPositionAndRotation(GamePosition, GameRotation);
            _wrotePos = new Vector3(float.NaN, 0f, 0f);
        }

        /// <summary>Head pose on top of the game pose: origin is the tracking-space head position that maps onto the anchor.</summary>
        public void Track(float yaw, Vector3 origin)
        {
            _yaw = yaw;
            _origin = origin;
            Write(ToWorld(VRInput.HeadPosition), ToWorld(VRInput.HeadRotation));
        }

        float _yaw;
        Vector3 _origin;

        /// <summary>A tracking-space position in this camera's world frame (as of the last <see cref="Track"/>).</summary>
        public Vector3 ToWorld(Vector3 trackingPos) => GamePosition + Quaternion.Euler(0f, _yaw, 0f) * (trackingPos - _origin) + Vector3.down * VRRig.DuckOffset;

        public Quaternion ToWorld(Quaternion trackingRot) => Quaternion.Euler(0f, _yaw, 0f) * trackingRot;
    }
}
