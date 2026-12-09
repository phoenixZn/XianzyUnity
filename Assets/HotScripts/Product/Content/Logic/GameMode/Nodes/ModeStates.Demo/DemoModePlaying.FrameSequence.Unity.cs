using System;
using UnityEngine;
using YooAsset;

namespace Xease.CoreGame
{
    public partial class DemoModePlaying
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 帧包中的角色图集键，以及 Demo 资源包中的贴图地址。
        private const string BodyAtlasKey = "body";
        private const string BodyAtlasLocation = "player-poses";
        // 每个世界单位对应的像素数，控制当前透视相机中的角色尺寸。
        private const float PixelsPerUnit = 6.4f;
        // 在现有测试粒子之后绘制角色，避免特效遮住拳脚。
        private const int DisplaySortingOrder = 101;
        // 私有加载器只持有本次演示的句柄，避免释放其他使用方的缓存。
        private AssetLoader _sequenceAssets;

        // 读取小帧包后即可释放 JSON，纹理须保留至运行时精灵全部释放。
        private string ReadFramePackText()
        {
            _sequenceAssets = new AssetLoader();
            try
            {
                return LoadFrameSequenceAsset<TextAsset>(FramePackLocation).text;
            }
            finally
            {
                _sequenceAssets.Release(FramePackLocation);
            }
        }

        partial void BindFrameSequenceSprites()
        {
            _sequenceView.BindSprites(key => key == BodyAtlasKey
                ? LoadFrameSequenceAsset<Texture2D>(BodyAtlasLocation)
                : null, PixelsPerUnit, DisplaySortingOrder);
        }

        partial void ReleaseFrameSequenceAssets()
        {
            _sequenceAssets?.Dispose();
            _sequenceAssets = null;
        }

        // 使用现有 Demo 包地址。加载失败时给出明确资源名，由演示入口统一清理。
        private T LoadFrameSequenceAsset<T>(string location) where T : UnityEngine.Object
        {
            if (G.Asset?.DefaultPackage == null)
                throw new InvalidOperationException("Demo 资源包尚未初始化。");
            var handle = _sequenceAssets.LoadAssetSync<T>(location);
            if (handle != null && handle.Status == EOperationStatus.Succeed && handle.AssetObject is T asset)
                return asset;
            throw new InvalidOperationException($"无法加载 {location}：{handle?.LastError}");
        }
    }
}
