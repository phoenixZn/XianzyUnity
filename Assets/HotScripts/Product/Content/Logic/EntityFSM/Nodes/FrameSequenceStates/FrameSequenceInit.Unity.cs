using System;
using UnityEngine;
using YooAsset;

namespace Xease.CoreGame
{
    /// <summary>从 Unity 资源包读取帧数据，并为角色主视图绑定图集。</summary>
    public sealed partial class FrameSequenceInit
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 取出文本后即可释放 JSON 的资源句柄。
        private string ReadFramePackText(string location)
        {
            using var assets = new AssetLoader();
            return LoadFrameSequenceAsset<TextAsset>(assets, location).text;
        }

        partial void BindFrameSequenceSprites(FrameSequenceViewWrapper view)
        {
            var atlasKey = GetVar<string>(CvKey.CV_FrameBodyAtlasKey);
            var atlasLocation = GetVar<string>(CvKey.CV_FrameBodyAtlasLocation);
            var pixelsPerUnit = GetVar<float>(CvKey.CV_FramePixelsPerUnit);
            var sortingOrder = GetVar<int>(CvKey.CV_FrameDisplaySortingOrder);

            // 绑定成功后由 View 持有此加载器，图集随精灵一起回收。
            var assets = new AssetLoader();
            try
            {
                view.BindSprites(key => key == atlasKey ? LoadFrameSequenceAsset<Texture2D>(assets, atlasLocation) : null,
                    pixelsPerUnit, sortingOrder, assets);
            }
            catch
            {
                assets.Dispose();
                throw;
            }
        }

        // 使用本次装配的私有加载器，错误日志带上黑板配置的实际资源地址。
        private T LoadFrameSequenceAsset<T>(AssetLoader assets, string location) where T : UnityEngine.Object
        {
            if (G.Asset?.DefaultPackage == null)
                throw new InvalidOperationException("Demo 资源包尚未初始化。");
            var handle = assets.LoadAssetSync<T>(location);
            if (handle != null && handle.Status == EOperationStatus.Succeed && handle.AssetObject is T asset)
                return asset;
            throw new InvalidOperationException($"无法加载 {location}：{handle?.LastError}");
        }
    }
}
