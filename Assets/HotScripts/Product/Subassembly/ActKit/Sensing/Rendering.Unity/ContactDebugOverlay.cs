using System;
using System.Collections.Generic;
using ActKit.Data;
using UnityEngine;

namespace ActKit.Sensing
{
    /// <summary>
    /// 调试用的框显示层：在 Game 视图中把 <see cref="ContactWorld"/> 所有启用参与者的当前框画成半透明色块加描边，按通道着色；
    /// 同时在 Gizmos 中绘制同样的框，供 Scene 视图查看。
    /// 只读取管理器与参与者的状态，不参与检测。绘制用的子物体由本组件创建和销毁，所在物体应保持单位缩放。
    /// </summary>
    public sealed class ContactDebugOverlay : MonoBehaviour
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 色块相对描边颜色的不透明度系数。
        private const float FillAlpha = .3f;

        // 调试层跨帧复用的色块与各通道的描边色。
        private readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
        private readonly Dictionary<string, Color> channelColors = new Dictionary<string, Color>(StringComparer.Ordinal);
        // 当前可视化的检测实例，通过 Bind 换绑。
        private ContactWorld world;
        // 判定平面像素到 Unity 单位的换算系数，即 1 / pixelsPerUnit。
        private float unitsPerPixel = 1f;
        // 返回参与者锚点的 Unity 世界坐标。清版场景需要把纵深与高度叠加到画面 y 上，因此由使用方提供。
        private Func<BoxBody, Vector3> originOf;
        // 首次绘制时创建，随本组件释放的白色纹理与精灵。
        private Texture2D pixelTexture;
        private Sprite pixelSprite;
        // 本次绘制已占用的池中渲染器数量。
        private int used;

        /// <summary>为 false 时隐藏 Game 视图中的全部框。不影响 Gizmos 绘制。</summary>
        public bool Visible { get; set; } = true;

        /// <summary>为 false 时不在 Gizmos 中绘制框。与 <see cref="Visible"/> 互相独立。</summary>
        public bool GizmosVisible { get; set; } = true;

        /// <summary>绘制使用的排序序号，应高于角色精灵。</summary>
        public int SortingOrder { get; set; } = short.MaxValue;

        /// <summary>可选材质；为 null 时使用 SpriteRenderer 的默认材质（URP 2D 下受 2D 光照影响）。</summary>
        public Material Material { get; set; }

        /// <summary>
        /// 绑定管理器。省略 <paramref name="originOf"/> 时按像素比例将 <see cref="BoxBody.Position"/> 换算为世界坐标。
        /// </summary>
        public void Bind(ContactWorld world, float pixelsPerUnit, Func<BoxBody, Vector3> originOf = null)
        {
            if (!(pixelsPerUnit > 0f)) throw new ArgumentOutOfRangeException(nameof(pixelsPerUnit));
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            unitsPerPixel = 1f / pixelsPerUnit;
            this.originOf = originOf;
        }

        /// <summary>指定通道的颜色。未指定的通道按名称散列出固定色相。</summary>
        public void SetChannelColor(string channel, Color color) => channelColors[channel] = color;

        /// <summary>按管理器当前状态重画。默认在 LateUpdate 中自动调用。</summary>
        public void Redraw()
        {
            used = 0;
            if (Visible && world != null)
            {
                foreach (var body in world.Bodies)
                {
                    if (!body.Enabled) continue;
                    var origin = OriginOf(body);
                    foreach (var box in body.CurrentBoxes)
                        DrawBox(WorldRect(body, box, origin), origin.z, ColorOf(box.Channel));
                }
            }
            for (int i = used; i < pool.Count; i++) pool[i].enabled = false;
        }

        private void LateUpdate() => Redraw();

        private void OnDrawGizmos()
        {
            if (!GizmosVisible || world == null) return;
            var previous = Gizmos.color;
            foreach (var body in world.Bodies)
            {
                if (!body.Enabled) continue;
                var origin = OriginOf(body);
                foreach (var box in body.CurrentBoxes)
                {
                    var rect = WorldRect(body, box, origin);
                    var center = new Vector3(rect.center.x, rect.center.y, origin.z);
                    var size = new Vector3(rect.width, rect.height, 0f);
                    var color = ColorOf(box.Channel);
                    Gizmos.color = new Color(color.r, color.g, color.b, color.a * FillAlpha);
                    Gizmos.DrawCube(center, size);
                    Gizmos.color = color;
                    Gizmos.DrawWireCube(center, size);
                }
            }
            Gizmos.color = previous;
        }

        private Vector3 OriginOf(BoxBody body) =>
            originOf != null ? originOf(body) : (Vector3)(body.Position * unitsPerPixel);

        // 把参与者的一个框按朝向镜像后换算为以 origin 为锚点的世界矩形。
        private Rect WorldRect(BoxBody body, FrameBox box, Vector3 origin)
        {
            var local = box.Oriented(body.Facing);
            return new Rect(origin.x + local.x * unitsPerPixel, origin.y + local.y * unitsPerPixel,
                local.width * unitsPerPixel, local.height * unitsPerPixel);
        }

        private void OnDestroy()
        {
            Release(pixelSprite);
            Release(pixelTexture);
        }

        // 编辑器非播放状态下不允许 Destroy，需改用 DestroyImmediate。
        private static void Release(UnityEngine.Object target)
        {
            if (!target) return;
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }

        // 一个框由一块半透明填充和四条一像素宽的描边组成。
        private void DrawBox(Rect rect, float z, Color color)
        {
            float line = unitsPerPixel;
            Place(rect, z, new Color(color.r, color.g, color.b, color.a * FillAlpha));
            Place(new Rect(rect.xMin, rect.yMin, rect.width, line), z, color);
            Place(new Rect(rect.xMin, rect.yMax - line, rect.width, line), z, color);
            Place(new Rect(rect.xMin, rect.yMin, line, rect.height), z, color);
            Place(new Rect(rect.xMax - line, rect.yMin, line, rect.height), z, color);
        }

        private void Place(Rect rect, float z, Color color)
        {
            var target = Rent();
            target.color = color;
            target.transform.position = new Vector3(rect.x, rect.y, z);
            target.transform.localScale = new Vector3(rect.width, rect.height, 1f);
        }

        private SpriteRenderer Rent()
        {
            if (used < pool.Count)
            {
                var reused = pool[used++];
                reused.enabled = true;
                reused.sortingOrder = SortingOrder;
                return reused;
            }
            if (!pixelSprite)
            {
                // 1×1 白色像素，锚点在左下角，缩放即可铺满任意矩形。
                pixelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                pixelTexture.SetPixel(0, 0, Color.white);
                pixelTexture.Apply();
                pixelSprite = Sprite.Create(pixelTexture, new Rect(0, 0, 1, 1), Vector2.zero, 1f);
            }
            var child = new GameObject("Box " + pool.Count);
            child.transform.SetParent(transform, false);
            var created = child.AddComponent<SpriteRenderer>();
            created.sprite = pixelSprite;
            if (Material) created.sharedMaterial = Material;
            created.sortingOrder = SortingOrder;
            pool.Add(created);
            used++;
            return created;
        }

        private Color ColorOf(string channel)
        {
            if (channelColors.TryGetValue(channel, out var color)) return color;
            // FNV-1a 散列，保证同一通道名在每次运行中颜色一致。
            uint hash = 2166136261;
            foreach (char c in channel) hash = (hash ^ c) * 16777619;
            color = Color.HSVToRGB(hash % 360 / 360f, .75f, 1f);
            channelColors[channel] = color;
            return color;
        }
    }
}
