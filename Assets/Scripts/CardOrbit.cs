using UnityEngine;

namespace HSR
{
    /// <summary>
    /// 鼠标拖拽旋转卡片、滚轮缩放、按 R 复位。相机保持固定朝向卡片中心。
    /// </summary>
    public class CardOrbit : MonoBehaviour
    {
        [Header("Showcase")]
        public bool autoRotate = true;
        [Range(-90,90)] public float degreesPerSecond = 18f;
        [Range(0,10)] public float resumeDelay = 2.5f;
        [Range(0,0.08f)] public float floatHeight = 0.028f;
        [Range(0,4)] public float floatSpeed = 1.4f;
        float spin, resumeTime;
        bool paused;
        Vector3 restPosition;

        [Header("Tilt limits in degrees")]
        [Range(0, 80)] public float maxYaw = 60f;
        [Range(0, 60)] public float maxPitch = 18f;
        [Range(0, 0.15f)] public float rotateSpeed = 0.045f;
        [Range(1, 25)] public float damping = 8f;

        [Header("Idle motion in degrees")]
        public Vector3 idleEuler = Vector3.zero;
        [Range(0, 10)] public float idleSwayAmplitude = 2f;
        [Range(0, 10)] public float idlePitchAmplitude = 1f;
        [Range(0, 3)] public float idleSwaySpeed = 0.5f;

        [Header("Zoom")]
        public float zoomSpeed = 2f;
        public float minZoom = 2.0f;
        public float maxZoom = 6.0f;
        public float defaultZoom = 3.4f;

        bool heldAngle;
        float targetYaw;
        float targetPitch;
        float yaw;
        float pitch;
        float dist;

        Camera cam;
        Vector3 camBase;

        void Start()
        {
            restPosition = transform.localPosition;
            cam = Camera.main;
            dist = defaultZoom;
            if (cam != null)
            {
                camBase = cam.transform.position;
                camBase.z = -defaultZoom;
                cam.transform.position = camBase;
            }
        }

        // Limit the final angle including the rest pose, even when editing limits live.
        static float Tilt(ref float target, float current, float rest, float sway, float limit, float blend)
        {
            float min = -limit - rest, max = limit - rest;
            target = Mathf.Clamp(target, min, max);
            float goal = Mathf.Clamp(target + sway, min, max);
            return Mathf.Clamp(Mathf.Lerp(current, goal, blend), min, max);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space)) paused = !paused;
            // Freeze the turntable while inspecting the card, including its back.
            if (Input.GetMouseButton(0))
            {
                if (!heldAngle) { targetYaw = yaw; targetPitch = pitch; }
                heldAngle = true;
                resumeTime = Time.time + resumeDelay;
                float dx = Input.GetAxis("Mouse X");
                float dy = Input.GetAxis("Mouse Y");
                targetYaw += dx * rotateSpeed * 60f;
                targetPitch += dy * rotateSpeed * 60f;

            }

            // 滚轮缩放
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.0001f && cam != null)
            {
                dist = Mathf.Clamp(dist - scroll * zoomSpeed, minZoom, maxZoom);
            }

            // R 复位
            if (Input.GetKeyDown(KeyCode.R))
            {
                heldAngle = false;
                spin = 0;
                paused = false;
                resumeTime = Time.time + resumeDelay;
                targetYaw = 0f;
                targetPitch = 0f;
                dist = defaultZoom;
            }

            bool running = autoRotate && !paused && !Input.GetMouseButton(0) && Time.time >= resumeTime;
            if (running)
            {
                // Bake the manual yaw into the turntable so resuming never snaps back.
                if (heldAngle)
                {
                    spin += yaw;
                    yaw = targetYaw = targetPitch = 0;
                    heldAngle = false;
                }
                spin = Mathf.Repeat(spin + degreesPerSecond * Time.deltaTime, 360f);
            }
            transform.localPosition = restPosition + Vector3.up * (floatHeight * Mathf.Sin(Time.time * floatSpeed));
            float t = Time.time * idleSwaySpeed;
            float swayX = (heldAngle || paused) ? 0 : Mathf.Sin(t) * idleSwayAmplitude;
            float swayY = (heldAngle || paused) ? 0 : Mathf.Sin(t * 1.3f + 1f) * idlePitchAmplitude;
            float blend = 1f - Mathf.Exp(-damping * Time.deltaTime);
            yaw = Tilt(ref targetYaw, yaw, idleEuler.y, swayX, maxYaw, blend);
            pitch = Tilt(ref targetPitch, pitch, idleEuler.x, swayY, maxPitch, blend);
            transform.localRotation = Quaternion.Euler(idleEuler + new Vector3(pitch, spin + yaw, 0f));

            if (cam != null)
            {
                Vector3 pos = camBase;
                pos.z = -dist;
                cam.transform.position = pos;
            }
        }
    }
}

