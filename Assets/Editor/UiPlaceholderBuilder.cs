using System.IO;
using SchoolTheTeach.Encounter;
using SchoolTheTeach.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SchoolTheTeach.EditorTools
{
    // Membuat placeholder UI: panel pause, panel menang, panel kalah.
    // Hierarki hanya dibuat kalau belum ada, supaya tombol yang sudah disusun di Inspector tidak hilang.
    public static class UiPlaceholderBuilder
    {
        const string CanvasName = "GameUiCanvas";
        const string FlagPath = "Temp/build-ui.flag";

        [InitializeOnLoadMethod]
        static void RunOnceAfterCompile()
        {
            if (!File.Exists(FlagPath)) return;
            File.Delete(FlagPath);
            EditorApplication.delayCall += Build;
        }

        [MenuItem("Tools/School the Teach/Build UI Placeholder")]
        public static void Build()
        {
            var scene = EditorSceneManager.GetActiveScene();

            if (GameObject.Find(CanvasName) != null)
            {
                Debug.Log("[UiPlaceholder] " + CanvasName + " sudah ada, dilewati. Hapus dulu kalau mau dibuat ulang.");
                return;
            }

            var canvasGo = new GameObject(CanvasName);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            var pause = CreatePanel(canvasGo.transform, "PausePanel", "PAUSED",
                new[]
                {
                    new ActionPanel.Entry { action = PanelAction.Resume, label = "Resume" },
                    new ActionPanel.Entry { action = PanelAction.Settings, label = "Settings" },
                    new ActionPanel.Entry { action = PanelAction.Retry, label = "Restart" },
                    new ActionPanel.Entry { action = PanelAction.MainMenu, label = "Main Menu" },
                });

            var win = CreatePanel(canvasGo.transform, "WinPanel", "YOU WIN",
                new[]
                {
                    new ActionPanel.Entry { action = PanelAction.Retry, label = "Retry" },
                    new ActionPanel.Entry { action = PanelAction.MainMenu, label = "Main Menu" },
                });

            var lose = CreatePanel(canvasGo.transform, "LosePanel", "YOU LOSE",
                new[]
                {
                    new ActionPanel.Entry { action = PanelAction.MainMenu, label = "Main Menu" },
                    new ActionPanel.Entry { action = PanelAction.Retry, label = "Retry" },
                });

            var ui = canvasGo.AddComponent<GameUi>();
            SetRef(ui, "runner", Object.FindObjectOfType<BlockRunner>());
            SetRef(ui, "pausePanel", pause);
            SetRef(ui, "winPanel", win);
            SetRef(ui, "losePanel", lose);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[UiPlaceholder] Selesai: pause, win, lose. Semua tombol diatur di ActionPanel masing-masing.");
        }

        static ActionPanel CreatePanel(Transform parent, string name, string title, ActionPanel.Entry[] actions)
        {
            var panelGo = new GameObject(name);
            panelGo.transform.SetParent(parent, false);

            var panelRect = panelGo.AddComponent<RectTransform>();
            Stretch(panelRect);

            var backdrop = panelGo.AddComponent<Image>();
            backdrop.color = new Color(0f, 0f, 0f, 0.72f);

            var titleText = CreateText(panelGo.transform, "Title", title, 72);
            var titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0.5f, 1f);
            titleRect.anchorMax = new Vector2(0.5f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -180f);
            titleRect.sizeDelta = new Vector2(900f, 110f);
            titleText.alignment = TextAnchor.MiddleCenter;

            var listGo = new GameObject("Buttons");
            listGo.transform.SetParent(panelGo.transform, false);

            var listRect = listGo.AddComponent<RectTransform>();
            listRect.anchorMin = new Vector2(0.5f, 0.5f);
            listRect.anchorMax = new Vector2(0.5f, 0.5f);
            listRect.pivot = new Vector2(0.5f, 0.5f);
            listRect.anchoredPosition = new Vector2(0f, -60f);
            listRect.sizeDelta = new Vector2(480f, 0f);

            var layout = listGo.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = listGo.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var template = CreateButton(listGo.transform, "ButtonTemplate");
            template.gameObject.SetActive(false);

            var panel = panelGo.AddComponent<ActionPanel>();
            SetRef(panel, "buttonRoot", listGo.transform);
            SetRef(panel, "buttonTemplate", template);
            SetActions(panel, actions);

            return panel;
        }

        static Button CreateButton(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(480f, 72f);

            var image = go.AddComponent<Image>();
            image.color = new Color(0.16f, 0.16f, 0.19f, 0.95f);

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;

            var layout = go.AddComponent<LayoutElement>();
            layout.preferredHeight = 72f;
            layout.preferredWidth = 480f;

            var label = CreateText(go.transform, "Label", "Button", 34);
            var labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            label.alignment = TextAnchor.MiddleCenter;

            return button;
        }

        static Text CreateText(Transform parent, string name, string content, int size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();

            var text = go.AddComponent<Text>();
            text.text = content;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = Color.white;
            text.raycastTarget = false;

            return text;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static void SetActions(ActionPanel panel, ActionPanel.Entry[] actions)
        {
            var so = new SerializedObject(panel);
            var list = so.FindProperty("actions");
            list.arraySize = actions.Length;

            for (int i = 0; i < actions.Length; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("action").enumValueIndex = (int)actions[i].action;
                element.FindPropertyRelative("label").stringValue = actions[i].label;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);

            if (property == null)
            {
                Debug.LogError("[UiPlaceholder] field " + field + " tidak ditemukan di " + target.name);
                return;
            }

            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
