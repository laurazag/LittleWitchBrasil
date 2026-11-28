using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LittleWitchBrasil.Runtime
{
    public sealed class CommunityIntro : MonoBehaviour
    {
        private const float Duration = 5.5f;
        private const float Fade = 0.35f;
        private Action<GameObject> proceed;
        private GameObject transitionSender;
        private Texture2D logo;
        private Texture2D credit;
        private bool visible;
        private bool completed;
        private bool allowTransition;
        private int firstFrame;
        private float startTime;

        private static bool IsStudioIntro(MonoBehaviour owner, string message)
        {
            return message == "OpenTitleScene" && owner.gameObject.scene.buildIndex == 0;
        }

        public static void Attach(MonoBehaviour owner, string message, Action<GameObject> proceed)
        {
            if (!IsStudioIntro(owner, message) || owner.GetComponent<CommunityIntro>() != null)
                return;

            Texture2D logo = null;
            Texture2D credit = null;
            try
            {
                logo = ReadImage("LittleWitchBrasil.Logo.png");
                credit = ReadImage("LittleWitchBrasil.Credito.png");
                var intro = owner.gameObject.AddComponent<CommunityIntro>();
                intro.proceed = proceed;
                intro.logo = logo;
                intro.credit = credit;
                intro.firstFrame = Time.frameCount;
            }
            catch (Exception error)
            {
                if (logo != null) Destroy(logo);
                if (credit != null) Destroy(credit);
                Debug.LogWarning("[Little Witch Brasil] Intro opcional indisponível: " + error.Message);
            }
        }

        public static bool Intercept(MonoBehaviour owner, string message, GameObject sender)
        {
            if (!IsStudioIntro(owner, message)) return false;
            var intro = owner.GetComponent<CommunityIntro>();
            if (intro == null) return false;
            if (intro.allowTransition)
            {
                intro.allowTransition = false;
                return false;
            }
            if (!intro.visible && !intro.completed)
            {
                intro.visible = true;
                intro.transitionSender = sender;
                intro.startTime = Time.unscaledTime;
                intro.firstFrame = Time.frameCount;
            }
            return true;
        }

        private void Update()
        {
            if (completed || proceed == null) return;
            bool skip = Time.frameCount > firstFrame && SkipPressed();
            if (!visible)
            {
                if (skip) proceed(gameObject);
                return;
            }
            if (skip || Time.unscaledTime - startTime >= Duration)
            {
                completed = true;
                allowTransition = true;
                proceed(transitionSender);
            }
        }

        private static bool SkipPressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null &&
                (keyboard.escapeKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame ||
                 keyboard.enterKey.wasPressedThisFrame || keyboard.zKey.wasPressedThisFrame))
                return true;
            foreach (var pad in Gamepad.all)
            {
                if (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame)
                    return true;
            }
            return false;
        }

        private void OnGUI()
        {
            if (!visible || Event.current.type != EventType.Repaint) return;
            Color original = GUI.color;
            int depth = GUI.depth;
            GUI.depth = -100;
            GUI.color = new Color32(30, 24, 27, 255);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            if (!completed)
            {
                float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
                float elapsed = Time.unscaledTime - startTime;
                float alpha = Mathf.Clamp01(Mathf.Min(elapsed, Duration - elapsed) / Fade);
                GUI.color = new Color(1, 1, 1, alpha);
                DrawCentered(logo, 0.43f, 390f * scale);
                DrawCentered(credit, 0.73f, 1050f * scale);
            }
            GUI.color = original;
            GUI.depth = depth;
        }

        private static void DrawCentered(Texture2D texture, float y, float width)
        {
            float height = width * texture.height / texture.width;
            GUI.DrawTexture(new Rect((Screen.width - width) / 2, Screen.height * y - height / 2, width, height), texture);
        }

        private static Texture2D ReadImage(string filename)
        {
            byte[] png; using (var stream = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("LittleWitchBrasil." + filename)) { if (stream == null) throw new FileNotFoundException(filename); using (var output = new MemoryStream()) { stream.CopyTo(output); png = output.ToArray(); } }
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(texture, png, true))
            {
                Destroy(texture);
                throw new InvalidDataException(filename);
            }
            texture.filterMode = FilterMode.Bilinear;
            return texture;
        }

        private void OnDestroy()
        {
            if (logo != null) Destroy(logo);
            if (credit != null) Destroy(credit);
        }
    }
}
