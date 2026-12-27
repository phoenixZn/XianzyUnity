/// <summary>常驻构建窗口和模式切换菜单通过此接口使用可选包提供的热更新工具。</summary>
public interface IHybridBuildTools
{
    /// <summary>插件构建回调的开关。写入时同步保存插件的工程设置。</summary>
    bool Enabled { get; set; }

    /// <summary>业务程序集是否已列入需要从主包过滤的热更新程序集。</summary>
    bool IsHotUpdateConfigured { get; }

    /// <summary>本地工具链是否已安装且版本匹配。编辑器 Play 不依赖此状态。</summary>
    bool IsInstalled { get; }

    /// <summary>检查热更新程序集引用的元数据是否仍在裁剪后的 AOT 程序集中。</summary>
    bool CheckAccessMissingMetadata();

    /// <summary>按原有热更新流程将指定版本的 Android 应用构建到输出目录。</summary>
    bool BuildAPK(string outputPath, string version);

    /// <summary>执行带 DLL 编译与复制任务的 Raw 文件包构建。</summary>
    bool BuildScriptPackage(HybridScriptableBuildParameters parameters);
}
