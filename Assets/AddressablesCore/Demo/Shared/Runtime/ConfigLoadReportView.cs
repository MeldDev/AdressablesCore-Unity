using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MeldDev.AddressablesCore.Demo
{
    public sealed class ConfigLoadReportView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _text;

        public static ConfigLoadReportView CreateDefault()
        {
            var canvasObject = new GameObject("Addressables Demo Canvas");
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();

            var textObject = new GameObject("Config Load Report");
            textObject.transform.SetParent(canvasObject.transform, false);

            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = 22;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.color = Color.white;
            text.raycastTarget = false;

            var rectTransform = text.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0f, 1f);
            rectTransform.anchorMax = new Vector2(0f, 1f);
            rectTransform.pivot = new Vector2(0f, 1f);
            rectTransform.anchoredPosition = new Vector2(24f, -24f);
            rectTransform.sizeDelta = new Vector2(720f, 220f);

            var view = canvasObject.AddComponent<ConfigLoadReportView>();
            view._text = text;
            return view;
        }

        public void Show(IReadOnlyList<ConfigLoadReport> reports)
        {
            if (_text == null)
                return;

            var builder = new StringBuilder();
            builder.AppendLine("Addressables config load report");

            foreach (var report in reports)
                builder.AppendLine($"{report.ConfigName}: {report.ElapsedMilliseconds} ms");

            _text.text = builder.ToString();
        }
    }
}
