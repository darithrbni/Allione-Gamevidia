using SchoolTheTeach.Scientia;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SchoolTheTeach.EditorTools
{
    /// <summary>Membuat UI Scientia dan prefab Wonder Orb lewat menu, supaya tidak perlu disusun manual.</summary>
    public static class ScientiaBuilder
    {
        private const string OrbPrefabPath = "Assets/Prefabs/Projectile/WonderOrb.prefab";
        private const string CircleSpritePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Circle.png";
        private const string PanelSprite = "UI/Skin/UISprite.psd";

        private static readonly Color OrbColor = new Color(0.55f, 0.9f, 1f);
        private static readonly Color InkColor = new Color(0.15f, 0.15f, 0.2f);

        [MenuItem("Tools/School the Teach/Create Scientia UI")]
        public static void CreateTriviaPanel()
        {
            Canvas canvas = FindScreenCanvas();
            if (canvas == null)
            {
                EditorUtility.DisplayDialog("Create Scientia UI",
                    "Belum ada Canvas Screen Space di scene. Buat dulu lewat GameObject > UI > Canvas.", "OK");
                return;
            }

            RectTransform root = CreateRect("TriviaPanel", canvas.transform);
            Stretch(root, 0f);
            TriviaPanel panel = root.gameObject.AddComponent<TriviaPanel>();

            Image dimmer = CreateImage("Dimmer", root, new Color(0.05f, 0.07f, 0.16f, 0.45f));
            Stretch(dimmer.rectTransform, 0f);

            RectTransform content = CreateRect("Content", root);
            Place(content, new Vector2(1f, 0.5f), new Vector2(-60f, 0f), new Vector2(440f, 240f));

            // Mengikuti mockup: soal di atas, garis jawaban di bawahnya, centang di kanan.
            Image card = CreateImage("QuestionCard", content, Color.white, PanelSprite);
            Place(card.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(440f, 170f));

            TMP_Text question = CreateText("QuestionText", card.rectTransform, 40f, InkColor);
            Place(question.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(400f, 70f));
            question.text = "5 × 6 =";

            TMP_InputField answer = CreateAnswerInput(card.rectTransform);
            Place((RectTransform)answer.transform, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(200f, 60f));

            Image check = CreateImage("CheckMark", card.rectTransform, new Color(0.3f, 0.8f, 0.4f), "UI/Skin/Checkmark.psd");
            Place(check.rectTransform, new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(64f, 64f));

            // Kotak timer di bawah kartu, sedikit lebih sempit dan rata kanan seperti mockup.
            Image timerBox = CreateImage("TimerBox", content, new Color(0.12f, 0.12f, 0.18f, 0.9f), PanelSprite);
            Place(timerBox.rectTransform, new Vector2(1f, 0f), Vector2.zero, new Vector2(360f, 56f));

            Image timerFill = CreateImage("TimerFill", timerBox.rectTransform, Color.white, PanelSprite);
            timerFill.type = Image.Type.Filled;
            timerFill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(timerFill.rectTransform, 8f);

            TMP_Text timerText = CreateText("TimerText", timerBox.rectTransform, 30f, Color.white);
            Stretch(timerText.rectTransform, 0f);
            timerText.text = "10";

            AssignReferences(panel,
                ("content", content),
                ("questionCard", card),
                ("questionText", question),
                ("answerInput", answer),
                ("checkMark", check),
                ("timerFill", timerFill),
                ("timerText", timerText));

            // Nonaktif supaya tidak menutupi Game view; aktifkan untuk mengedit. Saat Play panel menyalakan dirinya sendiri.
            root.gameObject.SetActive(false);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Create Scientia UI");
            Selection.activeGameObject = root.gameObject;
        }

        [MenuItem("Tools/School the Teach/Create Wonder Orb Prefab")]
        public static void CreateWonderOrbPrefab()
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(OrbPrefabPath) != null;
            if (exists && !EditorUtility.DisplayDialog("Create Wonder Orb Prefab", "Prefab WonderOrb sudah ada. Timpa?", "Timpa", "Batal"))
                return;

            var orb = new GameObject("WonderOrb");
            orb.transform.localScale = Vector3.one * 0.35f;

            var sprite = orb.AddComponent<SpriteRenderer>();
            sprite.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);
            sprite.color = OrbColor;

            var trail = orb.AddComponent<TrailRenderer>();
            trail.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            trail.time = 0.25f;
            trail.widthMultiplier = 0.3f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.colorGradient = FadingGradient(OrbColor);
            trail.numCapVertices = 4;

            orb.AddComponent<WonderOrb>();

            PrefabUtility.SaveAsPrefabAsset(orb, OrbPrefabPath);
            Object.DestroyImmediate(orb);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(OrbPrefabPath);
        }

        // ------------------------------------------------------------------
        // Helper
        // ------------------------------------------------------------------

        private static Canvas FindScreenCanvas()
        {
            // Canvas World Space (mis. health bar di atas kepala musuh) dilewati.
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.isRootCanvas && canvas.renderMode != RenderMode.WorldSpace)
                    return canvas;
            }

            return null;
        }

        private static TMP_InputField CreateAnswerInput(Transform parent)
        {
            var resources = new TMP_DefaultControls.Resources
            {
                inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd")
            };

            GameObject inputObject = TMP_DefaultControls.CreateInputField(resources);
            inputObject.name = "AnswerInput";
            inputObject.transform.SetParent(parent, false);

            TMP_InputField input = inputObject.GetComponent<TMP_InputField>();
            input.characterLimit = 30;
            input.textComponent.fontSize = 34f;
            input.textComponent.alignment = TextAlignmentOptions.Center;
            input.textComponent.color = InkColor;
            ((TMP_Text)input.placeholder).text = string.Empty;

            // Gaya isian seperti mockup: latar transparan, hanya garis bawah.
            inputObject.GetComponent<Image>().color = Color.clear;
            Image underline = CreateImage("Underline", inputObject.transform, InkColor);
            Place(underline.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(120f, 4f));

            return input;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image CreateImage(string name, Transform parent, Color color, string builtinSprite = null)
        {
            Image image = CreateRect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;

            if (builtinSprite != null)
            {
                image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(builtinSprite);
                image.type = image.hasBorder ? Image.Type.Sliced : Image.Type.Simple;
            }

            return image;
        }

        private static TMP_Text CreateText(string name, Transform parent, float fontSize, Color color)
        {
            TextMeshProUGUI text = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>Anchor dan pivot di titik yang sama, lalu geser sejauh position dari titik itu.</summary>
        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect, float padding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        private static void AssignReferences(Object target, params (string field, Object value)[] references)
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, Object value) in references)
                serialized.FindProperty(field).objectReferenceValue = value;

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Gradient FadingGradient(Color color)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }
    }
}
