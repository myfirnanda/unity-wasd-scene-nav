using UnityEditor;
using UnityEngine;

namespace Firnanda.WasdSceneNav
{
    // Klik kanan sekali (bukan tahan) buat toggle mode navigasi WASD ON/OFF
    // selagi Scene View lagi focus. Beda dari flythrough bawaan Unity yang
    // butuh klik kanan ditahan terus.
    [InitializeOnLoad]
    public static class SceneViewFreeLook
    {
        const float ClickDragThreshold = 4f; // pixel, buat bedain klik vs drag (biar nggak bentrok sama flythrough/orbit bawaan)
        const float MoveSpeed = 10f;         // unit Unity per detik
        const float BoostMultiplier = 3f;    // dikali speed pas Shift ditahan

        static bool navModeActive;
        static bool wDown, aDown, sDown, dDown, qDown, eDown, shiftDown;
        static Vector2 rightMouseDownPos;
        static bool rightMouseTrackingClick;
        static bool suppressNextContextClick;
        static double lastTime;

        static SceneViewFreeLook()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            EditorApplication.update += OnUpdate;
            lastTime = EditorApplication.timeSinceStartup;
        }

        static void OnSceneGUI(SceneView sceneView)
        {
            Event e = Event.current;

            Diagnostics.Record(e);

            if (e.type == EventType.MouseDown && e.button == 1)
            {
                rightMouseDownPos = e.mousePosition;
                rightMouseTrackingClick = true;
                suppressNextContextClick = false;
            }
            else if (e.type == EventType.MouseDrag && e.button == 1)
            {
                rightMouseTrackingClick = false; // udah gerak = drag (flythrough/orbit bawaan), batalin toggle
            }
            else if (e.type == EventType.MouseUp && e.button == 1 && rightMouseTrackingClick)
            {
                rightMouseTrackingClick = false;
                float dragDist = Vector2.Distance(e.mousePosition, rightMouseDownPos);
                if (dragDist < ClickDragThreshold)
                {
                    navModeActive = !navModeActive;
                    if (navModeActive)
                    {
                        lastTime = EditorApplication.timeSinceStartup; // reset biar deltaTime pertama nggak melonjak
                    }
                    else
                    {
                        wDown = aDown = sDown = dDown = qDown = eDown = shiftDown = false;
                    }

                    // JANGAN e.Use() di sini. Unity's ShortcutManager (Trigger.HandleKeyEvent) mengabaikan
                    // event bertipe Used, jadi meng-consume MouseUp bikin clutch shortcut "Fly Mode" (Mouse1)
                    // nggak pernah menerima stage End -> CameraFlyModeContext tetap active selamanya, dan
                    // W/A/S/D + Q/E bawaan Unity terus jalan walau klik kanan udah dilepas.
                    suppressNextContextClick = true;
                    sceneView.Repaint();
                }
            }
            else if (e.type == EventType.ContextClick && suppressNextContextClick)
            {
                // Tekan context menu yang muncul dari klik kanan yang barusan dipakai buat toggle.
                // Aman di-consume: ContextClick bukan event yang dipakai ShortcutManager.
                suppressNextContextClick = false;
                e.Use();
            }

            if (navModeActive && (e.type == EventType.KeyDown || e.type == EventType.KeyUp))
            {
                bool isDown = e.type == EventType.KeyDown;
                switch (e.keyCode)
                {
                    case KeyCode.W: wDown = isDown; e.Use(); break;
                    case KeyCode.A: aDown = isDown; e.Use(); break;
                    case KeyCode.S: sDown = isDown; e.Use(); break;
                    case KeyCode.D: dDown = isDown; e.Use(); break;
                    case KeyCode.E: eDown = isDown; e.Use(); break;
                    case KeyCode.Q: qDown = isDown; e.Use(); break;
                    case KeyCode.LeftShift:
                    case KeyCode.RightShift:
                        shiftDown = isDown;
                        break;
                }
            }

            DrawIndicator(sceneView);
        }

        static void DrawIndicator(SceneView sceneView)
        {
            Handles.BeginGUI();
            var style = new GUIStyle(EditorStyles.boldLabel);
            style.normal.textColor = navModeActive ? Color.green : Color.gray;
            GUI.Label(new Rect(10, sceneView.position.height - 60, 420, 20),
                navModeActive ? "WASD NAV: ON (klik kanan buat matiin)" : "WASD NAV: OFF (klik kanan buat nyalain)",
                style);

            // Diagnostik sementara: tampilkan state live biar ketahuan event mana yang nyampe.
            var diag = new GUIStyle(EditorStyles.label);
            diag.normal.textColor = Color.yellow;
            GUI.Label(new Rect(10, sceneView.position.height - 40, 420, 20),
                $"keys W{(wDown ? 1 : 0)} A{(aDown ? 1 : 0)} S{(sDown ? 1 : 0)} D{(dDown ? 1 : 0)} " +
                $"Q{(qDown ? 1 : 0)} E{(eDown ? 1 : 0)} | keyDownSeen={Diagnostics.keyDownSeen} " +
                $"| focus={(EditorWindow.focusedWindow == sceneView ? "SceneView" : "OTHER")}",
                diag);
            Handles.EndGUI();
        }

        static void OnUpdate()
        {
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv == null || EditorWindow.focusedWindow != sv || !navModeActive) return;

            double now = EditorApplication.timeSinceStartup;
            float deltaTime = (float)(now - lastTime);
            lastTime = now;

            Vector3 move = ComputeMove(sv.camera.transform, deltaTime);
            if (move != Vector3.zero)
            {
                sv.pivot += move;
                sv.Repaint();
            }
        }

        // Diagnostik sementara -- dilepas lagi begitu akar masalahnya ketahuan.
        internal static class Diagnostics
        {
            internal static int keyDownSeen;

            internal static void Record(Event e)
            {
                if (e.type == EventType.KeyDown || e.type == EventType.KeyUp)
                {
                    switch (e.keyCode)
                    {
                        case KeyCode.W:
                        case KeyCode.A:
                        case KeyCode.S:
                        case KeyCode.D:
                        case KeyCode.Q:
                        case KeyCode.E:
                            if (e.type == EventType.KeyDown) keyDownSeen++;
                            Debug.Log($"[WasdNav-DIAG] {e.type} {e.keyCode} | navMode={(navModeActive ? "ON" : "OFF")}");
                            break;
                    }
                }
                else if (e.button == 1 &&
                         (e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.ContextClick))
                {
                    Debug.Log($"[WasdNav-DIAG] {e.type} button=1 | navMode={(navModeActive ? "ON" : "OFF")}");
                }
                else if (e.type == EventType.ContextClick)
                {
                    Debug.Log($"[WasdNav-DIAG] ContextClick | navMode={(navModeActive ? "ON" : "OFF")}");
                }
            }
        }

        static Vector3 ComputeMove(Transform camTransform, float deltaTime)
        {
            Vector3 dir = Vector3.zero;
            if (wDown) dir += camTransform.forward;
            if (sDown) dir -= camTransform.forward;
            if (dDown) dir += camTransform.right;
            if (aDown) dir -= camTransform.right;
            if (eDown) dir += Vector3.up;
            if (qDown) dir -= Vector3.up;

            if (dir == Vector3.zero) return Vector3.zero;

            float speed = MoveSpeed * (shiftDown ? BoostMultiplier : 1f);
            return dir.normalized * speed * deltaTime;
        }
    }
}
