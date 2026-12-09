using System;
using ActKit.Data;
using ActKit.Playback;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Xease.CoreGame
{
    /// <summary>序列帧 View 的 Unity 表现，将实体变换和帧内偏移分别应用到父子节点。</summary>
    public sealed partial class FrameSequenceViewWrapper : IViewGameObjectHolder
    {
        //////////////////////////////////////////////////////////////////////////
        /// IViewGameObjectHolder:

        /// <summary>由实体控制位置、旋转、缩放和显隐的根节点。</summary>
        public GameObject Instance => _root;

        //////////////////////////////////////////////////////////////////////////
        /// ViewWrapperBase:override

        /// <summary>图集已绑定且渲染节点仍有效时可显示当前帧。</summary>
        public override bool IsReady => _frameView != null && _sprites != null;

        // 源纹理和资源句柄仍由提供图集的一方持有。
        protected override void ReleaseOwnedAsset()
        {
            if (_frameView != null)
                _frameView.Renderer.sprite = null;
            _frameView = null;

            _sprites?.Dispose();
            _sprites = null;
            if (_root != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(_root);
                else
                    Object.DestroyImmediate(_root);
            }
            _root = null;
        }

        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 根节点接收实体位姿，子节点只接收当前帧的翻转和局部偏移。
        private GameObject _root;
        private SpriteFrameView _frameView;

        // 仅持有通过帧包切出的 Sprite，换绑或实体销毁时释放。
        private FrameSpriteLibrary _sprites;

        /// <summary>按图集键绑定纹理，设置显示比例和同图层内的绘制顺序。换绑时保留播放进度。</summary>
        public void BindSprites(Func<string, Texture2D> resolveAtlas, float pixelsPerUnit, int sortingOrder = 0)
        {
            if (IsDisposed)
                throw new ObjectDisposedException(nameof(FrameSequenceViewWrapper));

            // 先验证并切出新图集，解析失败时原画面仍可继续播放。
            var sprites = new FrameSpriteLibrary(_pack, resolveAtlas, pixelsPerUnit);
            try
            {
                if (_root == null)
                {
                    _root = new GameObject(_pack.Name);
                    var display = new GameObject("Sprite");
                    display.transform.SetParent(_root.transform, false);
                    _frameView = display.AddComponent<SpriteFrameView>();
                    var proxy = new UnityViewTransformProxy();
                    proxy.Bind(_root.transform, _pack.Name);
                    BindProxy(proxy);
                }

                _frameView.Bind(_animator, sprites);
                _frameView.Renderer.sortingOrder = sortingOrder;
                _frameView.Sync();
            }
            catch
            {
                sprites.Dispose();
                ReleaseOwnedAsset();
                BindProxy(null);
                throw;
            }

            _sprites?.Dispose();
            _sprites = sprites;
        }

        partial void SyncFrame()
        {
            if (_frameView != null)
                _frameView.Sync();
        }
    }
}
