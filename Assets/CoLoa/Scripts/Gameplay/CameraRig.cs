using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CoLoa
{
    /// <summary>
    /// Camera chiến thuật dùng Cinemachine: camera quay quanh một điểm neo (pivot) trên bản đồ.
    ///  - WASD / phím mũi tên: di chuyển · Con lăn chuột: phóng to/thu nhỏ · Q/E hoặc giữ chuột phải: xoay
    ///  - Rung màn hình qua Cinemachine Impulse khi thành bị đánh / đá nổ.
    ///  - Ở màn hình chính: tự xoay chậm quanh bản đồ làm phông nền.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig Instance { get; private set; }

        public float PanSpeed = 16f;
        public float RotateSpeed = 90f;
        public float MinRadius = 14f, MaxRadius = 46f;
        public float Pitch = 52f;
        public bool AutoOrbit;

        public Camera Camera { get; private set; }
        public CinemachineCamera VirtualCamera { get; private set; }
        public Transform Pivot { get; private set; }

        CinemachineOrbitalFollow orbital;
        CinemachineImpulseSource impulse;
        Bounds bounds;
        float targetRadius = 30f;
        float yaw;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Thiết lập camera thật (Brain) + camera ảo Cinemachine.</summary>
        public void Setup(Camera cam)
        {
            Camera = cam;
            if (!cam.GetComponent<CinemachineBrain>()) cam.gameObject.AddComponent<CinemachineBrain>();

            Pivot = new GameObject("CameraPivot").transform;
            Pivot.SetParent(transform, false);

            var vcamGo = new GameObject("CM_StrategyCamera");
            vcamGo.transform.SetParent(transform, false);
            VirtualCamera = vcamGo.AddComponent<CinemachineCamera>();
            VirtualCamera.Target.TrackingTarget = Pivot;
            var lens = VirtualCamera.Lens;
            lens.FieldOfView = 40f;
            lens.NearClipPlane = 0.3f;
            lens.FarClipPlane = 520f;
            VirtualCamera.Lens = lens;

            orbital = vcamGo.AddComponent<CinemachineOrbitalFollow>();
            orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbital.Radius = targetRadius;
            var ts = orbital.TrackerSettings;
            ts.BindingMode = BindingMode.WorldSpace;
            ts.PositionDamping = new Vector3(0.35f, 0.35f, 0.35f);
            orbital.TrackerSettings = ts;
            var h = orbital.HorizontalAxis;
            h.Range = new Vector2(-180, 180); h.Wrap = true; h.Value = 0;
            orbital.HorizontalAxis = h;
            var v = orbital.VerticalAxis;
            v.Range = new Vector2(20, 80); v.Center = Pitch; v.Value = Pitch;
            orbital.VerticalAxis = v;

            var composer = vcamGo.AddComponent<CinemachineRotationComposer>();
            composer.Damping = new Vector2(0.2f, 0.2f);

            var listener = vcamGo.AddComponent<CinemachineImpulseListener>();
            listener.Gain = 1f;
            listener.Use2DDistance = true;

            impulse = gameObject.AddComponent<CinemachineImpulseSource>();
            impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            impulse.ImpulseDefinition.ImpulseDuration = 0.25f;
            impulse.DefaultVelocity = new Vector3(0.3f, -1f, 0.2f);
        }

        /// <summary>Đặt vùng giới hạn di chuyển theo kích thước bản đồ và đưa camera về giữa.</summary>
        public void Frame(Vector3 center, Vector2 size, float startYaw = 0f)
        {
            bounds = new Bounds(center, new Vector3(size.x + 4f, 0, size.y + 4f));
            Pivot.position = center;
            targetRadius = Mathf.Clamp(Mathf.Max(size.x, size.y) * 0.95f, MinRadius, MaxRadius);
            yaw = startYaw;
            orbital.Radius = targetRadius;
            SetYaw(yaw);
            VirtualCamera.PreviousStateIsValid = false;
        }

        void SetPitch(float value)
        {
            var v = orbital.VerticalAxis;
            v.Value = value;
            orbital.VerticalAxis = v;
        }

        void SetYaw(float value)
        {
            var h = orbital.HorizontalAxis;
            h.Value = Mathf.Repeat(value + 180f, 360f) - 180f;
            orbital.HorizontalAxis = h;
        }

        void Update()
        {
            if (orbital == null) return;
            float dt = Time.unscaledDeltaTime;

            if (AutoOrbit)
            {
                // màn hình chính: camera lùi xa, hạ thấp để thấy toàn cảnh thành và vùng quê xung quanh
                yaw += 4f * dt;
                SetYaw(yaw);
                orbital.Radius = Mathf.Lerp(orbital.Radius, targetRadius * 1.55f, 1f - Mathf.Exp(-1.5f * dt));
                SetPitch(Mathf.Lerp(orbital.VerticalAxis.Value, 30f, 1f - Mathf.Exp(-1.5f * dt)));
                return;
            }
            if (Mathf.Abs(orbital.VerticalAxis.Value - Pitch) > 0.05f)
                SetPitch(Mathf.Lerp(orbital.VerticalAxis.Value, Pitch, 1f - Mathf.Exp(-4f * dt)));

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null)
            {
                Vector2 move = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1;
                if (move != Vector2.zero && Camera)
                {
                    // di chuyển theo hướng nhìn của camera (chiếu xuống mặt đất)
                    var fwd = Camera.transform.forward; fwd.y = 0; fwd.Normalize();
                    var right = Camera.transform.right; right.y = 0; right.Normalize();
                    float speed = PanSpeed * (orbital.Radius / 30f);
                    Pivot.position += (fwd * move.y + right * move.x) * speed * dt;
                }
                if (kb.qKey.isPressed) yaw += RotateSpeed * dt;
                if (kb.eKey.isPressed) yaw -= RotateSpeed * dt;
            }
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f && !UIFactory.PointerOverUI())
                    targetRadius = Mathf.Clamp(targetRadius - Mathf.Sign(scroll) * 2.5f, MinRadius, MaxRadius);
                if (mouse.rightButton.isPressed)
                    yaw += mouse.delta.ReadValue().x * 0.25f;
            }

            SetYaw(yaw);
            orbital.Radius = Mathf.Lerp(orbital.Radius, targetRadius, 1f - Mathf.Exp(-10f * dt));
            var p = Pivot.position;
            p.x = Mathf.Clamp(p.x, bounds.min.x, bounds.max.x);
            p.z = Mathf.Clamp(p.z, bounds.min.z, bounds.max.z);
            Pivot.position = p;
        }

        /// <summary>Rung màn hình bằng Cinemachine Impulse.</summary>
        public void Shake(float strength)
        {
            if (impulse) impulse.GenerateImpulseWithForce(Mathf.Clamp(strength, 0.05f, 1.5f));
        }

        /// <summary>Chiếu vị trí chuột xuống mặt đất (y = 0).</summary>
        public bool ScreenToGround(Vector2 screen, out Vector3 world)
        {
            world = default;
            if (!Camera) return false;
            var ray = Camera.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, Vector3.zero);
            if (!plane.Raycast(ray, out float d)) return false;
            world = ray.GetPoint(d);
            return true;
        }
    }
}
