using UnityEditor;
using YooAsset.Editor;

/// <summary>只控制 Raw 包的两个 DLL 组，配置和本地化仍在所有模式下收集。</summary>
[DisplayName("热更新 DLL（编辑器 Play 跳过）")]
public sealed class XeaseHybridDllGroup : IActiveRule
{
    //////////////////////////////////////////////////////////////////////////
    /// IActiveRule:

    /// <summary>进入 Play 时模拟构建不检查 DLL 目录，热更资源构建仍在编辑器内正常收集。</summary>
    public bool IsActiveGroup(GroupData data)
    {
        return AppConfig.HybridClrEnabled && !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
