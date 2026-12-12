using UnityEngine;
using UnityEngine.UI;

namespace Xease.UI
{
    /// <summary>在现有 UI 根上短暂显示主流程操作未生效的原因，不入面板栈或拦截点击。</summary>
    internal sealed class FlowFeedback : MonoBehaviour
    {
        // 提示停留时间，单位为真实秒，暂停游戏时仍会消失。
        const float Duration = 2f;
        // 提示字号，按根 Canvas 的设计分辨率缩放。
        const int FontSize = 36;

        // 提示归 UI 根所有，重复点击只替换文字和截止时间。
        Text _label;
        float _expires;

        /// <summary>失败时原面板可能已随状态切换销毁，因此只使用仍在运行的 UI 根。</summary>
        internal static void Show(Canvas root, FlowResult result)
        {
            G.LogWarning($"主流程操作未生效，结果 {result.Status}，原因 {result.Reason}");
            if (root == null)
                return;

            var feedback = root.GetComponentInChildren<FlowFeedback>();
            if (feedback == null)
            {
                var host = new GameObject(nameof(FlowFeedback), typeof(RectTransform));
                host.layer = root.gameObject.layer;
                host.transform.SetParent(root.transform, false);
                feedback = host.AddComponent<FlowFeedback>();
            }
            feedback._expires = Time.unscaledTime + Duration;
            feedback._label.text = result.Reason switch
            {
                FlowReason.NotOnMain => "请先返回主页再开战",
                FlowReason.NotInBattle => "当前不在战斗中",
                FlowReason.WorldNotReleased => "上一场战斗尚未结束",
                FlowReason.WorldNotActive => "战斗尚未就绪，请稍后重试",
                FlowReason.RecoveryFailed => "返回主页失败，请重新进入游戏",
                _ => "切换失败，请重试"
            };
        }

        void Awake()
        {
            // 面板有各自的排序层，提示在其上方绘制，不添加射线检测组件。
            var overlay = gameObject.AddComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = short.MaxValue;
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(0.05f, 0.68f);
            rect.anchorMax = new Vector2(0.95f, 0.82f);
            rect.sizeDelta = Vector2.zero;
            _label = gameObject.AddComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = FontSize;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.raycastTarget = false;
            gameObject.AddComponent<Outline>();
        }

        void Update()
        {
            if (Time.unscaledTime >= _expires)
                Destroy(gameObject);
        }
    }
}
